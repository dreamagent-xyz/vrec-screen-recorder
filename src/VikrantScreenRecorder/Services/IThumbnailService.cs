using System;
using System.Threading.Tasks;
using VikrantScreenRecorder.Models;

namespace VikrantScreenRecorder.Services;

public interface IThumbnailService
{
    Task<string?> GenerateThumbnailAsync(string videoFilePath);
    Task<RecordingItem> GetRecordingDetailsAsync(string videoFilePath);
}
