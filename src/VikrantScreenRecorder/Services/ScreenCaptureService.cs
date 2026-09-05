using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using VikrantScreenRecorder.Native;

namespace VikrantScreenRecorder.Services;

public class ScreenCaptureService : IScreenCaptureService
{
    public IReadOnlyList<MonitorInfo> GetMonitors()
    {
        var list = new List<MonitorInfo>();
        var screens = Screen.AllScreens;
        for (int i = 0; i < screens.Length; i++)
        {
            var s = screens[i];
            string primaryTag = s.Primary ? " [Primary]" : "";
            list.Add(new MonitorInfo
            {
                Index = i,
                DeviceName = s.DeviceName,
                DisplayName = $"Monitor {i + 1} ({s.Bounds.Width} x {s.Bounds.Height}){primaryTag}",
                Bounds = s.Bounds,
                IsPrimary = s.Primary
            });
        }
        return list;
    }

    public IReadOnlyList<WindowInfo> GetOpenWindows()
    {
        var windows = new List<WindowInfo>();

        NativeMethods.EnumWindows((hWnd, lParam) =>
        {
            if (!NativeMethods.IsWindowVisible(hWnd))
                return true;

            int length = NativeMethods.GetWindowTextLength(hWnd);
            if (length == 0)
                return true;

            var sb = new StringBuilder(length + 1);
            NativeMethods.GetWindowText(hWnd, sb, sb.Capacity);
            string title = sb.ToString().Trim();

            if (string.IsNullOrWhiteSpace(title) || 
                title == "Program Manager" || 
                title == "Settings" ||
                title == "Windows Input Experience" ||
                title == "Vikrant Screen Recorder")
                return true;

            Rectangle bounds = NativeMethods.GetWindowBounds(hWnd);
            if (bounds.Width <= 100 || bounds.Height <= 100)
                return true;

            string procName = "App";
            try
            {
                NativeMethods.GetWindowThreadProcessId(hWnd, out uint pid);
                if (pid > 0)
                {
                    using var proc = Process.GetProcessById((int)pid);
                    procName = proc.ProcessName;
                }
            }
            catch { }

            windows.Add(new WindowInfo
            {
                Handle = hWnd,
                Title = title,
                ProcessName = procName,
                Bounds = bounds
            });

            return true;
        }, IntPtr.Zero);

        return windows;
    }

    public Rectangle GetVirtualScreenBounds()
    {
        return NativeMethods.GetVirtualScreenBounds();
    }

    public Rectangle NormalizeBounds(Rectangle bounds)
    {
        int w = bounds.Width;
        int h = bounds.Height;
        if (w % 2 != 0) w -= 1;
        if (h % 2 != 0) h -= 1;
        if (w < 64) w = 64;
        if (h < 64) h = 64;
        return new Rectangle(bounds.X, bounds.Y, w, h);
    }

    public BitmapSource? CaptureScreenPreview(Rectangle bounds)
    {
        try
        {
            if (bounds.Width <= 0 || bounds.Height <= 0)
                bounds = GetVirtualScreenBounds();

            using var bmp = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppRgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(bounds.X, bounds.Y, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);
            }

            IntPtr hBitmap = bmp.GetHbitmap();
            try
            {
                var bs = Imaging.CreateBitmapSourceFromHBitmap(
                    hBitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()
                );
                bs.Freeze();
                return bs;
            }
            finally
            {
                DeleteObject(hBitmap);
            }
        }
        catch
        {
            return null;
        }
    }

    public string TakeScreenshotAndSave(Rectangle bounds, string outputDirectory)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
            bounds = GetVirtualScreenBounds();

        Directory.CreateDirectory(outputDirectory);
        string filename = $"Screenshot_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.png";
        string filePath = Path.Combine(outputDirectory, filename);

        using var bmp = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.CopyFromScreen(bounds.X, bounds.Y, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);
        }
        bmp.Save(filePath, ImageFormat.Png);
        return filePath;
    }

    [System.Runtime.InteropServices.DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);
}
