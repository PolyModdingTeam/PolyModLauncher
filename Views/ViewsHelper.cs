using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using SkiaSharp;

namespace PolyModLauncher.Views;

public static class ViewsHelper
{
    public static Border CreateCard(List<Control> children, int corderRadius = 10, int thickness = 16,
                                    int width = 300, int stackPanelSpacing = 6, string boxShadowColor = "0 2 8 0 #22000000")
    {
        StackPanel stackPanel = new StackPanel
        {
            Spacing = 6,
            Children = {}
        };

        foreach (Control child in children)
        {
            stackPanel.Children.Add(child);
        }

        Border card = new Border
        {
            CornerRadius = new CornerRadius(corderRadius),
            Padding = new Thickness(thickness),
            Width = width,
            BoxShadow = BoxShadows.Parse(boxShadowColor),
            Child = new StackPanel
            {
                Spacing = stackPanelSpacing,
                Children = { stackPanel }
            }
        };

        return card;
    }

    public static async void FetchImage(Image target, string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;

        try
        {
            var bytes = await App.Backend.GetBytesAsync(url);
            using var stream = new MemoryStream(bytes);
            target.Source = new Bitmap(stream);
        }
        catch(Exception ex)
        {
            Console.WriteLine($"[ViewsHelper] Failed to load the image '{url}': {ex}");
        }
    }
}