using System;
using System.Drawing;
using System.Threading.Tasks;
using VikrantScreenRecorder.Models;

namespace VikrantScreenRecorder.Services;

public enum RecordingState
{
    Idle,
    Starting,
    Recording,
    Paused,
    Stopping
}

public interface IRecordingManager : IDisposable
{
    RecordingState State { get; }
    TimeSpan ElapsedTime { get; }
    int CurrentFps { get; }
    Rectangle ActiveCaptureBounds { get; }
    string? CurrentOutputFilePath { get; }

    event Action<RecordingState>? StateChanged;
    event Action<TimeSpan>? TimerTick;
    event Action<string>? ErrorOccurred;

    Task<bool> StartRecordingAsync(CaptureTarget target);
    void PauseRecording();
    void ResumeRecording();
    Task<string?> StopRecordingAsync();
    Task CancelRecordingAsync();
}
