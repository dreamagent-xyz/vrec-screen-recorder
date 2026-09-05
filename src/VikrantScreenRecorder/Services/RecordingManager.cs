using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using VikrantScreenRecorder.Models;
using VikrantScreenRecorder.Native;

namespace VikrantScreenRecorder.Services;

public class RecordingManager : IRecordingManager
{
    private readonly ISettingsService _settingsService;
    private readonly IScreenCaptureService _screenService;
    private readonly IEncoderService _encoderService;
    private readonly IAudioCaptureService _audioService;
    private readonly string _logFilePath;

    private RecordingState _state = RecordingState.Idle;
    private Stopwatch _stopwatch = new();
    private TimeSpan _pausedAccumulated = TimeSpan.Zero;
    private Stopwatch _pauseStopwatch = new();
    private System.Timers.Timer? _tickTimer;
    private Thread? _captureThread;
    private CancellationTokenSource? _cts;

    private WasapiLoopbackCapture? _loopbackCapture;
    private WaveFileWriter? _sysWaveWriter;
    private string? _tempSysWav;

    private WasapiCapture? _micCapture;
    private WaveFileWriter? _micWaveWriter;
    private string? _tempMicWav;

    private Rectangle _captureBounds;
    private string? _currentFilePath;
    private int _frameCount;
    private int _currentFps;
    private Stopwatch _fpsStopwatch = new();

    public RecordingState State => _state;
    public TimeSpan ElapsedTime => _state == RecordingState.Recording || _state == RecordingState.Paused 
        ? _stopwatch.Elapsed - _pausedAccumulated 
        : TimeSpan.Zero;
    public int CurrentFps => _currentFps;
    public Rectangle ActiveCaptureBounds => _captureBounds;
    public string? CurrentOutputFilePath => _currentFilePath;

    public event Action<RecordingState>? StateChanged;
    public event Action<TimeSpan>? TimerTick;
    public event Action<string>? ErrorOccurred;

    public RecordingManager(
        ISettingsService settingsService,
        IScreenCaptureService screenService,
        IEncoderService encoderService,
        IAudioCaptureService audioService)
    {
        _settingsService = settingsService;
        _screenService = screenService;
        _encoderService = encoderService;
        _audioService = audioService;

        string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string logFolder = Path.Combine(appData, "VikrantScreenRecorder", "logs");
        Directory.CreateDirectory(logFolder);
        _logFilePath = Path.Combine(logFolder, "recording.log");
    }

    private void Log(string message)
    {
        try
        {
            string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {message}{Environment.NewLine}";
            File.AppendAllText(_logFilePath, line);
        }
        catch { }
    }

    private void SetState(RecordingState newState)
    {
        _state = newState;
        Log($"State transitioned to: {newState}");
        StateChanged?.Invoke(newState);
    }

    public async Task<bool> StartRecordingAsync(CaptureTarget target)
    {
        if (_state != RecordingState.Idle) return false;
        SetState(RecordingState.Starting);

        var settings = _settingsService.Current;

        // 1. Check disk space
        try
        {
            string root = Path.GetPathRoot(Path.GetFullPath(settings.OutputDirectory)) ?? "C:\\";
            var drive = new DriveInfo(root);
            long freeMb = drive.AvailableFreeSpace / (1024 * 1024);
            if (freeMb < 500)
            {
                string msg = $"Low disk space on drive {drive.Name} ({freeMb} MB free). Please free up space.";
                Log($"[WARNING] {msg}");
                ErrorOccurred?.Invoke(msg);
                SetState(RecordingState.Idle);
                return false;
            }
        }
        catch { }

        // 2. Resolve capture bounds
        _captureBounds = ResolveTargetBounds(target, settings);
        _captureBounds = _screenService.NormalizeBounds(_captureBounds);

        // 3. Generate output file name
        string dateStr = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        string baseName = $"Vikrant_Recording_{dateStr}";
        string outputFolder = settings.OutputDirectory;
        Directory.CreateDirectory(outputFolder);

        string candidate = Path.Combine(outputFolder, $"{baseName}.mp4");
        int count = 1;
        while (File.Exists(candidate))
        {
            candidate = Path.Combine(outputFolder, $"{baseName}_{count++}.mp4");
        }
        _currentFilePath = candidate;

        // 4. Resolve video resolution
        int videoWidth = _captureBounds.Width;
        int videoHeight = _captureBounds.Height;
        if (settings.Resolution != "Native")
        {
            var parts = settings.Resolution.Split('x');
            if (parts.Length == 2 && int.TryParse(parts[0], out int w) && int.TryParse(parts[1], out int h))
            {
                videoWidth = w;
                videoHeight = h;
            }
        }
        if (videoWidth % 2 != 0) videoWidth -= 1;
        if (videoHeight % 2 != 0) videoHeight -= 1;

        // 5. Start audio capture to clean temporary WAV files
        string sessionGuid = Guid.NewGuid().ToString("N")[..8];
        StartAudioCapture(settings, sessionGuid);

        // 6. Start video encoder
        bool encoderReady = await _encoderService.StartVideoAsync(
            videoWidth, videoHeight, settings.Fps, 
            settings.Encoder, settings.Quality, settings.CustomBitrateKbps
        );

        if (!encoderReady)
        {
            Log("Failed to start video encoder.");
            ErrorOccurred?.Invoke("Failed to launch recording encoder.");
            CleanupAudioStreams();
            SetState(RecordingState.Idle);
            return false;
        }

        // 7. Start capture thread
        _cts = new CancellationTokenSource();
        _captureThread = new Thread(() => CaptureLoop(target, videoWidth, videoHeight, settings.Fps, settings, _cts.Token))
        {
            IsBackground = true,
            Priority = ThreadPriority.AboveNormal,
            Name = "ScreenCaptureThread"
        };
        _captureThread.Start();

        // 8. Timers
        _stopwatch.Restart();
        _pausedAccumulated = TimeSpan.Zero;
        _fpsStopwatch.Restart();
        _frameCount = 0;

        _tickTimer = new System.Timers.Timer(500);
        _tickTimer.Elapsed += (s, e) =>
        {
            if (_state == RecordingState.Recording)
            {
                TimerTick?.Invoke(ElapsedTime);
            }
        };
        _tickTimer.Start();

        SetState(RecordingState.Recording);
        Log($"Recording started: {_currentFilePath} ({videoWidth}x{videoHeight} @ {settings.Fps} FPS)");
        return true;
    }

    private Rectangle ResolveTargetBounds(CaptureTarget target, AppSettings settings)
    {
        switch (target.Type)
        {
            case CaptureAreaType.SpecificMonitor:
                var monitors = _screenService.GetMonitors();
                if (target.MonitorIndex >= 0 && target.MonitorIndex < monitors.Count)
                {
                    return monitors[target.MonitorIndex].Bounds;
                }
                return _screenService.GetVirtualScreenBounds();

            case CaptureAreaType.Window:
                if (target.WindowHandle != IntPtr.Zero)
                {
                    Rectangle wBounds = NativeMethods.GetWindowBounds(target.WindowHandle);
                    if (wBounds.Width > 50 && wBounds.Height > 50)
                    {
                        return wBounds;
                    }
                }
                return _screenService.GetVirtualScreenBounds();

            case CaptureAreaType.CustomRegion:
                if (target.Bounds.Width > 50 && target.Bounds.Height > 50)
                {
                    return target.Bounds;
                }
                return _screenService.GetVirtualScreenBounds();

            case CaptureAreaType.FullScreen:
            default:
                return _screenService.GetVirtualScreenBounds();
        }
    }

    private void StartAudioCapture(AppSettings settings, string sessionGuid)
    {
        bool recordSys = settings.SystemAudioEnabled && 
            (settings.SelectedMode == RecordingMode.ScreenAndSystemAudio || 
             settings.SelectedMode == RecordingMode.ScreenSystemAudioAndMic);

        bool recordMic = settings.MicrophoneEnabled && 
            (settings.SelectedMode == RecordingMode.ScreenAndMic || 
             settings.SelectedMode == RecordingMode.ScreenSystemAudioAndMic || 
             settings.SelectedMode == RecordingMode.ScreenMicAndWebcam);

        if (recordSys)
        {
            try
            {
                _tempSysWav = Path.Combine(Path.GetTempPath(), $"vikrant_sys_{sessionGuid}.wav");
                _loopbackCapture = new WasapiLoopbackCapture();
                _sysWaveWriter = new WaveFileWriter(_tempSysWav, _loopbackCapture.WaveFormat);

                _loopbackCapture.DataAvailable += (s, a) =>
                {
                    if (_state == RecordingState.Recording && a.BytesRecorded > 0 && _sysWaveWriter != null)
                    {
                        _sysWaveWriter.Write(a.Buffer, 0, a.BytesRecorded);
                    }
                };
                _loopbackCapture.StartRecording();
            }
            catch (Exception ex)
            {
                Log($"WASAPI Loopback capture failed: {ex.Message}");
            }
        }

        if (recordMic)
        {
            try
            {
                _tempMicWav = Path.Combine(Path.GetTempPath(), $"vikrant_mic_{sessionGuid}.wav");
                _micCapture = new WasapiCapture();
                _micWaveWriter = new WaveFileWriter(_tempMicWav, _micCapture.WaveFormat);

                _micCapture.DataAvailable += (s, a) =>
                {
                    if (_state == RecordingState.Recording && a.BytesRecorded > 0 && _micWaveWriter != null)
                    {
                        _micWaveWriter.Write(a.Buffer, 0, a.BytesRecorded);
                    }
                };
                _micCapture.StartRecording();
            }
            catch (Exception ex)
            {
                Log($"WASAPI Microphone capture failed: {ex.Message}");
            }
        }
    }

    private void CaptureLoop(CaptureTarget target, int targetWidth, int targetHeight, int targetFps, AppSettings settings, CancellationToken token)
    {
        long intervalTicks = Stopwatch.Frequency / targetFps;
        var loopStopwatch = Stopwatch.StartNew();
        long nextTick = loopStopwatch.ElapsedTicks;

        using var screenBitmap = new Bitmap(_captureBounds.Width, _captureBounds.Height, PixelFormat.Format32bppRgb);
        using var screenGraphics = Graphics.FromImage(screenBitmap);

        Bitmap? scaledBitmap = (targetWidth != _captureBounds.Width || targetHeight != _captureBounds.Height)
            ? new Bitmap(targetWidth, targetHeight, PixelFormat.Format32bppRgb)
            : null;
        Graphics? scaledGraphics = scaledBitmap != null ? Graphics.FromImage(scaledBitmap) : null;
        if (scaledGraphics != null)
        {
            scaledGraphics.InterpolationMode = InterpolationMode.Bilinear;
        }

        using var watermarkFont = new System.Drawing.Font("Segoe UI", settings.WatermarkFontSize, System.Drawing.FontStyle.Bold);
        using var watermarkBrush = new SolidBrush(System.Drawing.Color.FromArgb((int)(settings.WatermarkOpacity * 255), 255, 255, 255));
        using var bgBrush = new SolidBrush(System.Drawing.Color.FromArgb((int)(settings.WatermarkOpacity * 140), 15, 17, 24));

        while (!token.IsCancellationRequested)
        {
            long now = loopStopwatch.ElapsedTicks;
            if (now < nextTick)
            {
                long waitTicks = nextTick - now;
                int waitMs = (int)(waitTicks * 1000 / Stopwatch.Frequency);
                if (waitMs > 1) Thread.Sleep(waitMs - 1);
                while (loopStopwatch.ElapsedTicks < nextTick) { Thread.SpinWait(10); }
            }
            nextTick += intervalTicks;

            if (_state != RecordingState.Recording) continue;

            try
            {
                // Follow window if capturing specific window
                if (target.Type == CaptureAreaType.Window && target.WindowHandle != IntPtr.Zero)
                {
                    Rectangle currentWinBounds = NativeMethods.GetWindowBounds(target.WindowHandle);
                    if (currentWinBounds.Width > 50 && currentWinBounds.Height > 50)
                    {
                        _captureBounds = currentWinBounds;
                    }
                }

                // GDI Screen BitBlt capture
                screenGraphics.CopyFromScreen(_captureBounds.X, _captureBounds.Y, 0, 0, _captureBounds.Size, CopyPixelOperation.SourceCopy);

                Bitmap bmpToSend = screenBitmap;
                Graphics gToSend = screenGraphics;

                if (scaledBitmap != null && scaledGraphics != null)
                {
                    scaledGraphics.DrawImage(screenBitmap, 0, 0, targetWidth, targetHeight);
                    bmpToSend = scaledBitmap;
                    gToSend = scaledGraphics;
                }

                // Render "Made by Vikrant Rana" watermark directly with GDI+
                if (settings.WatermarkEnabled && !string.IsNullOrWhiteSpace(settings.WatermarkText))
                {
                    var textSize = gToSend.MeasureString(settings.WatermarkText, watermarkFont);
                    float x = (bmpToSend.Width - textSize.Width) / 2;
                    float y = bmpToSend.Height - textSize.Height - settings.WatermarkBottomMargin;

                    gToSend.FillRectangle(bgBrush, x - 10, y - 4, textSize.Width + 20, textSize.Height + 8);
                    gToSend.DrawString(settings.WatermarkText, watermarkFont, watermarkBrush, x, y);
                }

                // Send frame to encoder
                BitmapData bmpData = bmpToSend.LockBits(
                    new Rectangle(0, 0, bmpToSend.Width, bmpToSend.Height),
                    ImageLockMode.ReadOnly,
                    PixelFormat.Format32bppRgb
                );

                _encoderService.WriteVideoFrame(bmpData.Scan0, bmpData.Stride * bmpData.Height);
                bmpToSend.UnlockBits(bmpData);

                _frameCount++;
                if (_fpsStopwatch.ElapsedMilliseconds >= 1000)
                {
                    _currentFps = (int)(_frameCount * 1000.0 / _fpsStopwatch.ElapsedMilliseconds);
                    _frameCount = 0;
                    _fpsStopwatch.Restart();
                }
            }
            catch (Exception ex)
            {
                Log($"[CaptureLoop Error] {ex.GetType().Name}: {ex.Message}");
                Thread.Sleep(5);
            }
        }

        scaledGraphics?.Dispose();
        scaledBitmap?.Dispose();
    }

    public void PauseRecording()
    {
        if (_state == RecordingState.Recording)
        {
            _pauseStopwatch.Restart();
            SetState(RecordingState.Paused);
        }
    }

    public void ResumeRecording()
    {
        if (_state == RecordingState.Paused)
        {
            _pauseStopwatch.Stop();
            _pausedAccumulated += _pauseStopwatch.Elapsed;
            SetState(RecordingState.Recording);
        }
    }

    public async Task<string?> StopRecordingAsync()
    {
        if (_state == RecordingState.Idle) return null;
        SetState(RecordingState.Stopping);

        _tickTimer?.Stop();
        _tickTimer?.Dispose();
        _tickTimer = null;

        _cts?.Cancel();
        _captureThread?.Join(3000);
        _captureThread = null;
        _cts?.Dispose();
        _cts = null;

        // Flush and close audio writers
        CleanupAudioStreams();

        // Finalize recording (remux audio + video in <200ms)
        string finalFile = await _encoderService.FinalizeRecordingAsync(
            _currentFilePath!, _tempSysWav, _tempMicWav, _settingsService.Current.SelectedMode
        );

        SetState(RecordingState.Idle);
        Log($"Recording finalized successfully: {finalFile}");
        return finalFile;
    }

    public async Task CancelRecordingAsync()
    {
        if (_state == RecordingState.Idle) return;
        SetState(RecordingState.Stopping);

        _tickTimer?.Stop();
        _tickTimer?.Dispose();
        _tickTimer = null;

        _cts?.Cancel();
        _captureThread?.Join(3000);
        _captureThread = null;
        _cts?.Dispose();
        _cts = null;

        CleanupAudioStreams();
        await _encoderService.CancelAsync();

        if (!string.IsNullOrWhiteSpace(_tempSysWav) && File.Exists(_tempSysWav))
        {
            try { File.Delete(_tempSysWav); } catch { }
        }
        if (!string.IsNullOrWhiteSpace(_tempMicWav) && File.Exists(_tempMicWav))
        {
            try { File.Delete(_tempMicWav); } catch { }
        }

        SetState(RecordingState.Idle);
        Log("Recording cancelled and discarded.");
    }

    private void CleanupAudioStreams()
    {
        try { _loopbackCapture?.StopRecording(); } catch { }
        try { _loopbackCapture?.Dispose(); } catch { }
        _loopbackCapture = null;

        try { _sysWaveWriter?.Flush(); } catch { }
        try { _sysWaveWriter?.Dispose(); } catch { }
        _sysWaveWriter = null;

        try { _micCapture?.StopRecording(); } catch { }
        try { _micCapture?.Dispose(); } catch { }
        _micCapture = null;

        try { _micWaveWriter?.Flush(); } catch { }
        try { _micWaveWriter?.Dispose(); } catch { }
        _micWaveWriter = null;
    }

    public void Dispose()
    {
        _ = StopRecordingAsync();
    }
}
