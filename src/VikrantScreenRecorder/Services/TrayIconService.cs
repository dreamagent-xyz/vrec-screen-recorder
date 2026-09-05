using System;
using System.Drawing;
using System.Windows.Forms;

namespace VikrantScreenRecorder.Services;

public interface ITrayIconService : IDisposable
{
    void Initialize(Icon icon);
    void UpdateStatus(string statusText, bool isRecording);
    event Action? StartStopClicked;
    event Action? PauseResumeClicked;
    event Action? OpenRecordingsClicked;
    event Action? SettingsClicked;
    event Action? ExitClicked;
    event Action? DoubleClicked;
}

public class TrayIconService : ITrayIconService
{
    private NotifyIcon? _notifyIcon;
    private ToolStripMenuItem? _startStopItem;
    private ToolStripMenuItem? _pauseResumeItem;

    public event Action? StartStopClicked;
    public event Action? PauseResumeClicked;
    public event Action? OpenRecordingsClicked;
    public event Action? SettingsClicked;
    public event Action? ExitClicked;
    public event Action? DoubleClicked;

    public void Initialize(Icon icon)
    {
        var contextMenu = new ContextMenuStrip();

        _startStopItem = new ToolStripMenuItem("Start Recording", null, (s, e) => StartStopClicked?.Invoke());
        _pauseResumeItem = new ToolStripMenuItem("Pause Recording", null, (s, e) => PauseResumeClicked?.Invoke()) { Enabled = false };
        var libraryItem = new ToolStripMenuItem("Open Recordings", null, (s, e) => OpenRecordingsClicked?.Invoke());
        var settingsItem = new ToolStripMenuItem("Settings", null, (s, e) => SettingsClicked?.Invoke());
        var exitItem = new ToolStripMenuItem("Exit", null, (s, e) => ExitClicked?.Invoke());

        contextMenu.Items.Add(_startStopItem);
        contextMenu.Items.Add(_pauseResumeItem);
        contextMenu.Items.Add(new ToolStripSeparator());
        contextMenu.Items.Add(libraryItem);
        contextMenu.Items.Add(settingsItem);
        contextMenu.Items.Add(new ToolStripSeparator());
        contextMenu.Items.Add(exitItem);

        _notifyIcon = new NotifyIcon
        {
            Icon = icon,
            Text = "Vikrant Screen Recorder",
            ContextMenuStrip = contextMenu,
            Visible = true
        };

        _notifyIcon.DoubleClick += (s, e) => DoubleClicked?.Invoke();
    }

    public void UpdateStatus(string statusText, bool isRecording)
    {
        if (_notifyIcon == null) return;

        string tooltip = $"Vikrant Screen Recorder - {statusText}";
        if (tooltip.Length > 63) tooltip = tooltip[..63];
        _notifyIcon.Text = tooltip;

        if (_startStopItem != null)
        {
            _startStopItem.Text = isRecording ? "Stop Recording" : "Start Recording";
        }
        if (_pauseResumeItem != null)
        {
            _pauseResumeItem.Enabled = isRecording;
        }
    }

    public void Dispose()
    {
        if (_notifyIcon != null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _notifyIcon = null;
        }
    }
}
