using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Views;

public static class ViewsHelper
{
    private static readonly string ImageCacheDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PolyModLauncher", "images");
    private static readonly ConcurrentDictionary<string, Task<byte[]?>> ImageRequests = new();

    public static Border CreateCard(IEnumerable<Control> children, double width = double.NaN)
    {
        StackPanel content = new()
        {
            Spacing = 10,
        };

        foreach (Control child in children)
            content.Children.Add(child);

        Border card = new()
        {
            Background = AppTheme.SurfaceBrush,
            BorderBrush = AppTheme.BorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(16),
            Child = content,
        };

        if (!double.IsNaN(width))
            card.Width = width;

        return card;
    }

    public static StackPanel CreatePage(string eyebrow, string title, string subtitle)
    {
        StackPanel page = new()
        {
            Spacing = 8,
            MaxWidth = 1180,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(28, 32),
        };
        page.Children.Add(new TextBlock { Text = eyebrow.ToUpperInvariant(), Classes = { "eyebrow" } });
        page.Children.Add(new TextBlock { Text = title, Classes = { "page-title" } });
        page.Children.Add(new TextBlock { Text = subtitle, Classes = { "page-subtitle" } });
        return page;
    }

    public static Button CreateButton(string text, Action click, string styleClass = "outline")
    {
        Button button = new() { Content = text, Classes = { styleClass } };
        button.Click += (_, _) => click();
        return button;
    }

    public static Border CreateTag(string text, string? color = null)
    {
        return new Border
        {
            Background = color is null ? AppTheme.TagBrush : new SolidColorBrush(Color.Parse(color)),
            CornerRadius = new CornerRadius(20),
            Padding = new Thickness(8, 3),
            Child = new TextBlock { Text = text, FontSize = 11, Foreground = AppTheme.BaseContentBrush },
        };
    }

    public static StackPanel CreateTagRow(IEnumerable<ModTag> tags)
    {
        StackPanel row = new() { Orientation = Orientation.Horizontal, Spacing = 6 };
        foreach (ModTag tag in tags)
            row.Children.Add(CreateTag(tag.Name, tag.Color));
        return row;
    }

    public static async void FetchImage(Image target, string? url, int decodeToWidth = 300,
        BitmapInterpolationMode bitmapInterpolationMode = BitmapInterpolationMode.HighQuality)
    {
        if (string.IsNullOrWhiteSpace(url)) return;

        try
        {
            byte[]? bytes = await ImageRequests.GetOrAdd(url, LoadImageAsync);
            if (bytes is null) return;

            using MemoryStream stream = new(bytes);
            target.Source = Bitmap.DecodeToWidth(stream, decodeToWidth, bitmapInterpolationMode);
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[ViewsHelper] Failed to load image '{url}': {exception.Message}");
        }
    }

    private static async Task<byte[]?> LoadImageAsync(string url)
    {
        string cachePath = GetCachePath(url);

        try
        {
            if (File.Exists(cachePath))
                return await File.ReadAllBytesAsync(cachePath);

            byte[] bytes = await App.Backend.GetBytesAsync(url);
            Directory.CreateDirectory(ImageCacheDirectory);
            await File.WriteAllBytesAsync(cachePath, bytes);
            return bytes;
        }
        catch (Exception exception)
        {
            ImageRequests.TryRemove(url, out _);
            Console.WriteLine($"[ViewsHelper] Failed to cache image '{url}': {exception.Message}");
            return null;
        }
    }

    private static string GetCachePath(string url)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(url));
        return Path.Combine(ImageCacheDirectory, Convert.ToHexString(hash) + ".bin");
    }
}