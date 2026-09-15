using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Views;

public sealed class ModListView : ViewBase
{
    private readonly StackPanel _stackPanel = new() { Spacing = 6, Margin = new Avalonia.Thickness(12) };
    private readonly TextBlock _status = new() { Text = "Loading mods\u2026" };
    private readonly WrapPanel _modsGrid = new()
    {
        Orientation = Orientation.Horizontal,
        HorizontalAlignment = HorizontalAlignment.Center,
    };
    private int spacing = 12;

    public ModListView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        var root = new ScrollViewer { Content = _stackPanel };

        return root;
    }

    public override async void OnShown()
    {
        try
        {
            var page = await App.Backend.GetAsync<ModsReponse>("mods");
            _stackPanel.Children.Clear();

            var currentModsTitle = new TextBlock
            {
                Text = "Installed mods:",
                FontSize = 28,
                FontWeight = Avalonia.Media.FontWeight.Bold,
            };
            _stackPanel.Children.Add(currentModsTitle);
            PopulateCurrentMods();

            var modsTItle = new TextBlock
            {
                Text = "Other mods: ",
                FontSize = 28,
                FontWeight = Avalonia.Media.FontWeight.Bold,
            };
            _stackPanel.Children.Add(modsTItle);
            _stackPanel.Children.Add(_modsGrid);
            Populate(page);
        }
        catch (Exception ex)
        {
            _status.Text = $"Failed to load mods: {ex.Message}";
        }
    }

    private void PopulateCurrentMods()
    {}

    private void Populate(ModsReponse? page)
    {
        if (page is null || page.Mods.Count == 0)
        {
            _status.Text = "No mods found";
            return;
        }

        _status.Text = $"{page.Total} mods";

        foreach (var mod in page.Mods)
        {
            var tagText = string.Join(", ", mod.Tags.Select(t => t.Name));

            var previewImage = new Image
            {
                Height = 160,
                Width = 300,
                Stretch = Stretch.UniformToFill,
            };

            var row = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16),
                Width = 300,
                BoxShadow = BoxShadows.Parse("0 2 8 0 #22000000"),
                Child = new StackPanel
                {
                    Spacing = 6,
                    Children =
                    {
                        previewImage,
                        new TextBlock { Text = mod.Name, FontWeight = Avalonia.Media.FontWeight.SemiBold },
                        new TextBlock { Text = $"{mod.DownloadsCount} downloads" },
                        new TextBlock { Text = tagText, Foreground = Avalonia.Media.Brushes.DimGray },
                        new TextBlock { Text = $"{mod.Description}", TextWrapping = TextWrapping.Wrap },
                    }
                }
            };

            row.PointerPressed += (_, _) => OnModClicked(mod);

            row.Margin = new Thickness(spacing / 2.0);
            _modsGrid.Children.Add(row);

            LoadThumbnail(previewImage, mod.PreviewUrl);
        }
    }

    private void OnModClicked(Mod mod)
    {
        Console.WriteLine($"Clicked: {mod.Name}");
        Nav.NavigateTo(new ModView(Nav, mod));
    }

    private static async void LoadThumbnail(Image target, string? previewUrl)
    {
        if (string.IsNullOrWhiteSpace(previewUrl)) return;

        try
        {
            var bytes = await App.Backend.GetBytesAsync(previewUrl);
            using var stream = new MemoryStream(bytes);
            target.Source = new Bitmap(stream);
        }
        catch(Exception ex)
        {
            Console.WriteLine($"[Preview] Failed to load '{previewUrl}': {ex}");
        }
    }
}
