using System;
using VikrantScreenRecorder.Models;

namespace VikrantScreenRecorder.Services;

public interface ISettingsService
{
    AppSettings Current { get; }
    event Action<AppSettings>? SettingsChanged;
    void Save();
    void Reload();
}
