using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using VikrantScreenRecorder.Native;
using VikrantScreenRecorder.Services;

namespace VikrantScreenRecorder.Views;

public partial class FloatingBarWindow : Window
{
    private readonly IRecordingManager _recordingManager;
    private readonly IAudioCaptureService _audioService;
    private bool _isPaused;

    public FloatingBarWindow(IRecordingManager recordingManager, IAudioCaptureService audioService)
    {
        InitializeComponent();
        _recordingManager = recordingManager;
        _audioService = audioService;

        Loaded += FloatingBarWindow_Loaded;

        _recordingManager.TimerTick += elapsed =>
        {
            Dispatcher.InvokeAsync(() =>
            {
                TimerText.Text = elapsed.ToString(@"hh\:mm\:ss");
                ResFpsText.Text = $"{_recordingManager.ActiveCaptureBounds.Width}x{_recordingManager.ActiveCaptureBounds.Height} @ {_recordingManager.CurrentFps}fps";
            });
        };

        _audioService.SystemAudioPeakChanged += peak =>
        {
            Dispatcher.InvokeAsync(() => SysAudioBar.Value = peak);
        };

        _audioService.MicrophonePeakChanged += peak =>
        {
            Dispatcher.InvokeAsync(() => MicAudioBar.Value = peak);
        };
    }

    private void FloatingBarWindow_Loaded(object sender, RoutedEventArgs e)
    {
        Left = (SystemParameters.PrimaryScreenWidth - Width) / 2;
        Top = 30;

        var helper = new WindowInteropHelper(this);
        NativeMethods.SetWindowDisplayAffinity(helper.Handle, NativeMethods.WDA_EXCLUDEFROMCAPTURE);
    }

    private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void PauseButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isPaused)
        {
            _recordingManager.ResumeRecording();
            _isPaused = false;
            PauseButton.Content = "||";
        }
        else
        {
            _recordingManager.PauseRecording();
            _isPaused = true;
            PauseButton.Content = ">";
        }
    }

    private async void StopButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
        await _recordingManager.StopRecordingAsync();
    }

    private async void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
        await _recordingManager.CancelRecordingAsync();
    }
}
