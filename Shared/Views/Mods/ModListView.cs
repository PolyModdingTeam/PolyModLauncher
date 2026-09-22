using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Views;

public sealed class ModListView : ViewBase
{
    private const int CardSpacing = 12;
    private const int PreviewSize = 600;

    private readonly StackPanel _stackPanel = new() { Spacing = 6, Margin = new Thickness(12) };
    private readonly TextBlock _installedStatus = new();
    private readonly TextBlock _catalogueStatus = new() { Text = Localization.Get("navigation.mods.loading") };
    private readonly WrapPanel _installedGrid = CreateGrid();
    private readonly WrapPanel _catalogueGrid = CreateGrid();
    private readonly TextBox _searchBox = new() { Watermark = Localization.Get("navigation.mods.searchPlaceholder") };
    private readonly Button _previousPageButton = new();
    private readonly Button _nextPageButton = new();
    private readonly TextBlock _pageLabel = new();

    private Control? _builtView;
    private CancellationTokenSource? _loadCancellation;
    private List<InstalledModEntry> _installedMods = new();
    private HashSet<string> _disabledMods = new(StringComparer.OrdinalIgnoreCase);
    private int _cataloguePage = 1;

    public ModListView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        if (_builtView is not null)
            return _builtView;

        StackPanel page = ViewsHelper.CreatePage(
            Localization.Get("navigation.mods.communityEyebrow"),
            Localization.Get("navigation.mods.catalogue"),
            Localization.Get("navigation.mods.catalogueSubtitle"));

        TabControl tabs = new()
        {
            Margin = new Thickness(0, 12, 0, 0),
            ItemsSource = new[]
            {
                new TabItem
                {
                    Header = Localization.Get("navigation.mods.installedTab"),
                    Content = CreateInstalledContent(),
                },
                new TabItem
                {
                    Header = Localization.Get("navigation.mods.browseTab"),
                    Content = CreateBrowseContent(),
                },
            },
        };

        page.Children.Add(tabs);
        _stackPanel.Children.Add(page);
        _builtView = new ScrollViewer { Content = _stackPanel };
        return _builtView;
    }

    public override void OnShown()
    {
        _ = LoadAsync();
    }

    public override void OnHidden()
    {
        _loadCancellation?.Cancel();
    }

    private Control CreateInstalledContent()
    {
        return new StackPanel
        {
            Spacing = 14,
            Children =
            {
                _installedStatus,
                _installedGrid,
            },
        };
    }

    private Control CreateBrowseContent()
    {
        _previousPageButton.Content = Localization.Get("navigation.mods.previousPage");
        _previousPageButton.Classes.Add("outline");
        _previousPageButton.Click += (_, _) => _ = ChangePageAsync(-1);

        _nextPageButton.Content = Localization.Get("navigation.mods.nextPage");
        _nextPageButton.Classes.Add("primary");
        _nextPageButton.Click += (_, _) => _ = ChangePageAsync(1);

        Button searchButton = ViewsHelper.CreateButton(
            Localization.Get("navigation.mods.search"),
            () => _ = SearchAsync(),
            "primary");

        Grid searchBar = new()
        {
            ColumnDefinitions = new ColumnDefinitions("*, 10, Auto"),
            Children =
            {
                _searchBox,
                searchButton,
            },
        };
        Grid.SetColumn(searchButton, 2);

        StackPanel pagination = new()
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Spacing = 10,
            Children =
            {
                _previousPageButton,
                _pageLabel,
                _nextPageButton,
            },
        };

        return new StackPanel
        {
            Spacing = 14,
            Children =
            {
                searchBar,
                _catalogueStatus,
                _catalogueGrid,
                pagination,
            },
        };
    }

    private async Task LoadAsync()
    {
        _loadCancellation?.Cancel();
        _loadCancellation = new CancellationTokenSource();
        CancellationToken cancellationToken = _loadCancellation.Token;

        _installedStatus.Text = Localization.Get("navigation.mods.loading");
        _catalogueStatus.Text = Localization.Get("navigation.mods.loading");

        try
        {
            _installedMods = await LoadInstalledModsAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            PopulateInstalled();
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception exception)
        {
            _installedStatus.Text = Localization.Get("navigation.mods.loadFailed", exception.Message);
        }

        await LoadCataloguePageAsync(cancellationToken);
    }

    private async Task<List<InstalledModEntry>> LoadInstalledModsAsync(CancellationToken cancellationToken)
    {
        List<InstalledArchive> archives = await InstalledMods.ReadAsync(Settings.ExecutablePath);
        _disabledMods = await PolyModConfig.ReadDisabledModsAsync(Settings.ExecutablePath);

        InstalledModEntry?[] loaded = await Task.WhenAll(archives.Select(async archive =>
        {
            Mod? mod = await LoadModAsync(archive.Id, cancellationToken);
            mod ??= new Mod
            {
                Id = archive.Id,
                Name = Path.GetFileNameWithoutExtension(archive.ArchivePath),
            };
            mod.Checksum = archive.Checksum;
            return new InstalledModEntry(mod, archive);
        }));

        return loaded.Where(entry => entry is not null).Select(entry => entry!).ToList();
    }

    private void PopulateInstalled()
    {
        _installedGrid.Children.Clear();
        foreach (InstalledModEntry installed in _installedMods)
        {
            _installedGrid.Children.Add(CreateModCard(
                installed.Mod,
                installed.Archive,
                _disabledMods.Contains(installed.Mod.Id)));
        }

        _installedStatus.Text = _installedMods.Count == 0
            ? Localization.Get("navigation.mods.noInstalled")
            : Localization.Get("navigation.mods.countInstalledOnly", _installedMods.Count);
    }

    private async Task SearchAsync()
    {
        _cataloguePage = 1;
        await LoadCataloguePageAsync(_loadCancellation?.Token ?? CancellationToken.None);
    }

    private async Task ChangePageAsync(int offset)
    {
        _cataloguePage += offset;
        await LoadCataloguePageAsync(_loadCancellation?.Token ?? CancellationToken.None);
    }

    private async Task LoadCataloguePageAsync(CancellationToken cancellationToken)
    {
        try
        {
            _catalogueStatus.Text = Localization.Get("navigation.mods.loading");
            ModsReponse? catalogue = await BackendApi.GetModsAsync(
                App.Backend,
                _searchBox.Text?.Trim(),
                _cataloguePage,
                cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            PopulateCatalogue(catalogue);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            _catalogueStatus.Text = Localization.Get("navigation.mods.loadFailed", exception.Message);
            UpdatePagination(0, 0, 0);
        }
    }

    private void PopulateCatalogue(ModsReponse? catalogue)
    {
        _catalogueGrid.Children.Clear();
        if (catalogue is null)
        {
            _catalogueStatus.Text = Localization.Get("navigation.mods.catalogueFailed");
            UpdatePagination(0, 0, 0);
            return;
        }

        List<Mod> availableMods = catalogue.Mods
            .Where(mod => !_installedMods.Any(installed =>
                installed.Mod.Id.Equals(mod.Id, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        foreach (Mod mod in availableMods)
            _catalogueGrid.Children.Add(CreateModCard(mod, null));

        _catalogueStatus.Text = catalogue.Total == 0
            ? Localization.Get("navigation.mods.noBrowseResults")
            : Localization.Get("navigation.mods.count", catalogue.Total);
        UpdatePagination(catalogue.Page, catalogue.PageSize, catalogue.Total);
    }

    private void UpdatePagination(int page, int pageSize, int total)
    {
        int safePageSize = Math.Max(1, pageSize);
        int totalPages = total == 0
            ? 0
            : (int)Math.Ceiling(total / (double)safePageSize);
        _pageLabel.Text = totalPages == 0
            ? Localization.Get("navigation.mods.pageEmpty")
            : Localization.Get("navigation.mods.page", page, totalPages);
        _previousPageButton.IsEnabled = page > 1;
        _nextPageButton.IsEnabled = totalPages > 0 && page < totalPages;
    }

    private Control CreateModCard(Mod mod, InstalledArchive? installedArchive, bool isDisabled = false)
    {
        Image previewImage = new()
        {
            Height = 160,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Stretch = Stretch.UniformToFill,
        };
        bool disabled = isDisabled;
        TextBlock status = new()
        {
            Text = installedArchive is null
                ? Localization.Get("navigation.mods.downloads", mod.DownloadsCount)
                : Localization.Get(disabled ? "navigation.mods.disabledLabel" : "navigation.mods.installedLabel"),
            Foreground = AppTheme.PrimaryBrush,
        };
        Button actionButton = installedArchive is null
            ? ViewsHelper.CreateButton(Localization.Get("navigation.mods.install"), () => _ = InstallModAsync(mod), "primary")
            : ViewsHelper.CreateButton(Localization.Get("navigation.mods.remove"), () => _ = RemoveModAsync(installedArchive), "danger");
        Button? disableButton = null;
        if (installedArchive is not null)
        {
            disableButton = ViewsHelper.CreateButton(
                disabled ? Localization.Get("navigation.mods.enable") : Localization.Get("navigation.mods.disable"),
                () => _ = ToggleModDisabledAsync(
                    mod.Id,
                    disabled,
                    disableButton!,
                    value =>
                    {
                        disabled = value;
                        status.Text = Localization.Get(value ? "navigation.mods.disabledLabel" : "navigation.mods.installedLabel");
                    }),
                "outline");
        }

        StackPanel cardContent = new() { Spacing = 6 };
        cardContent.Children.Add(previewImage);
        cardContent.Children.Add(new TextBlock { Text = mod.Name, FontWeight = FontWeight.SemiBold });
        cardContent.Children.Add(status);
        cardContent.Children.Add(new TextBlock { Text = string.Join(", ", mod.Tags.Select(tag => tag.Name)), Foreground = AppTheme.MutedBrush });
        cardContent.Children.Add(new TextBlock { Text = mod.Description ?? Localization.Get("navigation.mods.noDescription"), Foreground = AppTheme.MutedBrush, TextWrapping = TextWrapping.Wrap });
        cardContent.Children.Add(actionButton);
        if (disableButton is not null)
            cardContent.Children.Add(disableButton);

        Border card = ViewsHelper.CreateCard(new Control[] { cardContent }, 300);
        card.Padding = new Thickness(12);
        card.PointerPressed += (_, args) =>
        {
            if (args.Source is not Button)
                OnModClicked(mod);
        };
        card.Margin = new Thickness(CardSpacing / 2.0);
        ViewsHelper.FetchImage(previewImage, mod.PreviewUrl, PreviewSize);
        return card;
    }

    private async Task InstallModAsync(Mod mod)
    {
        try
        {
            _catalogueStatus.Text = Localization.Get("navigation.mods.installing", mod.Name);
            byte[] bytes = await BackendApi.DownloadModAsync(App.Backend, mod.Id);
            await InstalledMods.InstallAsync(Settings.ExecutablePath, mod.Id, bytes);
            Nav.NavigateTo(new ModListView(Nav));
        }
        catch (Exception exception)
        {
            _catalogueStatus.Text = Localization.Get("navigation.mods.installFailed", mod.Name, exception.Message);
        }
    }

    private async Task RemoveModAsync(InstalledArchive archive)
    {
        try
        {
            await PolyModConfig.SetModDisabledAsync(Settings.ExecutablePath, archive.Id, disabled: false);
            await InstalledMods.RemoveAsync(archive.ArchivePath);
            Nav.NavigateTo(new ModListView(Nav));
        }
        catch (Exception exception)
        {
            _installedStatus.Text = Localization.Get("navigation.mods.removeFailed", exception.Message);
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
            await PolyModConfig.SetModDisabledAsync(Settings.ExecutablePath, modId, !isDisabled);
            bool newState = !isDisabled;
            updateState(newState);
            button.Content = Localization.Get(newState ? "navigation.mods.enable" : "navigation.mods.disable");
        }
        catch (Exception exception)
        {
            _installedStatus.Text = Localization.Get("navigation.mods.disableFailed", exception.Message);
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

    private static async Task<Mod?> LoadModAsync(string id, CancellationToken cancellationToken)
    {
        try
        {
            return await BackendApi.GetModAsync(App.Backend, id, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[ModListView] Failed to load installed mod '{id}': {exception.Message}");
            return null;
        }
    }

    private static WrapPanel CreateGrid()
    {
        return new WrapPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
    }

    private sealed record InstalledModEntry(Mod Mod, InstalledArchive Archive);
}