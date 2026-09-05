using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VikrantScreenRecorder.Models;
using VikrantScreenRecorder.Services;

namespace VikrantScreenRecorder.ViewModels;

public partial class LibraryViewModel : ObservableObject
{
    private readonly ISettingsService _settingsService;
    private readonly IThumbnailService _thumbnailService;

    [ObservableProperty]
    private bool _isLoading = false;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private RecordingItem? _selectedItem;

    [ObservableProperty]
    private string _statusSummary = "0 recordings";

    public ObservableCollection<RecordingItem> Recordings { get; } = new();
    private readonly ObservableCollection<RecordingItem> _allRecordings = new();

    public LibraryViewModel(ISettingsService settingsService, IThumbnailService thumbnailService)
    {
        _settingsService = settingsService;
        _thumbnailService = thumbnailService;
    }

    [RelayCommand]
    public async Task RefreshAsync()
    {
        IsLoading = true;
        _allRecordings.Clear();
        Recordings.Clear();

        string folder = _settingsService.Current.OutputDirectory;
        if (Directory.Exists(folder))
        {
            var files = Directory.GetFiles(folder, "*.mp4", SearchOption.TopDirectoryOnly)
                                 .OrderByDescending(f => File.GetCreationTime(f))
                                 .ToList();

            foreach (var file in files)
            {
                var item = await _thumbnailService.GetRecordingDetailsAsync(file);
                _allRecordings.Add(item);
            }
        }

        ApplyFilter();
        IsLoading = false;
    }

    partial void OnSearchQueryChanged(string value)
    {
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        Recordings.Clear();
        var query = SearchQuery.Trim().ToLowerInvariant();

        foreach (var item in _allRecordings)
        {
            if (string.IsNullOrWhiteSpace(query) || item.FileName.ToLowerInvariant().Contains(query))
            {
                Recordings.Add(item);
            }
        }

        StatusSummary = $"{Recordings.Count} recording{(Recordings.Count == 1 ? "" : "s")}";
    }

    [RelayCommand]
    public void Play(RecordingItem? item)
    {
        if (item == null || !File.Exists(item.FilePath)) return;
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = item.FilePath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Unable to play recording: {ex.Message}", "Playback Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    public void OpenFileLocation(RecordingItem? item)
    {
        if (item == null || !File.Exists(item.FilePath)) return;
        try
        {
            Process.Start("explorer.exe", $"/select,\"{item.FilePath}\"");
        }
        catch { }
    }

    [RelayCommand]
    public void CopyPath(RecordingItem? item)
    {
        if (item == null) return;
        try
        {
            System.Windows.Clipboard.SetText(item.FilePath);
        }
        catch { }
    }

    [RelayCommand]
    public void Delete(RecordingItem? item)
    {
        if (item == null) return;

        var result = System.Windows.MessageBox.Show(
            $"Are you sure you want to permanently delete \"{item.FileName}\"?",
            "Confirm Delete",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning
        );

        if (result == System.Windows.MessageBoxResult.Yes)
        {
            try
            {
                if (File.Exists(item.FilePath))
                {
                    File.Delete(item.FilePath);
                }
                _allRecordings.Remove(item);
                Recordings.Remove(item);
                StatusSummary = $"{Recordings.Count} recording{(Recordings.Count == 1 ? "" : "s")}";
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Could not delete file: {ex.Message}", "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }
    }

    [RelayCommand]
    public void OpenOutputFolder()
    {
        string folder = _settingsService.Current.OutputDirectory;
        if (Directory.Exists(folder))
        {
            Process.Start("explorer.exe", folder);
        }
    }
}

