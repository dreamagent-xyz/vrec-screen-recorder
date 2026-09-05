using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Media.Imaging;
using VikrantScreenRecorder.Models;

namespace VikrantScreenRecorder.Services;

public class MonitorInfo
{
    public int Index { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public Rectangle Bounds { get; set; }
    public bool IsPrimary { get; set; }

    public override string ToString() => DisplayName;
}

public class WindowInfo
{
    public IntPtr Handle { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ProcessName { get; set; } = string.Empty;
    public Rectangle Bounds { get; set; }

    public override string ToString() => $"{Title} ({ProcessName})";
}

public interface IScreenCaptureService
{
    IReadOnlyList<MonitorInfo> GetMonitors();
    IReadOnlyList<WindowInfo> GetOpenWindows();
    Rectangle GetVirtualScreenBounds();
    Rectangle NormalizeBounds(Rectangle bounds);
    BitmapSource? CaptureScreenPreview(Rectangle bounds);
    string TakeScreenshotAndSave(Rectangle bounds, string outputDirectory);
}
