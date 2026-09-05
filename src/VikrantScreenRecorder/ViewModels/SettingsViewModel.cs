using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Forms;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VikrantScreenRecorder.Models;
using VikrantScreenRecorder.Services;

namespace VikrantScreenRecorder.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsService _settingsService;
    private readonly IAudioCaptureService _audioService;
    private readonly IWebcamService _webcamService;
    private readonly IEncoderService _encoderService;

    [ObservableProperty]
    private string _outputDirectory = string.Empty;

    [ObservableProperty]
    private bool _startWithWindows;

    [ObservableProperty]
    private bool _minimizeToTray;

    [ObservableProperty]
    private bool _confirmBeforeStopping;

    [ObservableProperty]
    private bool _showNotifications;

    // Video
    [ObservableProperty]
    private string _selectedResolution = "Native";

    [ObservableProperty]
    private int _selectedFps = 60;

    [ObservableProperty]
    private string _selectedEncoder = "Auto";

    [ObservableProperty]
    private string _selectedQuality = "High";

    [ObservableProperty]
    private int _customBitrateKbps = 8000;

    [ObservableProperty]
    private string _detectedGpuEncoder = "None";

    // Audio
    [ObservableProperty]
    private AudioDeviceInfo? _selectedSystemAudioDevice;

    [ObservableProperty]
    private AudioDeviceInfo? _selectedMicrophoneDevice;

    [ObservableProperty]
    private float _microphoneGain = 1.0f;

    // Webcam
    [ObservableProperty]
    private WebcamDeviceInfo? _selectedWebcamDevice;

    [ObservableProperty]
    private string _webcamShape = "Circle";

    [ObservableProperty]
    private double _webcamSize = 220;

    // Watermark
    [ObservableProperty]
    private bool _watermarkEnabled = true;

    [ObservableProperty]
    private string _watermarkText = "Made by Vikrant Rana";

    [ObservableProperty]
    private int _watermarkFontSize = 22;

    [ObservableProperty]
    private double _watermarkOpacity = 0.8;

    [ObservableProperty]
    private int _watermarkBottomMargin = 20;

    // Hotkeys
    [ObservableProperty]
    private string _hotkeyStartStop = "F9";

    [ObservableProperty]
    private string _hotkeyPauseResume = "F10";

    [ObservableProperty]
    private string _hotkeyCancel = "Shift+F9";

    [ObservableProperty]
    private string _saveToastMessage = string.Empty;

    public ObservableCollection<string> Resolutions { get; } = new()
    {
        "Native", "3840x2160", "2560x1440", "1920x1080", "1600x900", "1280x720"
    };

    public ObservableCollection<int> FpsOptions { get; } = new() { 24, 30, 60 };

    public ObservableCollection<string> Encoders { get; } = new()
    {
        "Auto", "NVENC", "QuickSync", "AMF", "libx264"
    };

    public ObservableCollection<string> Qualities { get; } = new()
    {
        "Low", "Medium", "High", "Very High", "Custom"
    };

    public ObservableCollection<string> WebcamShapes { get; } = new()
    {
        "Circle", "RoundedRectangle", "Rectangle"
    };

    public ObservableCollection<AudioDeviceInfo> PlaybackDevices { get; } = new();
    public ObservableCollection<AudioDeviceInfo> RecordingDevices { get; } = new();
    public ObservableCollection<WebcamDeviceInfo> WebcamDevices { get; } = new();

    public SettingsViewModel(
        ISettingsService settingsService,
        IAudioCaptureService audioService,
        IWebcamService webcamService,
        IEncoderService encoderService)
    {
        _settingsService = settingsService;
        _audioService = audioService;
        _webcamService = webcamService;
        _encoderService = encoderService;

        DetectedGpuEncoder = _encoderService.DetectedHardwareEncoder;
        LoadDevices();
        LoadSettings();
    }

    private void LoadDevices()
    {
        PlaybackDevices.Clear();
        foreach (var d in _audioService.GetPlaybackDevices())
        {
            PlaybackDevices.Add(d);
        }

        RecordingDevices.Clear();
        foreach (var d in _audioService.GetRecordingDevices())
        {
            RecordingDevices.Add(d);
        }

        WebcamDevices.Clear();
        foreach (var w in _webcamService.GetWebcamDevices())
        {
            WebcamDevices.Add(w);
        }
    }

    private void LoadSettings()
    {
        var s = _settingsService.Current;
        OutputDirectory = s.OutputDirectory;
        StartWithWindows = s.StartWithWindows;
        MinimizeToTray = s.MinimizeToTray;
        ConfirmBeforeStopping = s.ConfirmBeforeStopping;
        ShowNotifications = s.ShowNotifications;

        SelectedResolution = s.Resolution;
        SelectedFps = s.Fps;
        SelectedEncoder = s.Encoder;
        SelectedQuality = s.Quality;
        CustomBitrateKbps = s.CustomBitrateKbps;

        // Select proper audio & webcam items
        SelectedSystemAudioDevice = PlaybackDevices.FirstOrDefault(d => d.Id == s.SelectedSystemAudioDeviceId) 
            ?? PlaybackDevices.FirstOrDefault(d => d.IsDefault) 
            ?? PlaybackDevices.FirstOrDefault();

        SelectedMicrophoneDevice = RecordingDevices.FirstOrDefault(d => d.Id == s.SelectedMicrophoneDeviceId) 
            ?? RecordingDevices.FirstOrDefault(d => d.IsDefault) 
            ?? RecordingDevices.FirstOrDefault();

        SelectedWebcamDevice = WebcamDevices.FirstOrDefault(w => w.DevicePath == s.SelectedWebcamId) 
            ?? WebcamDevices.FirstOrDefault();

        MicrophoneGain = s.MicrophoneGain;

        WebcamShape = s.WebcamShape;
        WebcamSize = s.WebcamWidth;

        WatermarkEnabled = s.WatermarkEnabled;
        WatermarkText = s.WatermarkText;
        WatermarkFontSize = s.WatermarkFontSize;
        WatermarkOpacity = s.WatermarkOpacity;
        WatermarkBottomMargin = s.WatermarkBottomMargin;

        HotkeyStartStop = s.HotkeyStartStop;
        HotkeyPauseResume = s.HotkeyPauseResume;
        HotkeyCancel = s.HotkeyCancel;
    }

    [RelayCommand]
    public void BrowseOutputDirectory()
    {
        using var dialog = new FolderBrowserDialog();
        dialog.SelectedPath = OutputDirectory;
        if (dialog.ShowDialog() == DialogResult.OK)
        {
            OutputDirectory = dialog.SelectedPath;
            Save();
        }
    }

    [RelayCommand]
    public void Save()
    {
        var s = _settingsService.Current;
        s.OutputDirectory = OutputDirectory;
        s.StartWithWindows = StartWithWindows;
        s.MinimizeToTray = MinimizeToTray;
        s.ConfirmBeforeStopping = ConfirmBeforeStopping;
        s.ShowNotifications = ShowNotifications;

        s.Resolution = SelectedResolution;
        s.Fps = SelectedFps;
        s.Encoder = SelectedEncoder;
        s.Quality = SelectedQuality;
        s.CustomBitrateKbps = CustomBitrateKbps;

        s.SelectedSystemAudioDeviceId = SelectedSystemAudioDevice?.Id;
        s.SelectedMicrophoneDeviceId = SelectedMicrophoneDevice?.Id;
        s.MicrophoneGain = MicrophoneGain;

        s.SelectedWebcamId = SelectedWebcamDevice?.DevicePath;
        s.WebcamShape = WebcamShape;
        s.WebcamWidth = WebcamSize;
        s.WebcamHeight = WebcamSize;

        s.WatermarkEnabled = WatermarkEnabled;
        s.WatermarkText = WatermarkText;
        s.WatermarkFontSize = WatermarkFontSize;
        s.WatermarkOpacity = WatermarkOpacity;
        s.WatermarkBottomMargin = WatermarkBottomMargin;

        s.HotkeyStartStop = HotkeyStartStop;
        s.HotkeyPauseResume = HotkeyPauseResume;
        s.HotkeyCancel = HotkeyCancel;

        _settingsService.Save();
        SaveToastMessage = "Settings saved successfully!";
        Task.Delay(3000).ContinueWith(_ => SaveToastMessage = string.Empty);
    }
}
