using System;
using System.IO;
using System.Text.Json;
using VikrantScreenRecorder.Models;

namespace VikrantScreenRecorder.Services;

public class SettingsService : ISettingsService
{
    private readonly string _settingsFilePath;
    private AppSettings _settings;

    public AppSettings Current => _settings;
    public event Action<AppSettings>? SettingsChanged;

    public SettingsService()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string folder = Path.Combine(appData, "VikrantScreenRecorder");
        Directory.CreateDirectory(folder);
        _settingsFilePath = Path.Combine(folder, "settings.json");

        _settings = LoadInternal();
        EnsureOutputDirectory();
        if (!File.Exists(_settingsFilePath)) { Save(); }
    }

    private AppSettings LoadInternal()
    {
        try
        {
            if (File.Exists(_settingsFilePath))
            {
                string json = File.ReadAllText(_settingsFilePath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json);
                if (loaded != null)
                {
                    return loaded;
                }
            }
        }
        catch
        {
            // Fallback to defaults on corrupt config
        }

        var defaultSettings = new AppSettings();
        return defaultSettings;
    }

    private void EnsureOutputDirectory()
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(_settings.OutputDirectory))
            {
                Directory.CreateDirectory(_settings.OutputDirectory);
            }
        }
        catch
        {
            // Fallback to desktop or local temp if invalid
            _settings.OutputDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
                "Vikrant Screen Recorder"
            );
            Directory.CreateDirectory(_settings.OutputDirectory);
        }
    }

    public void Save()
    {
        try
        {
            EnsureOutputDirectory();
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(_settings, options);
            File.WriteAllText(_settingsFilePath, json);
            SettingsChanged?.Invoke(_settings);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SettingsService] Failed to save settings: {ex.Message}");
        }
    }

    public void Reload()
    {
        _settings = LoadInternal();
        SettingsChanged?.Invoke(_settings);
    }
}

