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
    private readonly TextBlock _status = new() { Text = Localization.Get("mods.loading") };
    private readonly WrapPanel _installedGrid = CreateGrid();
    private readonly WrapPanel _catalogueGrid = CreateGrid();
    private readonly int spacing = 12;
    private readonly int previewSize = 600;
    private Control? _builtView;

    public ModListView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        if (_builtView is not null)
            return _builtView;

        StackPanel page = ViewsHelper.CreatePage(Localization.Get("mods.communityEyebrow"), Localization.Get("mods.catalogue"), Localization.Get("mods.catalogueSubtitle"));
        page.Children.Add(_status);
        page.Children.Add(new TextBlock { Text = Localization.Get("mods.installed"), FontWeight = FontWeight.Bold });
        page.Children.Add(_installedGrid);
        page.Children.Add(new TextBlock { Text = Localization.Get("mods.catalogueHeading"), FontWeight = FontWeight.Bold, Margin = new Thickness(0, 16, 0, 0) });
        page.Children.Add(_catalogueGrid);
        _stackPanel.Children.Add(page);
        _builtView = new ScrollViewer { Content = _stackPanel };
        return _builtView;
    }

    public override async void OnShown()
    {
        try
        {
            Task<ModsReponse?> catalogueTask = BackendApi.GetModsAsync(App.Backend);
            Task<List<InstalledArchive>> installedTask = InstalledMods.ReadAsync(Settings.ExecutablePath);
            ModsReponse? catalogue = await catalogueTask;
            List<InstalledArchive> archives = await installedTask;
            HashSet<string> disabledMods = await PolyConfig.ReadDisabledModsAsync(Settings.ExecutablePath);
            List<InstalledModEntry> installedMods = await LoadInstalledModsAsync(archives);
            Populate(catalogue, installedMods, disabledMods);
        }
        catch (Exception ex)
        {
            _status.Text = Localization.Get("mods.loadFailed", ex.Message);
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

    private void Populate(
        ModsReponse? catalogue,
        List<InstalledModEntry> installedMods,
        HashSet<string> disabledMods)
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
            _installedGrid.Children.Add(CreateModCard(installed.Mod, installed.Archive, disabledMods.Contains(installed.Mod.Id)));
        foreach (Mod mod in catalogueMods)
            _catalogueGrid.Children.Add(CreateModCard(mod, null));

        if (catalogue is null)
        {
            _status.Text = Localization.Get("mods.catalogueFailed");
            return;
        }

        _status.Text = installedMods.Count == 0
            ? Localization.Get("mods.count", catalogue.Total)
            : Localization.Get("mods.countInstalled", catalogue.Total, installedMods.Count);
    }

    private Control CreateModCard(Mod mod, InstalledArchive? installedArchive, bool isDisabled = false)
    {
        Image previewImage = new()
        {
            Height = 160,
            Width = 300,
            Stretch = Stretch.UniformToFill,
        };
        bool disabled = isDisabled;
        TextBlock status = new()
        {
            Text = installedArchive is null
                ? Localization.Get("mods.downloads", mod.DownloadsCount)
                : Localization.Get(disabled ? "mods.disabledLabel" : "mods.installedLabel"),
            Foreground = AppTheme.PrimaryBrush,
        };
        Button actionButton = installedArchive is null
            ? ViewsHelper.CreateButton(Localization.Get("mods.install"), () => _ = InstallModAsync(mod), "primary")
            : ViewsHelper.CreateButton(Localization.Get("mods.remove"), () => _ = RemoveModAsync(installedArchive), "danger");
        Button? disableButton = null;
        if (installedArchive is not null)
        {
            disableButton = ViewsHelper.CreateButton(
                disabled ? Localization.Get("mods.enable") : Localization.Get("mods.disable"),
                () => _ = ToggleModDisabledAsync(
                    mod.Id,
                    disabled,
                    disableButton!,
                    value =>
                    {
                        disabled = value;
                        status.Text = Localization.Get(value ? "mods.disabledLabel" : "mods.installedLabel");
                    }),
                "outline");
        }

        StackPanel cardContent = new()
        {
            Spacing = 6,
        };
        cardContent.Children.Add(previewImage);
        cardContent.Children.Add(new TextBlock { Text = mod.Name, FontWeight = FontWeight.SemiBold });
        cardContent.Children.Add(status);
        cardContent.Children.Add(new TextBlock { Text = string.Join(", ", mod.Tags.Select(tag => tag.Name)), Foreground = AppTheme.MutedBrush });
        cardContent.Children.Add(new TextBlock { Text = mod.Description ?? Localization.Get("mods.noDescription"), Foreground = AppTheme.MutedBrush, TextWrapping = TextWrapping.Wrap });
        cardContent.Children.Add(actionButton);
        if (disableButton is not null)
            cardContent.Children.Add(disableButton);

        Border card = new()
        {
            Background = AppTheme.SurfaceBrush,
            BorderBrush = AppTheme.BorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(12),
            Width = 300,
            Child = cardContent,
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
            _status.Text = Localization.Get("mods.installing", mod.Name);
            byte[] bytes = await BackendApi.DownloadModAsync(App.Backend, mod.Id);
            await InstalledMods.InstallAsync(Settings.ExecutablePath, mod.Id, bytes);
            Nav.NavigateTo(new ModListView(Nav));
        }
        catch (Exception exception)
        {
            _status.Text = Localization.Get("mods.installFailed", mod.Name, exception.Message);
        }
    }

    private async Task RemoveModAsync(InstalledArchive archive)
    {
        try
        {
            await PolyConfig.SetModDisabledAsync(Settings.ExecutablePath, archive.Id, disabled: false);
            await InstalledMods.RemoveAsync(archive.ArchivePath);
            Nav.NavigateTo(new ModListView(Nav));
        }
        catch (Exception exception)
        {
            _status.Text = Localization.Get("mods.removeFailed", exception.Message);
        }
    }

    private async Task ToggleModDisabledAsync(
        string modId,
        bool isDisabled,
        Button button,
        Action<bool> updateState)
    {
        try
        {
            button.IsEnabled = false;
            await PolyConfig.SetModDisabledAsync(Settings.ExecutablePath, modId, !isDisabled);
            bool newState = !isDisabled;
            updateState(newState);
            button.Content = Localization.Get(newState ? "mods.enable" : "mods.disable");
        }
        catch (Exception exception)
        {
            _status.Text = Localization.Get("mods.disableFailed", exception.Message);
        }
        finally
        {
            button.IsEnabled = true;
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
