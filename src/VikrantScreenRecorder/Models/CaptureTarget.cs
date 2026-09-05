using System.Drawing;

namespace VikrantScreenRecorder.Models;

public class CaptureTarget
{
    public CaptureAreaType Type { get; set; } = CaptureAreaType.FullScreen;
    public string DisplayName { get; set; } = "Full Desktop (All Monitors)";
    public int MonitorIndex { get; set; } = -1;
    public IntPtr WindowHandle { get; set; } = IntPtr.Zero;
    public string WindowTitle { get; set; } = string.Empty;
    public Rectangle Bounds { get; set; } = Rectangle.Empty;

    public override string ToString() => DisplayName;
}
