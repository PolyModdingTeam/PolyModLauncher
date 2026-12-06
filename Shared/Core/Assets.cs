using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace PolyModLauncher.Core;

public static class Assets
{
    private const string AssemblyName = "PolyModLauncher";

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
}
