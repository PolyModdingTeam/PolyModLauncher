using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Material.Icons;
using Material.Icons.Avalonia;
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
    private static readonly ConcurrentDictionary<string, Bitmap> DecodedImages = new();

    public static Thickness PageMargin
    {
        get
        {
            return Platforms.Current.IsMobile ? new Thickness(16, 20) : new Thickness(28, 32);
        }
    }

    public static async Task LetScreenUpdateAsync()
    {
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
    }

    public static Control CreateSplitRow(Control left, Control right)
    {
        if (Platforms.Current.IsMobile)
            return new StackPanel { Spacing = 12, Children = { left, right } };

        Grid row = new() { ColumnDefinitions = new ColumnDefinitions("*, Auto") };
        Grid.SetColumn(left, 0);
        Grid.SetColumn(right, 1);
        row.Children.Add(left);
        row.Children.Add(right);
        return row;
    }

    public static Control CreateHorizontalScroller(Control content)
    {
        return new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = content,
        };
    }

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
            Padding = new Thickness(16),
            Child = content,
        };
        card.Classes.Add("card");

        if (!double.IsNaN(width))
            card.Width = width;

        return card;
    }

    public static Border CreateCard(params Control[] children)
    {
        return CreateCard((IEnumerable<Control>)children);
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

    public static void OpenUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return;

        try
        {
            Platforms.Current.OpenUrl(url);
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[ViewsHelper] Couldn't open '{url}': {exception.Message}");
        }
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

        string cacheKey = $"{url}@{decodeToWidth}";
        if (DecodedImages.TryGetValue(cacheKey, out Bitmap? cached))
        {
            target.Source = cached;
            return;
        }

        try
        {
            byte[]? bytes = await ImageRequests.GetOrAdd(url, LoadImageAsync);
            if (bytes is null) return;

            Bitmap bitmap = await Task.Run(() => DecodeImage(bytes, decodeToWidth, bitmapInterpolationMode));
            DecodedImages[cacheKey] = bitmap;
            target.Source = bitmap;
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[ViewsHelper] Failed to load image '{url}': {exception.Message}");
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

    // ---- Icons -----------------------------------------------------------

    public static MaterialIcon CreateIcon(MaterialIconKind kind, double size = 16, IBrush? brush = null)
    {
        return new MaterialIcon
        {
            Kind = kind,
            Width = size,
            Height = size,
            Foreground = brush ?? AppTheme.BaseContentBrush,
            VerticalAlignment = VerticalAlignment.Center,
        };
    }

    // ---- Bottom navigation pill -------------------------------------------

    public static Button CreateNavButton(string text, MaterialIconKind icon, bool isActive, Action click)
    {
        bool isMobile = Platforms.Current.IsMobile;
        MaterialIcon buttonIcon = CreateIcon(icon, isMobile ? 22 : 16, isActive ? AppTheme.PrimaryContentBrush : AppTheme.BaseContentBrush);
        TextBlock label = new()
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = isActive ? AppTheme.PrimaryContentBrush : AppTheme.BaseContentBrush,
        };

        StackPanel content = new()
        {
            Orientation = isMobile ? Orientation.Vertical : Orientation.Horizontal,
            Spacing = isMobile ? 2 : 8,
            Children = { buttonIcon, label },
        };

        Button button = new() { Content = content, Classes = { "navlink" }, Cursor = new Cursor(StandardCursorType.Hand) };
        if (isActive)
            button.Classes.Add("active");

        if (isMobile)
        {
            label.FontSize = 10;
            button.Padding = new Thickness(2, 8);
            button.Margin = new Thickness(2, 0);
            button.CornerRadius = new CornerRadius(14);
            button.HorizontalAlignment = HorizontalAlignment.Stretch;
            button.HorizontalContentAlignment = HorizontalAlignment.Center;
        }

        button.Click += (_, _) => click();
        return button;
    }

    // ---- Toggle switch (avoids the default Fluent ToggleSwitch look/labels) ----

    public static Border CreateToggle(bool initialValue, Action<bool> onChanged, bool isEnabled = true)
    {
        const double width = 42, height = 24, thumbSize = 18;

        Border thumb = new()
        {
            Width = thumbSize,
            Height = thumbSize,
            CornerRadius = new CornerRadius(thumbSize / 2),
            Background = AppTheme.BaseContentBrush,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(initialValue ? width - thumbSize - 3 : 3, 3, 0, 0),
            IsHitTestVisible = false,
        };

        Border track = new()
        {
            Width = width,
            Height = height,
            CornerRadius = new CornerRadius(height / 2),
            Background = initialValue ? AppTheme.PrimaryBrush : AppTheme.Base300Brush,
            BorderBrush = AppTheme.BorderBrush,
            BorderThickness = new Thickness(isEnabled ? 0 : 1),
            Opacity = isEnabled ? 1 : 0.5,
            Child = thumb,
            Cursor = isEnabled ? new Cursor(StandardCursorType.Hand) : Cursor.Default,
        };

        bool value = initialValue;
        if (isEnabled)
        {
            void Flip()
            {
                value = !value;
                track.Background = value ? AppTheme.PrimaryBrush : AppTheme.Base300Brush;
                thumb.Margin = new Thickness(value ? width - thumbSize - 3 : 3, 3, 0, 0);
                onChanged(value);
            }

            Gestures.SetIsHoldingEnabled(track, false);
            track.Tapped += (_, _) => Flip();
            track.DoubleTapped += (_, _) => Flip();
        }

        return track;
    }

    // ---- Full-width status banner (e.g. "Could not load the version list.") ----

    public static Border CreateBanner(MaterialIconKind icon, string text, string? actionText = null, Action? action = null)
    {
        MaterialIcon bannerIcon = CreateIcon(icon, 18, AppTheme.WarningContentBrush);
        bannerIcon.Margin = new Thickness(0, 0, 10, 0);
        DockPanel.SetDock(bannerIcon, Dock.Left);

        DockPanel left = new()
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                bannerIcon,
                new TextBlock { Text = text, Foreground = AppTheme.WarningContentBrush, FontWeight = FontWeight.Medium, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap },
            },
        };

        Grid grid = new() { ColumnDefinitions = new ColumnDefinitions("*, Auto") };
        Grid.SetColumn(left, 0);
        grid.Children.Add(left);

        if (actionText is not null && action is not null)
        {
            Button actionButton = new()
            {
                Content = actionText,
                Background = AppTheme.WarningContentBrush,
                Foreground = AppTheme.WarningBrush,
                BorderThickness = new Thickness(0),
                FontWeight = FontWeight.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0),
            };
            actionButton.Click += (_, _) => action();
            Grid.SetColumn(actionButton, 1);
            grid.Children.Add(actionButton);
        }

        return new Border { Classes = { "banner-warning" }, Child = grid };
    }

    // ---- Misc --------------------------------------------------------------

    public static string FormatFileSize(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB" };
        double size = bytes;
        int unitIndex = 0;
        while (size >= 1024 && unitIndex < units.Length - 1)
        {
            size /= 1024;
            unitIndex++;
        }

        return unitIndex == 0 ? $"{bytes} {units[0]}" : $"{size:0.#} {units[unitIndex]}";
    }
}
