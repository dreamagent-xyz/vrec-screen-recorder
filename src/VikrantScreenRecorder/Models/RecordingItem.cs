using System;
using System.IO;

namespace VikrantScreenRecorder.Models;

public class RecordingItem
{
    public string FilePath { get; set; } = string.Empty;
    public string FileName => Path.GetFileName(FilePath);
    public string DirectoryPath => Path.GetDirectoryName(FilePath) ?? string.Empty;
    public string? ThumbnailPath { get; set; }
    public DateTime CreatedAt { get; set; }
    public TimeSpan Duration { get; set; }
    public long FileSizeBytes { get; set; }
    public string Resolution { get; set; } = "1920x1080";

    public string FormattedDuration => Duration.Hours > 0 
        ? Duration.ToString(@"hh\:mm\:ss") 
        : Duration.ToString(@"mm\:ss");

    public string FormattedFileSize
    {
        get
        {
            if (FileSizeBytes < 1024)
                return $"{FileSizeBytes} B";
            if (FileSizeBytes < 1024 * 1024)
                return $"{FileSizeBytes / 1024.0:F1} KB";
            if (FileSizeBytes < 1024 * 1024 * 1024)
                return $"{FileSizeBytes / (1024.0 * 1024):F1} MB";
            return $"{FileSizeBytes / (1024.0 * 1024 * 1024):F2} GB";
        }
    }

    public string FormattedDate => CreatedAt.ToString("MMM dd, yyyy  hh:mm tt");
}
