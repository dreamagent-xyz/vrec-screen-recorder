using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VikrantScreenRecorder.Services;

namespace VikrantScreenRecorder.ViewModels;

public partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private string _currentView = "Record";

    public bool IsRecordView => string.Equals(CurrentView, "Record", StringComparison.OrdinalIgnoreCase);
    public bool IsLibraryView => string.Equals(CurrentView, "Library", StringComparison.OrdinalIgnoreCase);
    public bool IsSettingsView => string.Equals(CurrentView, "Settings", StringComparison.OrdinalIgnoreCase);

    public RecordViewModel RecordVM { get; }
    public LibraryViewModel LibraryVM { get; }
    public SettingsViewModel SettingsVM { get; }
    public IRecordingManager RecordingManager { get; }

    public MainViewModel(
        RecordViewModel recordVm,
        LibraryViewModel libraryVm,
        SettingsViewModel settingsVm,
        IRecordingManager recordingManager)
    {
        RecordVM = recordVm;
        LibraryVM = libraryVm;
        SettingsVM = settingsVm;
        RecordingManager = recordingManager;
    }

    partial void OnCurrentViewChanged(string value)
    {
        OnPropertyChanged(nameof(IsRecordView));
        OnPropertyChanged(nameof(IsLibraryView));
        OnPropertyChanged(nameof(IsSettingsView));
    }

    [RelayCommand]
    public void Navigate(string viewName)
    {
        CurrentView = viewName;
        if (string.Equals(viewName, "Library", StringComparison.OrdinalIgnoreCase))
        {
            _ = LibraryVM.RefreshAsync();
        }
    }
}
