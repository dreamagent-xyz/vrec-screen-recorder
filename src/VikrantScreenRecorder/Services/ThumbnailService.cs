using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using VikrantScreenRecorder.Models;

namespace VikrantScreenRecorder.Services;

public class ThumbnailService : IThumbnailService
{
    private readonly string _ffmpegPath;
    private readonly string _cacheFolder;

    public ThumbnailService(IEncoderService encoderService)
    {
        _ffmpegPath = encoderService.FfmpegExecutablePath;
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        _cacheFolder = Path.Combine(appData, "VikrantScreenRecorder", "thumbnails");
        Directory.CreateDirectory(_cacheFolder);
    }

    public async Task<string?> GenerateThumbnailAsync(string videoFilePath)
    {
        if (!File.Exists(videoFilePath)) return null;

        string hash = ComputeHash(videoFilePath);
        string thumbPath = Path.Combine(_cacheFolder, $"{hash}.jpg");

        if (File.Exists(thumbPath)) return thumbPath;

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = _ffmpegPath,
                Arguments = $"-y -ss 00:00:01 -i \"{videoFilePath}\" -vframes 1 -q:v 3 -vf scale=480:-1 \"{thumbPath}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            if (proc != null)
            {
                await proc.WaitForExitAsync();
                if (File.Exists(thumbPath) && new FileInfo(thumbPath).Length > 0)
                {
                    return thumbPath;
                }
            }

            // Fallback for short clips (< 1 second)
            var psiFallback = new ProcessStartInfo
            {
                FileName = _ffmpegPath,
                Arguments = $"-y -ss 00:00:00 -i \"{videoFilePath}\" -vframes 1 -q:v 3 -vf scale=480:-1 \"{thumbPath}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var procFb = Process.Start(psiFallback);
            if (procFb != null)
            {
                await procFb.WaitForExitAsync();
                if (File.Exists(thumbPath)) return thumbPath;
            }
        }
        catch { }

        return null;
    }

    public async Task<RecordingItem> GetRecordingDetailsAsync(string videoFilePath)
    {
        var fi = new FileInfo(videoFilePath);
        var item = new RecordingItem
        {
            FilePath = videoFilePath,
            CreatedAt = fi.CreationTime,
            FileSizeBytes = fi.Length,
            Duration = TimeSpan.Zero,
            Resolution = "1920x1080"
        };

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = _ffmpegPath,
                Arguments = $"-i \"{videoFilePath}\"",
                UseShellExecute = false,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            if (proc != null)
            {
                string err = await proc.StandardError.ReadToEndAsync();
                await proc.WaitForExitAsync();

                // Extract Duration
                var durMatch = Regex.Match(err, @"Duration:\s*(\d{2}):(\d{2}):(\d{2})\.(\d+)");
                if (durMatch.Success)
                {
                    int h = int.Parse(durMatch.Groups[1].Value);
                    int m = int.Parse(durMatch.Groups[2].Value);
                    int s = int.Parse(durMatch.Groups[3].Value);
                    item.Duration = new TimeSpan(h, m, s);
                }

                // Extract Video Resolution
                var resMatch = Regex.Match(err, @"Video:.*,\s*(\d{3,4})x(\d{3,4})");
                if (resMatch.Success)
                {
                    item.Resolution = $"{resMatch.Groups[1].Value}x{resMatch.Groups[2].Value}";
                }
            }
        }
        catch { }

        item.ThumbnailPath = await GenerateThumbnailAsync(videoFilePath);
        return item;
    }

    private static string ComputeHash(string text)
    {
        using var md5 = MD5.Create();
        byte[] bytes = md5.ComputeHash(Encoding.UTF8.GetBytes(text));
        return Convert.ToHexString(bytes);
    }
}
