using System;
using System.IO;

namespace VikrantScreenRecorder.Models;

public class AppSettings
{
    // General
    public string OutputDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
        "Vikrant Screen Recorder"
    );
    public bool StartWithWindows { get; set; } = false;
    public bool MinimizeToTray { get; set; } = true;
    public bool ConfirmBeforeStopping { get; set; } = false;
    public bool ShowNotifications { get; set; } = true;

    // Recording Mode & Target
    public RecordingMode SelectedMode { get; set; } = RecordingMode.ScreenSystemAudioAndMic;
    public CaptureAreaType CaptureArea { get; set; } = CaptureAreaType.FullScreen;
    public int SelectedMonitorIndex { get; set; } = 0;

    // Video
    public string Resolution { get; set; } = "Native"; // Native, 3840x2160, 2560x1440, 1920x1080, 1600x900, 1280x720
    public int Fps { get; set; } = 60; // 24, 30, 60
    public string Encoder { get; set; } = "Auto"; // Auto, NVENC, QuickSync, AMF, libx264
    public string Quality { get; set; } = "High"; // Low, Medium, High, Very High, Custom
    public int CustomBitrateKbps { get; set; } = 8000;

    // Audio
    public bool SystemAudioEnabled { get; set; } = true;
    public bool MicrophoneEnabled { get; set; } = true;
    public string? SelectedSystemAudioDeviceId { get; set; }
    public string? SelectedMicrophoneDeviceId { get; set; }
    public float MicrophoneGain { get; set; } = 1.0f;

    // Webcam
    public bool WebcamEnabled { get; set; } = false;
    public string? SelectedWebcamId { get; set; }
    public string WebcamShape { get; set; } = "Circle"; // Rectangle, RoundedRectangle, Circle
    public double WebcamX { get; set; } = 50;
    public double WebcamY { get; set; } = 50;
    public double WebcamWidth { get; set; } = 220;
    public double WebcamHeight { get; set; } = 220;

    // "Made by Vikrant Rana" Watermark
    public bool WatermarkEnabled { get; set; } = true;
    public string WatermarkText { get; set; } = "Made by Vikrant Rana";
    public int WatermarkFontSize { get; set; } = 22;
    public double WatermarkOpacity { get; set; } = 0.80;
    public int WatermarkBottomMargin { get; set; } = 20;

    // Hotkeys
    public string HotkeyStartStop { get; set; } = "F9";
    public string HotkeyPauseResume { get; set; } = "F10";
    public string HotkeyCancel { get; set; } = "Shift+F9";
}
