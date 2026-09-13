using System.Linq;
using Avalonia.Controls;
using Avalonia.Layout;
using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Views;

public sealed class ModListView : ViewBase
{
    private readonly StackPanel _list = new() { Spacing = 6, Margin = new Avalonia.Thickness(12) };
    private readonly TextBlock _status = new() { Text = "Loading mods\u2026" };

    public ModListView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        var root = new ScrollViewer
        {
            Content = new StackPanel
            {
                Children = { _status, _list },
            },
        };

        return root;
    }

    public override async void OnShown()
    {
        try
        {
            var page = await App.Backend.GetAsync<ModPage>("mods");
            Populate(page);
        }
        catch (Exception ex)
        {
            _status.Text = $"Failed to load mods: {ex.Message}";
        }
    }

    private void Populate(ModPage? page)
    {
        _list.Children.Clear();

        if (page is null || page.Mods.Count == 0)
        {
            _status.Text = "No mods found";
            return;
        }

        _status.Text = $"{page.Total} mods";

        foreach (var mod in page.Mods)
        {
            var tagText = string.Join(", ", mod.Tags.Select(t => t.Name));

            var row = new Border
            {
                Padding = new Avalonia.Thickness(10),
                CornerRadius = new Avalonia.CornerRadius(6),
                Background = Avalonia.Media.Brushes.LightGray,
                Child = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 12,
                    Children =
                    {
                        new TextBlock { Text = mod.Name, FontWeight = Avalonia.Media.FontWeight.SemiBold },
                        new TextBlock { Text = $"{mod.DownloadsCount} downloads" },
                        new TextBlock { Text = tagText, Foreground = Avalonia.Media.Brushes.DimGray },
                    },
                },
            };

            _list.Children.Add(row);
        }
    }
}
