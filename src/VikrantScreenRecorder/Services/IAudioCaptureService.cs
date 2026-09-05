using System;
using System.Collections.Generic;
using VikrantScreenRecorder.Models;

namespace VikrantScreenRecorder.Services;

public interface IAudioCaptureService : IDisposable
{
    IReadOnlyList<AudioDeviceInfo> GetPlaybackDevices();
    IReadOnlyList<AudioDeviceInfo> GetRecordingDevices();

    event Action<float>? SystemAudioPeakChanged;
    event Action<float>? MicrophonePeakChanged;

    void StartMonitoring();
    void StopMonitoring();

    NAudio.CoreAudioApi.MMDevice? GetDefaultRenderDevice();
    NAudio.CoreAudioApi.MMDevice? GetDefaultCaptureDevice();
}
