using Avalonia.Controls;
using Avalonia.Media.Imaging;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using PolyModLauncher.Core;

namespace PolyModLauncher.UI;

public static class RemoteImages
{
    private static readonly string CacheFolder = Path.Combine(LauncherFolders.Cache, "images");
    private static readonly ConcurrentDictionary<string, Task<byte[]?>> Downloads = new();
    private static readonly ConcurrentDictionary<string, Bitmap> DecodedImages = new();

    public static async void Show(Image target, string? url, int decodeToWidth = 300,
        BitmapInterpolationMode bitmapInterpolationMode = BitmapInterpolationMode.HighQuality)
    {
        if (string.IsNullOrWhiteSpace(url)) return;

        string cacheKey = $"{url}@{decodeToWidth}";
        if (DecodedImages.TryGetValue(cacheKey, out Bitmap? cached))
        {
            target.Source = cached;
            return;
        }

        try
        {
            byte[]? bytes = await Downloads.GetOrAdd(url, LoadImageAsync);
            if (bytes is null) return;

            Bitmap bitmap = await Task.Run(() => DecodeImage(bytes, decodeToWidth, bitmapInterpolationMode));
            DecodedImages[cacheKey] = bitmap;
            target.Source = bitmap;
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[RemoteImages] Failed to load image '{url}': {exception.Message}");
        }
    }

    private static Bitmap DecodeImage(byte[] bytes, int width, BitmapInterpolationMode interpolationMode)
    {
        using MemoryStream stream = new(bytes);
        return Bitmap.DecodeToWidth(stream, width, interpolationMode);
    }

    private static async Task<byte[]?> LoadImageAsync(string url)
    {
        string cachePath = GetCachePath(url);

        try
        {
            if (File.Exists(cachePath))
                return await File.ReadAllBytesAsync(cachePath);

            byte[] bytes = await App.Backend.GetBytesAsync(url);
            Directory.CreateDirectory(CacheFolder);
            await File.WriteAllBytesAsync(cachePath, bytes);
            return bytes;
        }
        catch (Exception exception)
        {
            Downloads.TryRemove(url, out _);
            Console.WriteLine($"[RemoteImages] Failed to cache image '{url}': {exception.Message}");
            return null;
        }
    }

    private static string GetCachePath(string url)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(url));
        return Path.Combine(CacheFolder, Convert.ToHexString(hash) + ".bin");
    }
}
