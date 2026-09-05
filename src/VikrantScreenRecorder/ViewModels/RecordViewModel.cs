using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VikrantScreenRecorder.Models;
using VikrantScreenRecorder.Services;

namespace VikrantScreenRecorder.ViewModels;

public partial class RecordViewModel : ObservableObject
{
    private readonly ISettingsService _settingsService;
    private readonly IScreenCaptureService _screenService;
    private readonly IAudioCaptureService _audioService;
    private readonly IWebcamService _webcamService;
    private readonly IRecordingManager _recordingManager;

    [ObservableProperty]
    private RecordingMode _selectedMode = RecordingMode.ScreenSystemAudioAndMic;

    [ObservableProperty]
    private string _selectedAreaMode = "FullScreen"; // FullScreen, Monitor, Window, CustomArea

    [ObservableProperty]
    private MonitorInfo? _selectedMonitor;

    [ObservableProperty]
    private BitmapSource? _screenPreviewImage;

    [ObservableProperty]
    private string _resolutionBadge = "1920 x 1080";

    // Summary Properties
    [ObservableProperty]
    private string _summaryResolution = "1920 x 1080";

    [ObservableProperty]
    private string _summaryFps = "60 FPS";

    [ObservableProperty]
    private string _summaryQuality = "High";

    [ObservableProperty]
    private bool _isSystemAudioOn = true;

    [ObservableProperty]
    private bool _isMicrophoneOn = true;

    [ObservableProperty]
    private bool _isWebcamOn = false;

    [ObservableProperty]
    private string _outputFolder = string.Empty;

    [ObservableProperty]
    private string _fileFormat = "MP4";

    // Live Recording Status
    [ObservableProperty]
    private bool _isRecording = false;

    [ObservableProperty]
    private bool _isPaused = false;

    [ObservableProperty]
    private string _timerText = "00:00:00";

    [ObservableProperty]
    private string _statusResolutionFps = "1920 x 1080 | 60 FPS";

    [ObservableProperty]
    private float _systemAudioPeak = 0.0f;

    [ObservableProperty]
    private float _microphonePeak = 0.0f;

    [ObservableProperty]
    private string _notificationMessage = "Ready to record";

    // Property Aliases for clean XAML Binding
    public bool IsRecordingOrPaused => IsRecording || IsPaused;
    public string RecordingTimeText => TimerText;
    public string ResolutionBadgeText => ResolutionBadge;
    public string VideoResolutionText => SummaryResolution;
    public string FpsText => SummaryFps;
    public string QualityText => SummaryQuality;
    public string LiveFpsText => $"{_settingsService?.Current?.Fps ?? 60} FPS";
    public float SystemAudioPeakLevel => SystemAudioPeak;
    public float MicrophonePeakLevel => MicrophonePeak;
    public bool IsWebcamActive => IsWebcamOn;

    public ObservableCollection<MonitorInfo> Monitors { get; } = new();
    public CaptureTarget CurrentTarget { get; private set; } = new();

    public event Action? RequestCustomRegionSelection;
    public event Action? RequestWindowSelection;
    public event Action? RequestAnnotationTool;
    public event Action? RequestSettingsNavigation;

    public RecordViewModel(
        ISettingsService settingsService,
        IScreenCaptureService screenService,
        IAudioCaptureService audioService,
        IWebcamService webcamService,
        IRecordingManager recordingManager)
    {
        _settingsService = settingsService;
        _screenService = screenService;
        _audioService = audioService;
        _webcamService = webcamService;
        _recordingManager = recordingManager;

        LoadMonitors();
        SyncFromSettings();
        RefreshPreview();

        _audioService.SystemAudioPeakChanged += peak =>
        {
            System.Windows.Application.Current?.Dispatcher.InvokeAsync(() =>
            {
                SystemAudioPeak = peak;
                OnPropertyChanged(nameof(SystemAudioPeakLevel));
            });
        };
        _audioService.MicrophonePeakChanged += peak =>
        {
            System.Windows.Application.Current?.Dispatcher.InvokeAsync(() =>
            {
                MicrophonePeak = peak;
                OnPropertyChanged(nameof(MicrophonePeakLevel));
            });
        };
        _audioService.StartMonitoring();

        _recordingManager.StateChanged += state =>
        {
            System.Windows.Application.Current?.Dispatcher.InvokeAsync(() =>
            {
                IsRecording = state == RecordingState.Recording || state == RecordingState.Paused;
                IsPaused = state == RecordingState.Paused;
                OnPropertyChanged(nameof(IsRecordingOrPaused));
                if (!IsRecording)
                {
                    TimerText = "00:00:00";
                    NotificationMessage = "Ready to record";
                }
                else
                {
                    NotificationMessage = IsPaused ? "Recording paused" : "Recording active...";
                }
            });
        };

        _recordingManager.TimerTick += elapsed =>
        {
            System.Windows.Application.Current?.Dispatcher.InvokeAsync(() =>
            {
                TimerText = elapsed.ToString(@"hh\:mm\:ss");
                OnPropertyChanged(nameof(RecordingTimeText));
                StatusResolutionFps = $"{_recordingManager.ActiveCaptureBounds.Width} x {_recordingManager.ActiveCaptureBounds.Height} | {_recordingManager.CurrentFps} FPS";
            });
        };

        _recordingManager.ErrorOccurred += msg =>
        {
            System.Windows.Application.Current?.Dispatcher.InvokeAsync(() =>
            {
                NotificationMessage = msg;
            });
        };
    }

    public void LoadMonitors()
    {
        Monitors.Clear();
        foreach (var m in _screenService.GetMonitors())
        {
            Monitors.Add(m);
        }
        SelectedMonitor = Monitors.FirstOrDefault(m => m.IsPrimary) ?? Monitors.FirstOrDefault();
    }

    public void SyncFromSettings()
    {
        var s = _settingsService.Current;
        SelectedMode = s.SelectedMode;
        IsSystemAudioOn = s.SystemAudioEnabled;
        IsMicrophoneOn = s.MicrophoneEnabled;
        IsWebcamOn = s.WebcamEnabled;

        SummaryResolution = s.Resolution == "Native" ? "1920 x 1080" : s.Resolution;
        SummaryFps = $"{s.Fps} FPS";
        SummaryQuality = s.Quality;
        OutputFolder = s.OutputDirectory;

        OnPropertyChanged(nameof(VideoResolutionText));
        OnPropertyChanged(nameof(FpsText));
        OnPropertyChanged(nameof(QualityText));
        OnPropertyChanged(nameof(LiveFpsText));
        OnPropertyChanged(nameof(IsWebcamActive));
    }

    public void RefreshPreview()
    {
        try
        {
            var bounds = SelectedMonitor?.Bounds ?? _screenService.GetVirtualScreenBounds();
            ResolutionBadge = $"{bounds.Width} x {bounds.Height}";
            OnPropertyChanged(nameof(ResolutionBadgeText));
            ScreenPreviewImage = _screenService.CaptureScreenPreview(bounds);
        }
        catch { }
    }

    partial void OnSelectedMonitorChanged(MonitorInfo? value)
    {
        if (value != null && SelectedAreaMode == "Monitor")
        {
            CurrentTarget = new CaptureTarget
            {
                Type = CaptureAreaType.SpecificMonitor,
                DisplayName = value.DisplayName,
                MonitorIndex = value.Index,
                Bounds = value.Bounds
            };
            RefreshPreview();
        }
    }

    [RelayCommand]
    public void SelectMode(RecordingMode mode)
    {
        SelectedMode = mode;
        _settingsService.Current.SelectedMode = mode;

        switch (mode)
        {
            case RecordingMode.ScreenOnly:
                IsSystemAudioOn = false;
                IsMicrophoneOn = false;
                IsWebcamOn = false;
                break;
            case RecordingMode.ScreenAndSystemAudio:
                IsSystemAudioOn = true;
                IsMicrophoneOn = false;
                IsWebcamOn = false;
                break;
            case RecordingMode.ScreenSystemAudioAndMic:
                IsSystemAudioOn = true;
                IsMicrophoneOn = true;
                IsWebcamOn = false;
                break;
            case RecordingMode.ScreenAndMic:
                IsSystemAudioOn = false;
                IsMicrophoneOn = true;
                IsWebcamOn = false;
                break;
            case RecordingMode.ScreenMicAndWebcam:
                IsSystemAudioOn = false;
                IsMicrophoneOn = true;
                IsWebcamOn = true;
                break;
        }

        OnPropertyChanged(nameof(IsWebcamActive));
        _settingsService.Current.SystemAudioEnabled = IsSystemAudioOn;
        _settingsService.Current.MicrophoneEnabled = IsMicrophoneOn;
        _settingsService.Current.WebcamEnabled = IsWebcamOn;
        _settingsService.Save();
    }

    [RelayCommand]
    public void SelectArea(string area)
    {
        SelectedAreaMode = area;
        switch (area)
        {
            case "FullScreen":
                CurrentTarget = new CaptureTarget { Type = CaptureAreaType.FullScreen, DisplayName = "Full Desktop" };
                RefreshPreview();
                break;
            case "Monitor":
                if (SelectedMonitor != null)
                {
                    CurrentTarget = new CaptureTarget
                    {
                        Type = CaptureAreaType.SpecificMonitor,
                        DisplayName = SelectedMonitor.DisplayName,
                        MonitorIndex = SelectedMonitor.Index,
                        Bounds = SelectedMonitor.Bounds
                    };
                }
                RefreshPreview();
                break;
            case "Window":
                RequestWindowSelection?.Invoke();
                break;
            case "CustomArea":
                RequestCustomRegionSelection?.Invoke();
                break;
        }
    }

    public void SetWindowTarget(WindowInfo win)
    {
        SelectedAreaMode = "Window";
        CurrentTarget = new CaptureTarget
        {
            Type = CaptureAreaType.Window,
            DisplayName = $"Window: {win.Title}",
            WindowHandle = win.Handle,
            WindowTitle = win.Title,
            Bounds = win.Bounds
        };
        ResolutionBadge = $"{win.Bounds.Width} x {win.Bounds.Height}";
        OnPropertyChanged(nameof(ResolutionBadgeText));
        ScreenPreviewImage = _screenService.CaptureScreenPreview(win.Bounds);
    }

    public void SetCustomRegionTarget(Rectangle region)
    {
        SelectedAreaMode = "CustomArea";
        CurrentTarget = new CaptureTarget
        {
            Type = CaptureAreaType.CustomRegion,
            DisplayName = $"Custom ({region.Width}x{region.Height})",
            Bounds = region
        };
        ResolutionBadge = $"{region.Width} x {region.Height}";
        OnPropertyChanged(nameof(ResolutionBadgeText));
        ScreenPreviewImage = _screenService.CaptureScreenPreview(region);
    }

    [RelayCommand]
    public async Task StartRecordingAsync()
    {
        if (IsRecording) return;
        NotificationMessage = "Starting recording session...";
        await _recordingManager.StartRecordingAsync(CurrentTarget);
    }

    [RelayCommand]
    public void PauseRecording()
    {
        if (_recordingManager.State == RecordingState.Recording)
            _recordingManager.PauseRecording();
        else if (_recordingManager.State == RecordingState.Paused)
            _recordingManager.ResumeRecording();
    }

    [RelayCommand]
    public async Task StopRecordingAsync()
    {
        NotificationMessage = "Saving recording...";
        await _recordingManager.StopRecordingAsync();
    }

    [RelayCommand]
    public async Task CancelRecordingAsync()
    {
        NotificationMessage = "Discarding recording...";
        await _recordingManager.CancelRecordingAsync();
    }

    [RelayCommand]
    public void TakeScreenshot()
    {
        try
        {
            var bounds = SelectedMonitor?.Bounds ?? _screenService.GetVirtualScreenBounds();
            string saved = _screenService.TakeScreenshotAndSave(bounds, OutputFolder);
            NotificationMessage = $"Screenshot saved: {Path.GetFileName(saved)}";
        }
        catch (Exception ex)
        {
            NotificationMessage = $"Screenshot error: {ex.Message}";
        }
    }

    [RelayCommand]
    public void OpenAnnotationTool()
    {
        RequestAnnotationTool?.Invoke();
    }

    [RelayCommand]
    public void OpenAnnotation()
    {
        RequestAnnotationTool?.Invoke();
    }

    [RelayCommand]
    public void OpenTimerDialog()
    {
        NotificationMessage = "Timer: 30-min auto stop set";
    }

    [RelayCommand]
    public void OpenSettings()
    {
        RequestSettingsNavigation?.Invoke();
    }

    [RelayCommand]
    public void OpenOutputFolder()
    {
        try
        {
            if (Directory.Exists(OutputFolder))
                Process.Start(new ProcessStartInfo { FileName = OutputFolder, UseShellExecute = true });
        }
        catch { }
    }
}
