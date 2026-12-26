using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace PolyModLauncher.Core;

public static class Assets
{
    private const string AssemblyName = "PolyModLauncher";
    private static readonly Dictionary<string, Task<Bitmap>> LoadedBitmaps = new();

    public static byte[] GetBytes(string relativePath)
    {
        var uri = new Uri($"avares://{AssemblyName}/Assets/{relativePath}");
        using var stream = AssetLoader.Open(uri);
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    public static Bitmap LoadBitmap(string relativePath)
    {
        var bytes = GetBytes(relativePath);
        using var stream = new MemoryStream(bytes);
        return new Bitmap(stream);
    }

    public static Bitmap LoadBitmap(string relativePath, int decodeToWidth)
    {
        var bytes = GetBytes(relativePath);
        using var stream = new MemoryStream(bytes);
        return Bitmap.DecodeToWidth(stream, decodeToWidth, BitmapInterpolationMode.HighQuality);
    }

    public static async void ShowBitmap(Image target, string relativePath, int decodeToWidth)
    {
        string key = $"{relativePath}@{decodeToWidth}";

        if (!LoadedBitmaps.TryGetValue(key, out Task<Bitmap>? loading))
        {
            loading = Task.Run(() => LoadBitmap(relativePath, decodeToWidth));
            LoadedBitmaps[key] = loading;
        }

        target.Source = await loading;
    }
}
