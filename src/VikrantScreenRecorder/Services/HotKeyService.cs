using System;
using System.Windows;
using System.Windows.Interop;
using VikrantScreenRecorder.Native;

namespace VikrantScreenRecorder.Services;

public interface IHotKeyService : IDisposable
{
    void Initialize(Window window);
    void RegisterDefaults(string startStop, string pauseResume, string cancel);
    event Action? StartStopTriggered;
    event Action? PauseResumeTriggered;
    event Action? CancelTriggered;
}

public class HotKeyService : IHotKeyService
{
    private IntPtr _hwnd = IntPtr.Zero;
    private HwndSource? _source;

    private const int HOTKEY_START_STOP = 9001;
    private const int HOTKEY_PAUSE_RESUME = 9002;
    private const int HOTKEY_CANCEL = 9003;

    public event Action? StartStopTriggered;
    public event Action? PauseResumeTriggered;
    public event Action? CancelTriggered;

    public void Initialize(Window window)
    {
        var helper = new WindowInteropHelper(window);
        _hwnd = helper.EnsureHandle();
        _source = HwndSource.FromHwnd(_hwnd);
        _source?.AddHook(HwndHook);
    }

    public void RegisterDefaults(string startStop, string pauseResume, string cancel)
    {
        if (_hwnd == IntPtr.Zero) return;

        UnregisterAll();
        RegisterKey(HOTKEY_START_STOP, startStop);
        RegisterKey(HOTKEY_PAUSE_RESUME, pauseResume);
        RegisterKey(HOTKEY_CANCEL, cancel);
    }

    private void RegisterKey(int id, string keyStr)
    {
        if (string.IsNullOrWhiteSpace(keyStr)) return;

        uint mod = NativeMethods.MOD_NOREPEAT;
        string key = keyStr.Trim();

        if (key.Contains("Ctrl+", StringComparison.OrdinalIgnoreCase)) { mod |= NativeMethods.MOD_CONTROL; key = key.Replace("Ctrl+", "", StringComparison.OrdinalIgnoreCase); }
        if (key.Contains("Alt+", StringComparison.OrdinalIgnoreCase)) { mod |= NativeMethods.MOD_ALT; key = key.Replace("Alt+", "", StringComparison.OrdinalIgnoreCase); }
        if (key.Contains("Shift+", StringComparison.OrdinalIgnoreCase)) { mod |= NativeMethods.MOD_SHIFT; key = key.Replace("Shift+", "", StringComparison.OrdinalIgnoreCase); }

        if (Enum.TryParse<System.Windows.Forms.Keys>(key, true, out var vk))
        {
            NativeMethods.RegisterHotKey(_hwnd, id, mod, (uint)vk);
        }
    }

    private void UnregisterAll()
    {
        if (_hwnd != IntPtr.Zero)
        {
            NativeMethods.UnregisterHotKey(_hwnd, HOTKEY_START_STOP);
            NativeMethods.UnregisterHotKey(_hwnd, HOTKEY_PAUSE_RESUME);
            NativeMethods.UnregisterHotKey(_hwnd, HOTKEY_CANCEL);
        }
    }

    private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            if (id == HOTKEY_START_STOP)
            {
                StartStopTriggered?.Invoke();
                handled = true;
            }
            else if (id == HOTKEY_PAUSE_RESUME)
            {
                PauseResumeTriggered?.Invoke();
                handled = true;
            }
            else if (id == HOTKEY_CANCEL)
            {
                CancelTriggered?.Invoke();
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        UnregisterAll();
        _source?.RemoveHook(HwndHook);
        _source = null;
    }
}
