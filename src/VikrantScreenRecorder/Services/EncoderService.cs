using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using VikrantScreenRecorder.Models;

namespace VikrantScreenRecorder.Services;

public class EncoderService : IEncoderService
{
    private Process? _ffmpegVideoProcess;
    private Stream? _videoInputStream;
    private string? _tempVideoFile;
    private string _detectedHardwareEncoder = "libx264";
    private readonly string _ffmpegPath;
    private readonly object _videoLock = new();
    private bool _isEncoding;

    public string FfmpegExecutablePath => _ffmpegPath;
    public bool IsFfmpegAvailable => File.Exists(_ffmpegPath);
    public string DetectedHardwareEncoder => _detectedHardwareEncoder;

    public EncoderService()
    {
        _ffmpegPath = ResolveFfmpegPath();
        DetectHardwareEncoders();
    }

    private string ResolveFfmpegPath()
    {
        string baseDir = AppContext.BaseDirectory;
        string bundled = Path.Combine(baseDir, "Resources", "Bin", "ffmpeg.exe");
        if (File.Exists(bundled)) return bundled;

        string subDir = Path.Combine(baseDir, "ffmpeg.exe");
        if (File.Exists(subDir)) return subDir;

        string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string profileFf = Path.Combine(userProfile, "ffmpeg", "ffmpeg.exe");
        if (File.Exists(profileFf)) return profileFf;

        return "ffmpeg.exe";
    }

    private void DetectHardwareEncoders()
    {
        if (!IsFfmpegAvailable)
        {
            _detectedHardwareEncoder = "libx264";
            return;
        }

        string[] candidates = { "h264_nvenc", "h264_qsv", "h264_amf", "h264_mf" };
        foreach (var enc in candidates)
        {
            if (TestEncoderWorks(enc))
            {
                _detectedHardwareEncoder = enc;
                return;
            }
        }
        _detectedHardwareEncoder = "libx264";
    }

    private bool TestEncoderWorks(string encoderName)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = _ffmpegPath,
                Arguments = $"-f lavfi -i color=c=black:s=32x32 -frames:v 1 -c:v {encoderName} -f null -",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            if (proc != null)
            {
                proc.WaitForExit(2500);
                return proc.ExitCode == 0;
            }
        }
        catch { }
        return false;
    }

    private string ChooseEncoder(string preference)
    {
        string chosen = preference switch
        {
            "NVENC" => "h264_nvenc",
            "QuickSync" => "h264_qsv",
            "AMF" => "h264_amf",
            "MediaFoundation" => "h264_mf",
            "libx264" => "libx264",
            _ => _detectedHardwareEncoder
        };

        if (chosen == "libx264") return "libx264";
        if (TestEncoderWorks(chosen)) return chosen;
        if (TestEncoderWorks(_detectedHardwareEncoder)) return _detectedHardwareEncoder;
        return "libx264";
    }

    private string GetQualityBitrateArgs(string quality, int customKbps)
    {
        return quality switch
        {
            "Low" => "-b:v 2500k -maxrate 3000k -bufsize 5000k",
            "Medium" => "-b:v 5000k -maxrate 6000k -bufsize 10000k",
            "High" => "-b:v 9000k -maxrate 11000k -bufsize 18000k",
            "Very High" => "-b:v 16000k -maxrate 20000k -bufsize 30000k",
            "Custom" => $"-b:v {customKbps}k -maxrate {customKbps * 1.2:F0}k -bufsize {customKbps * 2:F0}k",
            _ => "-b:v 8000k -maxrate 10000k -bufsize 16000k"
        };
    }

    public Task<bool> StartVideoAsync(int width, int height, int fps, string encoderPreference, string quality, int customBitrateKbps)
    {
        if (_isEncoding) return Task.FromResult(false);

        string encoder = ChooseEncoder(encoderPreference);
        string bitrateArgs = GetQualityBitrateArgs(quality, customBitrateKbps);

        string sessionGuid = Guid.NewGuid().ToString("N")[..8];
        _tempVideoFile = Path.Combine(Path.GetTempPath(), $"vikrant_temp_video_{sessionGuid}.mp4");

        var args = new StringBuilder();
        args.Append("-y ");
        args.Append($"-f rawvideo -pix_fmt bgra -s {width}x{height} -r {fps} -thread_queue_size 512 -i - ");
        args.Append($"-c:v {encoder} ");

        if (encoder == "libx264")
        {
            args.Append("-preset veryfast -crf 20 ");
        }
        else if (encoder == "h264_nvenc")
        {
            args.Append("-preset p4 -rc vbr ");
        }

        args.Append(bitrateArgs).Append(" ");
        args.Append("-pix_fmt yuv420p ");
        args.Append("-movflags +faststart+frag_keyframe+empty_moov ");
        args.Append($"\"{_tempVideoFile}\"");

        var psi = new ProcessStartInfo
        {
            FileName = _ffmpegPath,
            Arguments = args.ToString(),
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardError = false,
            CreateNoWindow = true
        };

        try
        {
            _ffmpegVideoProcess = Process.Start(psi);
            if (_ffmpegVideoProcess == null) return Task.FromResult(false);

            _videoInputStream = _ffmpegVideoProcess.StandardInput.BaseStream;
            _isEncoding = true;
            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EncoderService] Error launching video encoder: {ex.Message}");
            return Task.FromResult(false);
        }
    }

    public void WriteVideoFrame(byte[] bgraBytes)
    {
        if (!_isEncoding || _videoInputStream == null) return;
        lock (_videoLock)
        {
            try
            {
                _videoInputStream.Write(bgraBytes, 0, bgraBytes.Length);
            }
            catch { }
        }
    }

    public void WriteVideoFrame(IntPtr scan0, int length)
    {
        if (!_isEncoding || _videoInputStream == null) return;
        byte[] buffer = new byte[length];
        System.Runtime.InteropServices.Marshal.Copy(scan0, buffer, 0, length);
        WriteVideoFrame(buffer);
    }

    public async Task<string> FinalizeRecordingAsync(string outputFilePath, string? sysWavPath, string? micWavPath, RecordingMode mode)
    {
        _isEncoding = false;

        // 1. Close video input stream and wait for video encoder to complete
        try
        {
            lock (_videoLock)
            {
                try { _videoInputStream?.Flush(); _videoInputStream?.Close(); } catch { }
            }
            if (_ffmpegVideoProcess != null && !_ffmpegVideoProcess.HasExited)
            {
                await _ffmpegVideoProcess.WaitForExitAsync();
            }
        }
        catch { }
        finally
        {
            _ffmpegVideoProcess?.Dispose();
            _ffmpegVideoProcess = null;
            _videoInputStream = null;
        }

        if (string.IsNullOrWhiteSpace(_tempVideoFile) || !File.Exists(_tempVideoFile))
        {
            return string.Empty;
        }

        bool hasSysAudio = !string.IsNullOrWhiteSpace(sysWavPath) && File.Exists(sysWavPath) && new FileInfo(sysWavPath).Length > 1000;
        bool hasMicAudio = !string.IsNullOrWhiteSpace(micWavPath) && File.Exists(micWavPath) && new FileInfo(micWavPath).Length > 1000;

        Directory.CreateDirectory(Path.GetDirectoryName(outputFilePath)!);

        // If no audio or Mode 1, simply copy the video
        if (!hasSysAudio && !hasMicAudio)
        {
            File.Copy(_tempVideoFile, outputFilePath, true);
            SafeDelete(_tempVideoFile);
            return outputFilePath;
        }

        // 2. Fast Muxing (<200ms) with copy video and encode AAC audio
        var muxArgs = new StringBuilder();
        muxArgs.Append("-y ");
        muxArgs.Append($"-i \"{_tempVideoFile}\" ");

        int sysIdx = -1;
        int micIdx = -1;
        int inputCount = 1;

        if (hasSysAudio)
        {
            sysIdx = inputCount++;
            muxArgs.Append($"-i \"{sysWavPath}\" ");
        }
        if (hasMicAudio)
        {
            micIdx = inputCount++;
            muxArgs.Append($"-i \"{micWavPath}\" ");
        }

        if (mode == RecordingMode.ScreenSystemAudioAndMic && hasSysAudio && hasMicAudio)
        {
            // 3-Track Hybrid: Track 1 = Master Mix, Track 2 = Sys, Track 3 = Mic
            muxArgs.Append($"-filter_complex \"[{sysIdx}:a]aresample=48000[a1];[{micIdx}:a]aresample=48000[a2];[a1][a2]amix=inputs=2:duration=longest[a_mix]\" ");
            muxArgs.Append($"-map 0:v -map \"[a_mix]\" -map {sysIdx}:a -map {micIdx}:a ");
            muxArgs.Append("-metadata:s:a:0 title=\"Master Mix\" -metadata:s:a:1 title=\"System Audio\" -metadata:s:a:2 title=\"Microphone\" ");
        }
        else if (hasSysAudio && sysIdx > 0)
        {
            muxArgs.Append($"-map 0:v -map {sysIdx}:a -metadata:s:a:0 title=\"System Audio\" ");
        }
        else if (hasMicAudio && micIdx > 0)
        {
            muxArgs.Append($"-map 0:v -map {micIdx}:a -metadata:s:a:0 title=\"Microphone\" ");
        }

        muxArgs.Append("-c:v copy -c:a aac -b:a 192k -movflags +faststart ");
        muxArgs.Append($"\"{outputFilePath}\"");

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = _ffmpegPath,
                Arguments = muxArgs.ToString(),
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            if (proc != null)
            {
                await proc.WaitForExitAsync();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EncoderService] Muxing error: {ex.Message}");
            File.Copy(_tempVideoFile, outputFilePath, true);
        }
        finally
        {
            SafeDelete(_tempVideoFile);
            SafeDelete(sysWavPath);
            SafeDelete(micWavPath);
        }

        return outputFilePath;
    }

    public async Task CancelAsync()
    {
        _isEncoding = false;
        try
        {
            if (_ffmpegVideoProcess != null && !_ffmpegVideoProcess.HasExited)
            {
                _ffmpegVideoProcess.Kill();
                await _ffmpegVideoProcess.WaitForExitAsync();
            }
        }
        catch { }
        finally
        {
            _ffmpegVideoProcess?.Dispose();
            _ffmpegVideoProcess = null;
            _videoInputStream = null;
            SafeDelete(_tempVideoFile);
        }
    }

    private static void SafeDelete(string? path)
    {
        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
        {
            try { File.Delete(path); } catch { }
        }
    }

    public void Dispose()
    {
        _ = CancelAsync();
    }
}
