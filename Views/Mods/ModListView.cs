using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Views;

public sealed class ModListView : ViewBase
{
    private readonly StackPanel _stackPanel = new() { Spacing = 6, Margin = new Avalonia.Thickness(12) };
    private readonly TextBlock _status = new() { Text = "Loading mods..." };
    private readonly WrapPanel _modsGrid = new()
    {
        Orientation = Orientation.Horizontal,
        HorizontalAlignment = HorizontalAlignment.Center,
    };
    private readonly int spacing = 12;
    private readonly int previewSize = 600;

    public ModListView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        StackPanel page = ViewsHelper.CreatePage("Community", "Mod catalogue", "Browse, search, and discover community mods.");
        page.Children.Add(_status);
        page.Children.Add(_modsGrid);
        _stackPanel.Children.Add(page);
        return new ScrollViewer { Content = _stackPanel };
    }

    public override async void OnShown()
    {
        try
        {
            Task<ModsReponse?> catalogueTask = BackendApi.GetModsAsync(App.Backend);
            Task<HashSet<string>> installedTask = InstalledMods.ReadIdsAsync(Settings.ExecutablePath);
            ModsReponse? page = await catalogueTask;
            HashSet<string> installedIds = await installedTask;

            if (page is not null)
            {
                HashSet<string> visibleIds = page.Mods
                    .Select(mod => mod.Id)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                Mod?[] installedMods = await Task.WhenAll(
                    installedIds
                        .Where(id => !visibleIds.Contains(id))
                        .Select(LoadModAsync));
                page.Mods.AddRange(installedMods.Where(mod => mod is not null)!);
            }

            Populate(page, installedIds);
        }
        catch (Exception ex)
        {
            _status.Text = $"Failed to load mods: {ex.Message}";
        }
    }

    private void Populate(ModsReponse? page, HashSet<string> installedIds)
    {
        _modsGrid.Children.Clear();
        if (page is null || page.Mods.Count == 0)
        {
            _status.Text = "No mods found";
            return;
        }

        int installedCount = page.Mods.Count(mod => mod.IsInstalled);
        _status.Text = installedCount == 0
            ? $"{page.Total} mods"
            : $"{page.Total} mods, {installedCount} installed";

        foreach (var mod in page.Mods)
        {
            mod.IsInstalled = installedIds.Contains(mod.Id);
            string tagText = string.Join(", ", mod.Tags.Select(t => t.Name));

            Image previewImage = new()
            {
                Height = 160,
                Width = 300,
                Stretch = Stretch.UniformToFill,
            };

            Border row = new()
            {
                Background = AppTheme.SurfaceBrush,
                BorderBrush = AppTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12),
                Width = 300,
                Child = new StackPanel
                {
                    Spacing = 6,
                    Children =
                    {
                        previewImage,
                        new TextBlock { Text = mod.Name, FontWeight = Avalonia.Media.FontWeight.SemiBold },
                        new TextBlock { Text = "Installed", Foreground = AppTheme.PrimaryBrush, IsVisible = mod.IsInstalled },
                        new TextBlock { Text = $"{mod.DownloadsCount} downloads" },
                        new TextBlock { Text = tagText, Foreground = AppTheme.MutedBrush },
                        new TextBlock { Text = mod.Description ?? "No description provided.", Foreground = AppTheme.MutedBrush, TextWrapping = TextWrapping.Wrap },
                    }
                }
            };

            row.PointerPressed += (_, _) => OnModClicked(mod);

            row.Margin = new Thickness(spacing / 2.0);
            _modsGrid.Children.Add(row);

            ViewsHelper.FetchImage(previewImage, mod.PreviewUrl, previewSize);
        }
    }

    private void OnModClicked(Mod mod)
    {
        Console.WriteLine($"Clicked: {mod.Name}");
        Nav.NavigateTo(new ModView(Nav, mod));
    }

    private static async Task<Mod?> LoadModAsync(string id)
    {
        try
        {
            return await BackendApi.GetModAsync(App.Backend, id);
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[ModListView] Failed to load installed mod '{id}': {exception.Message}");
            return null;
        }
    }
}
