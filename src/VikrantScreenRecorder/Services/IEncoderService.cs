using System;
using System.Threading.Tasks;
using VikrantScreenRecorder.Models;

namespace VikrantScreenRecorder.Services;

public interface IEncoderService : IDisposable
{
    string FfmpegExecutablePath { get; }
    bool IsFfmpegAvailable { get; }
    string DetectedHardwareEncoder { get; }

    Task<bool> StartVideoAsync(int width, int height, int fps, string encoderPreference, string quality, int customBitrateKbps);
    void WriteVideoFrame(byte[] bgraBytes);
    void WriteVideoFrame(IntPtr scan0, int length);
    Task<string> FinalizeRecordingAsync(string outputFilePath, string? sysWavPath, string? micWavPath, RecordingMode mode);
    Task CancelAsync();
}
