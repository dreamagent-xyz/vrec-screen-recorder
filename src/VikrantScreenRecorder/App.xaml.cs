using System;
using System.Drawing;
using System.IO;
using System.Windows;
using VikrantScreenRecorder.Native;
using VikrantScreenRecorder.Services;
using VikrantScreenRecorder.ViewModels;
using VikrantScreenRecorder.Views;

namespace VikrantScreenRecorder;

public partial class App : System.Windows.Application
{
    private ISettingsService? _settingsService;
    private IScreenCaptureService? _screenService;
    private IAudioCaptureService? _audioService;
    private IWebcamService? _webcamService;
    private IEncoderService? _encoderService;
    private IThumbnailService? _thumbnailService;
    private IRecordingManager? _recordingManager;
    private IHotKeyService? _hotKeyService;
    private ITrayIconService? _trayService;

    private FloatingBarWindow? _floatingBar;
    private WebcamOverlayWindow? _webcamOverlay;
    private MainWindow? _mainWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Global crash safety protection
        AppDomain.CurrentDomain.UnhandledException += (s, args) =>
        {
            LogCrash("AppDomain Crash", args.ExceptionObject as Exception);
            _recordingManager?.StopRecordingAsync().GetAwaiter().GetResult();
        };

        DispatcherUnhandledException += (s, args) =>
        {
            LogCrash("Dispatcher Crash", args.Exception);
            args.Handled = true;
            System.Windows.MessageBox.Show($"An error occurred: {args.Exception.Message}", "Vikrant Screen Recorder", MessageBoxButton.OK, MessageBoxImage.Warning);
        };

        // Initialize Services
        _settingsService = new SettingsService();
        _screenService = new ScreenCaptureService();
        _audioService = new AudioCaptureService();
        _webcamService = new WebcamService();
        _encoderService = new EncoderService();
        _thumbnailService = new ThumbnailService(_encoderService);
        _recordingManager = new RecordingManager(_settingsService, _screenService, _encoderService, _audioService);
        _hotKeyService = new HotKeyService();
        _trayService = new TrayIconService();

        // Initialize ViewModels
        var recordVm = new RecordViewModel(_settingsService, _screenService, _audioService, _webcamService, _recordingManager);
        var libraryVm = new LibraryViewModel(_settingsService, _thumbnailService);
        var settingsVm = new SettingsViewModel(_settingsService, _audioService, _webcamService, _encoderService);
        var mainVm = new MainViewModel(recordVm, libraryVm, settingsVm, _recordingManager);

        // Wire Region Selector and Window Picker
        recordVm.RequestCustomRegionSelection += () =>
        {
            var selector = new RegionSelectorWindow();
            if (selector.ShowDialog() == true)
            {
                recordVm.SetCustomRegionTarget(selector.SelectedRegion);
            }
        };

        recordVm.RequestWindowSelection += () =>
        {
            var windows = _screenService.GetOpenWindows();
            var picker = new WindowPickerWindow(windows);
            if (picker.ShowDialog() == true && picker.SelectedWindow != null)
            {
                recordVm.SetWindowTarget(picker.SelectedWindow);
            }
        };

                // Wire Annotation Tool and Settings Navigation
        recordVm.RequestAnnotationTool += () =>
        {
            var annot = new AnnotationWindow();
            annot.Show();
        };

        recordVm.RequestSettingsNavigation += () =>
        {
            mainVm.Navigate("Settings");
        };

        _settingsService.SettingsChanged += s =>
        {
            recordVm.SyncFromSettings();
            recordVm.RefreshPreview();
        };

        // Wire Floating Bar and Webcam Overlay during recording
        _recordingManager.StateChanged += state =>
        {
            Dispatcher.InvokeAsync(() =>
            {
                if (state == RecordingState.Recording)
                {
                    if (_floatingBar == null || !_floatingBar.IsLoaded)
                    {
                        _floatingBar = new FloatingBarWindow(_recordingManager, _audioService);
                        _floatingBar.Show();
                    }

                    if (_settingsService.Current.WebcamEnabled)
                    {
                        if (_webcamOverlay == null || !_webcamOverlay.IsLoaded)
                        {
                            _webcamOverlay = new WebcamOverlayWindow(_settingsService);
                            _webcamOverlay.Show();
                        }
                    }

                    _trayService.UpdateStatus("Recording...", true);
                }
                else if (state == RecordingState.Idle)
                {
                    _floatingBar?.Close();
                    _floatingBar = null;

                    _webcamOverlay?.Close();
                    _webcamOverlay = null;

                    _trayService.UpdateStatus("Ready", false);
                    _ = libraryVm.RefreshAsync();
                }
            });
        };

        // Initialize Tray Icon
        Icon appIcon = LoadAppIcon();
        _trayService.Initialize(appIcon);
        _trayService.StartStopClicked += async () =>
        {
            if (_recordingManager.State == RecordingState.Recording)
                await _recordingManager.StopRecordingAsync();
            else if (_recordingManager.State == RecordingState.Idle)
                await _recordingManager.StartRecordingAsync(recordVm.CurrentTarget);
        };
        _trayService.PauseResumeClicked += () =>
        {
            if (_recordingManager.State == RecordingState.Recording)
                _recordingManager.PauseRecording();
            else if (_recordingManager.State == RecordingState.Paused)
                _recordingManager.ResumeRecording();
        };
        _trayService.OpenRecordingsClicked += () =>
        {
            ShowMainWindow();
            mainVm.Navigate("Library");
        };
        _trayService.SettingsClicked += () =>
        {
            ShowMainWindow();
            mainVm.Navigate("Settings");
        };
        _trayService.DoubleClicked += () => ShowMainWindow();
        _trayService.ExitClicked += () =>
        {
            _trayService.Dispose();
            Shutdown();
        };

        // Initialize MainWindow
        _mainWindow = new MainWindow(mainVm);
        _mainWindow.Loaded += (s, ev) =>
        {
            _hotKeyService.Initialize(_mainWindow);
            var set = _settingsService.Current;
            _hotKeyService.RegisterDefaults(set.HotkeyStartStop, set.HotkeyPauseResume, set.HotkeyCancel);

            _hotKeyService.StartStopTriggered += async () =>
            {
                if (_recordingManager.State == RecordingState.Recording)
                    await _recordingManager.StopRecordingAsync();
                else if (_recordingManager.State == RecordingState.Idle)
                    await _recordingManager.StartRecordingAsync(recordVm.CurrentTarget);
            };

            _hotKeyService.PauseResumeTriggered += () =>
            {
                if (_recordingManager.State == RecordingState.Recording)
                    _recordingManager.PauseRecording();
                else if (_recordingManager.State == RecordingState.Paused)
                    _recordingManager.ResumeRecording();
            };

            _hotKeyService.CancelTriggered += async () =>
            {
                if (_recordingManager.State == RecordingState.Recording || _recordingManager.State == RecordingState.Paused)
                    await _recordingManager.CancelRecordingAsync();
            };
        };

        _mainWindow.Show();
        _ = libraryVm.RefreshAsync();
    }

    private void ShowMainWindow()
    {
        if (_mainWindow != null)
        {
            _mainWindow.Show();
            _mainWindow.WindowState = WindowState.Normal;
            _mainWindow.Activate();
        }
    }

    private Icon LoadAppIcon()
    {
        try
        {
            string icoPath = Path.Combine(AppContext.BaseDirectory, "Resources", "app.ico");
            if (File.Exists(icoPath)) return new Icon(icoPath);
        }
        catch { }
        return SystemIcons.Application;
    }

    private void LogCrash(string title, Exception? ex)
    {
        try
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string crashLog = Path.Combine(appData, "VikrantScreenRecorder", "logs", "crash.log");
            Directory.CreateDirectory(Path.GetDirectoryName(crashLog)!);
            File.AppendAllText(crashLog, $"[{DateTime.Now}] {title}: {ex?.ToString()}{Environment.NewLine}");
        }
        catch { }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotKeyService?.Dispose();
        _trayService?.Dispose();
        _audioService?.Dispose();
        _recordingManager?.Dispose();
        base.OnExit(e);
    }
}



