using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Views;

public sealed class ModListView : ViewBase
{
    private readonly StackPanel _stackPanel = new() { Spacing = 6, Margin = new Thickness(12) };
    private readonly TextBlock _status = new() { Text = "Loading mods..." };
    private readonly WrapPanel _installedGrid = CreateGrid();
    private readonly WrapPanel _catalogueGrid = CreateGrid();
    private readonly int spacing = 12;
    private readonly int previewSize = 600;

    public ModListView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        StackPanel page = ViewsHelper.CreatePage("Community", "Mod catalogue", "Browse, search, and discover community mods.");
        page.Children.Add(_status);
        page.Children.Add(new TextBlock { Text = "Installed mods", FontWeight = FontWeight.Bold });
        page.Children.Add(_installedGrid);
        page.Children.Add(new TextBlock { Text = "Catalogue", FontWeight = FontWeight.Bold, Margin = new Thickness(0, 16, 0, 0) });
        page.Children.Add(_catalogueGrid);
        _stackPanel.Children.Add(page);
        return new ScrollViewer { Content = _stackPanel };
    }

    public override async void OnShown()
    {
        try
        {
            Task<ModsReponse?> catalogueTask = BackendApi.GetModsAsync(App.Backend);
            Task<List<InstalledArchive>> installedTask = InstalledMods.ReadAsync(Settings.ExecutablePath);
            ModsReponse? catalogue = await catalogueTask;
            List<InstalledArchive> archives = await installedTask;
            List<InstalledModEntry> installedMods = await LoadInstalledModsAsync(archives);
            Populate(catalogue, installedMods);
        }
        catch (Exception ex)
        {
            _status.Text = $"Failed to load mods: {ex.Message}";
        }
    }

    private async Task<List<InstalledModEntry>> LoadInstalledModsAsync(
        IEnumerable<InstalledArchive> archives)
    {
        InstalledModEntry?[] loaded = await Task.WhenAll(archives.Select(async archive =>
        {
            Mod? mod = await LoadModAsync(archive.Id);
            mod ??= new Mod { Id = archive.Id, Name = Path.GetFileNameWithoutExtension(archive.ArchivePath) };
            mod.Checksum = archive.Checksum;
            return new InstalledModEntry(mod, archive);
        }));
        return loaded.Where(entry => entry is not null).Select(entry => entry!).ToList();
    }

    private void Populate(ModsReponse? catalogue, List<InstalledModEntry> installedMods)
    {
        _installedGrid.Children.Clear();
        _catalogueGrid.Children.Clear();

        List<Mod> catalogueMods = catalogue?.Mods
            .Where(mod => !installedMods.Any(installed =>
                installed.Mod.Id.Equals(mod.Id, StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(mod.Checksum) &&
                mod.Checksum.Equals(installed.Mod.Checksum, StringComparison.OrdinalIgnoreCase)))
            .ToList() ?? new();

        foreach (InstalledModEntry installed in installedMods)
            _installedGrid.Children.Add(CreateModCard(installed.Mod, installed.Archive));
        foreach (Mod mod in catalogueMods)
            _catalogueGrid.Children.Add(CreateModCard(mod, null));

        if (catalogue is null)
        {
            _status.Text = "Failed to load catalogue";
            return;
        }

        _status.Text = installedMods.Count == 0
            ? $"{catalogue.Total} mods"
            : $"{catalogue.Total} mods, {installedMods.Count} installed";
    }

    private Control CreateModCard(Mod mod, InstalledArchive? installedArchive)
    {
        Image previewImage = new()
        {
            Height = 160,
            Width = 300,
            Stretch = Stretch.UniformToFill,
        };
        Button actionButton = installedArchive is null
            ? ViewsHelper.CreateButton("Install", () => _ = InstallModAsync(mod), "primary")
            : ViewsHelper.CreateButton("Remove", () => _ = RemoveModAsync(installedArchive), "danger");

        Border card = new()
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
                    new TextBlock { Text = mod.Name, FontWeight = FontWeight.SemiBold },
                    new TextBlock { Text = installedArchive is null ? $"{mod.DownloadsCount} downloads" : "Installed", Foreground = AppTheme.PrimaryBrush },
                    new TextBlock { Text = string.Join(", ", mod.Tags.Select(tag => tag.Name)), Foreground = AppTheme.MutedBrush },
                    new TextBlock { Text = mod.Description ?? "No description provided.", Foreground = AppTheme.MutedBrush, TextWrapping = TextWrapping.Wrap },
                    actionButton,
                }
            }
        };

        card.PointerPressed += (_, args) =>
        {
            if (args.Source is not Button)
                OnModClicked(mod);
        };
        card.Margin = new Thickness(spacing / 2.0);
        ViewsHelper.FetchImage(previewImage, mod.PreviewUrl, previewSize);
        return card;
    }

    private async Task InstallModAsync(Mod mod)
    {
        try
        {
            _status.Text = $"Installing {mod.Name}...";
            byte[] bytes = await BackendApi.DownloadModAsync(App.Backend, mod.Id);
            await InstalledMods.InstallAsync(Settings.ExecutablePath, mod.Id, bytes);
            Nav.NavigateTo(new ModListView(Nav));
        }
        catch (Exception exception)
        {
            _status.Text = $"Failed to install {mod.Name}: {exception.Message}";
        }
    }

    private async Task RemoveModAsync(InstalledArchive archive)
    {
        try
        {
            await InstalledMods.RemoveAsync(archive.ArchivePath);
            Nav.NavigateTo(new ModListView(Nav));
        }
        catch (Exception exception)
        {
            _status.Text = $"Failed to remove mod: {exception.Message}";
        }
    }

    private void OnModClicked(Mod mod)
    {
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

    private static WrapPanel CreateGrid() => new()
    {
        Orientation = Orientation.Horizontal,
        HorizontalAlignment = HorizontalAlignment.Center,
    };

    private sealed record InstalledModEntry(Mod Mod, InstalledArchive Archive);
}
