using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Material.Icons;
using Material.Icons.Avalonia;
using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Views;

public sealed class CatalogueView : ViewBase, IDisposable
{
    private const int PreviewSize = 600;

    private readonly TextBlock _resultsLabel = new() { Foreground = AppTheme.MutedBrush, TextWrapping = TextWrapping.Wrap };
    private readonly Panel _grid = CreateGrid();
    private readonly TextBox _searchBox = new()
    {
        Watermark = Localization.Get("mods.searchPlaceholder"),
        HorizontalAlignment = HorizontalAlignment.Left,
        Width = 360,
        Margin = new Thickness(0, 0, 16, 0),
    };
    private readonly StackPanel _tagFilters = new() { Orientation = Orientation.Horizontal, Spacing = 8 };
    private readonly Button _previousPageButton = new();
    private readonly Button _nextPageButton = new();
    private readonly TextBlock _pageLabel = new() { Foreground = AppTheme.MutedBrush, VerticalAlignment = VerticalAlignment.Center };

    private CancellationTokenSource? _loadCancellation;
    private List<Mod> _currentPageMods = new();
    private static Dictionary<string, string?> _installedVersions = new(StringComparer.OrdinalIgnoreCase);
    private string? _selectedTag;
    private SortMode _sortMode = SortMode.Trending;
    private int _page = 1;
    private int _totalPages;
    private string _lastSearch = "";
    private DateTime _lastScrollTime;
    private static List<string> _allTags = new();
    private int _renderCount;
    private readonly List<(SortMode Mode, ToggleButton Button, MaterialIcon? Icon)> _sortButtons = new();

    private enum SortMode { Trending, Downloads, Name, Date, Rating }

    public CatalogueView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        StackPanel page = new()
        {
            MaxWidth = 1180,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = ViewsHelper.PageMargin,
            Spacing = 16,
        };

        StackPanel heading = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Children =
            {
                ViewsHelper.CreateIcon(MaterialIconKind.Puzzle, 26, AppTheme.PrimaryBrush),
                new TextBlock { Text = Localization.Get("mods.catalogue"), FontSize = 22, FontWeight = FontWeight.Bold },
            },
        };

        page.Children.Add(heading);
        page.Children.Add(new TextBlock { Text = Localization.Get("mods.catalogueSubtitle"), Foreground = AppTheme.MutedBrush, TextWrapping = TextWrapping.Wrap });

        page.Children.Add(BuildSearchRow());
        page.Children.Add(BuildFilterRow());
        page.Children.Add(_resultsLabel);
        page.Children.Add(_grid);
        page.Children.Add(BuildPaginationRow());

        ScrollViewer scroller = new()
        {
            Content = page,
            HorizontalContentAlignment = HorizontalAlignment.Center,
        };

        if (Platforms.Current.IsMobile)
            scroller.ScrollChanged += (_, _) => _lastScrollTime = DateTime.UtcNow;

        return scroller;
    }

    private static Panel CreateGrid()
    {
        if (Platforms.Current.IsMobile)
            return new StackPanel { Spacing = 12 };

        return new WrapPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
    }

    private bool WasJustScrolled()
    {
        return DateTime.UtcNow - _lastScrollTime < TimeSpan.FromMilliseconds(400);
    }

    public override void OnShown()
    {
        InstallTracker.Changed += RenderGrid;
        _ = LoadTagsAsync();
        _ = LoadPageAsync();
    }

    public override void OnHidden()
    {
        InstallTracker.Changed -= RenderGrid;
        _loadCancellation?.Cancel();
        _renderCount++;
    }

    public void Dispose()
    {
        _loadCancellation?.Dispose();
        _loadCancellation = null;
    }

    private Control BuildSearchRow()
    {
        _searchBox.KeyDown += (_, args) =>
        {
            if (args.Key == Avalonia.Input.Key.Enter)
                _ = SearchAsync();
        };

        ToggleButton MakeSortIcon(SortMode mode, MaterialIconKind icon)
        {
            MaterialIcon glyph = ViewsHelper.CreateIcon(icon, 16, AppTheme.MutedBrush);
            ToggleButton button = new() { Content = glyph, Classes = { "icon-chip" } };
            button.Click += (_, _) => SetSort(mode);
            _sortButtons.Add((mode, button, glyph));
            return button;
        }

        ToggleButton MakeSortText(SortMode mode, string text)
        {
            ToggleButton button = new() { Content = text, Classes = { "chip" } };
            button.Click += (_, _) => SetSort(mode);
            _sortButtons.Add((mode, button, null));
            return button;
        }

        StackPanel sortRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            Children =
            {
                MakeSortIcon(SortMode.Trending, MaterialIconKind.Fire),
                MakeSortIcon(SortMode.Downloads, MaterialIconKind.Download),
                MakeSortText(SortMode.Name, Localization.Get("mods.sortName")),
                MakeSortText(SortMode.Date, Localization.Get("mods.sortDate")),
                MakeSortText(SortMode.Rating, Localization.Get("mods.sortRating")),
            },
        };

        UpdateSortButtons();

        if (Platforms.Current.IsMobile)
        {
            _searchBox.Width = double.NaN;
            _searchBox.HorizontalAlignment = HorizontalAlignment.Stretch;
            _searchBox.Margin = new Thickness(0);
            return new StackPanel { Spacing = 12, Children = { _searchBox, ViewsHelper.CreateHorizontalScroller(sortRow) } };
        }

        Grid grid = new() { ColumnDefinitions = new ColumnDefinitions("*, Auto"), VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(_searchBox, 0);
        Grid.SetColumn(sortRow, 1);
        grid.Children.Add(_searchBox);
        grid.Children.Add(sortRow);
        return grid;
    }

    private Control BuildFilterRow()
    {
        StackPanel row = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children =
            {
                ViewsHelper.CreateIcon(MaterialIconKind.TagOutline, 14, AppTheme.MutedBrush),
                new TextBlock { Text = Localization.Get("mods.filter"), Foreground = AppTheme.MutedBrush, VerticalAlignment = VerticalAlignment.Center },
                _tagFilters,
            },
        };
        RebuildTagFilters();
        return Platforms.Current.IsMobile ? ViewsHelper.CreateHorizontalScroller(row) : row;
    }

    private void RebuildTagFilters()
    {
        _tagFilters.Children.Clear();

        ToggleButton allChip = new() { Content = Localization.Get("mods.filterAll"), Classes = { "chip" }, IsChecked = _selectedTag is null };
        allChip.Click += (_, _) => SetTagFilter(null);
        _tagFilters.Children.Add(allChip);

        foreach (string tag in _allTags)
        {
            ToggleButton chip = new() { Content = tag, Classes = { "chip" }, IsChecked = string.Equals(_selectedTag, tag, StringComparison.OrdinalIgnoreCase) };
            chip.Click += (_, _) => SetTagFilter(tag);
            _tagFilters.Children.Add(chip);
        }
    }

    private Control BuildPaginationRow()
    {
        _previousPageButton.Content = Localization.Get("mods.previousPage");
        _previousPageButton.Classes.Add("outline");
        _previousPageButton.Click += (_, _) => ChangePage(-1);

        _nextPageButton.Content = Localization.Get("mods.nextPage");
        _nextPageButton.Classes.Add("outline");
        _nextPageButton.Click += (_, _) => ChangePage(1);

        return new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Spacing = 10,
            Children = { _previousPageButton, _pageLabel, _nextPageButton },
        };
    }

    private void SetSort(SortMode mode)
    {
        _sortMode = mode;
        UpdateSortButtons();
        _page = 1;
        _ = LoadPageAsync();
    }

    private void UpdateSortButtons()
    {
        foreach ((SortMode mode, ToggleButton button, MaterialIcon? icon) in _sortButtons)
        {
            bool isSelected = mode == _sortMode;
            button.IsChecked = isSelected;
            button.BorderBrush = isSelected ? AppTheme.PrimaryBrush : AppTheme.BorderBrush;

            if (icon is not null)
            {
                button.Background = isSelected ? AppTheme.PrimaryBrush : AppTheme.SurfaceBrush;
                icon.Foreground = isSelected ? AppTheme.PrimaryContentBrush : AppTheme.MutedBrush;
            }
            else
            {
                button.Foreground = isSelected ? AppTheme.PrimaryBrush : AppTheme.MutedBrush;
            }
        }
    }

    private void SetTagFilter(string? tag)
    {
        _selectedTag = tag;
        _page = 1;
        RebuildTagFilters();
        _ = LoadPageAsync();
    }

    private static string SortValue(SortMode mode)
    {
        return mode switch
        {
            SortMode.Downloads => "downloads-high",
            SortMode.Name => "name-asc",
            SortMode.Date => "newest",
            SortMode.Rating => "rating-high",
            _ => "popularity-high",
        };
    }

    private async Task SearchAsync()
    {
        _page = 1;
        await LoadPageAsync();
    }

    private void ChangePage(int offset)
    {
        int target = _page + offset;
        if (target < 1) return;
        if (_totalPages > 0 && target > _totalPages) return;

        _page = target;
        _ = LoadPageAsync();
    }

    private async Task LoadPageAsync()
    {
        _loadCancellation?.Cancel();
        _loadCancellation = new CancellationTokenSource();
        CancellationToken cancellationToken = _loadCancellation.Token;

        string search = _searchBox.Text?.Trim() ?? "";
        if (!string.Equals(search, _lastSearch, StringComparison.Ordinal))
        {
            _lastSearch = search;
            _page = 1;
        }

        string sort = SortValue(_sortMode);
        int requestedPage = _page;
        string cacheKey = $"{search}|{sort}|{_selectedTag}|{requestedPage}";

        ModsReponse? cached = CatalogueCache.Get(cacheKey);
        if (cached is not null)
            ShowCatalogue(cached, requestedPage);
        else
            _resultsLabel.Text = Localization.Get("mods.loading");

        try
        {
            Task<Dictionary<string, string?>> readingInstalled = ReadInstalledVersionsAsync();
            ModsReponse? catalogue = await BackendApi.GetModsAsync(
                App.Backend, search, requestedPage, sort, _selectedTag, cancellationToken);
            _installedVersions = await readingInstalled;
            if (cancellationToken.IsCancellationRequested) return;

            if (catalogue is not null)
                CatalogueCache.Set(cacheKey, catalogue);

            ShowCatalogue(catalogue, requestedPage);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[CatalogueView] {exception.Message}");
            if (cached is null)
                _resultsLabel.Text = Localization.Get("mods.catalogueFailed");
        }
    }

    private async Task LoadTagsAsync()
    {
        if (_allTags.Count > 0)
            return;

        try
        {
            List<ModTag>? tags = await BackendApi.GetTagsAsync(App.Backend);
            if (tags is null)
                return;

            _allTags = tags.Select(tag => tag.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            RebuildTagFilters();
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[CatalogueView] Couldn't load tags: {exception.Message}");
        }
    }

    private static async Task<Dictionary<string, string?>> ReadInstalledVersionsAsync()
    {
        Dictionary<string, string?> versions = new(StringComparer.OrdinalIgnoreCase);

        try
        {
            foreach (InstalledArchive archive in await InstalledMods.ReadAsync(Settings.ExecutablePath))
                versions[archive.Id] = archive.Version;
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[CatalogueView] Couldn't read installed mods: {exception.Message}");
        }

        return versions;
    }

    private void ShowCatalogue(ModsReponse? catalogue, int requestedPage)
    {
        _currentPageMods = catalogue?.Mods ?? new List<Mod>();
        RenderGrid();

        int page = catalogue is { Page: > 0 } ? catalogue.Page : requestedPage;
        int total = catalogue?.Total ?? 0;
        int pageSize = Math.Max(1, catalogue?.PageSize ?? 1);
        _totalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize);

        _resultsLabel.Text = total == 0 ? Localization.Get("mods.noBrowseResults") : Localization.Get("mods.count", total);
        _pageLabel.Text = _totalPages == 0 ? Localization.Get("mods.pageEmpty") : Localization.Get("mods.page", page, _totalPages);
        _previousPageButton.IsEnabled = page > 1;
        _nextPageButton.IsEnabled = _totalPages > 0 && page < _totalPages;
    }

    private async void RenderGrid()
    {
        _renderCount++;
        int thisRender = _renderCount;
        List<Mod> mods = _currentPageMods;

        while (_grid.Children.Count > mods.Count)
            _grid.Children.RemoveAt(_grid.Children.Count - 1);

        for (int index = 0; index < mods.Count; index++)
        {
            string cardContent = DescribeCard(mods[index]);
            bool hasOldCard = index < _grid.Children.Count;
            if (hasOldCard && cardContent.Equals(_grid.Children[index].Tag))
                continue;

            Border card = CreateModCard(mods[index]);
            card.Tag = cardContent;

            if (hasOldCard)
                _grid.Children[index] = card;
            else
                _grid.Children.Add(card);

            await ViewsHelper.LetScreenUpdateAsync();
            if (thisRender != _renderCount)
                return;
        }
    }

    private static string DescribeCard(Mod mod)
    {
        bool isInstalled = _installedVersions.TryGetValue(mod.Id, out string? installedVersion);
        string tags = string.Join(",", mod.Tags.Select(tag => tag.Name + tag.Color));

        return string.Join("|",
            mod.Id, mod.Name, mod.Description, mod.PreviewUrl, DescribeAuthors(mod), mod.DownloadsCount, tags,
            mod.LatestVerifiedVersion?.Version, isInstalled, installedVersion, InstallTracker.IsRunning(mod.Id));
    }

    private static string DescribeAuthors(Mod mod)
    {
        if (mod.Authors.Count > 0)
            return string.Join(", ", mod.Authors.Select(author => author.Name));

        return string.IsNullOrWhiteSpace(mod.OwnerId)
            ? Localization.Get("mods.communityOwner")
            : mod.OwnerId;
    }

    private Border CreateModCard(Mod mod)
    {
        bool isMobile = Platforms.Current.IsMobile;

        Image previewImage = new()
        {
            Height = isMobile ? 64 : 160,
            Width = isMobile ? 64 : 280,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Stretch = Stretch.UniformToFill,
        };
        ViewsHelper.FetchImage(previewImage, mod.PreviewUrl, PreviewSize);

        StackPanel authorRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 14,
            Children =
            {
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 4,
                    Children = { ViewsHelper.CreateIcon(MaterialIconKind.AccountCircleOutline, 14, AppTheme.MutedBrush), new TextBlock { Text = DescribeAuthors(mod), Foreground = AppTheme.MutedBrush, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = isMobile ? 110 : 170 } },
                },
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 4,
                    Children = { ViewsHelper.CreateIcon(MaterialIconKind.Download, 14, AppTheme.MutedBrush), new TextBlock { Text = mod.DownloadsCount.ToString(CultureInfo.CurrentCulture), Foreground = AppTheme.MutedBrush, FontSize = 12 } },
                },
            },
        };

        TextBlock name = new() { Text = mod.Name, FontWeight = FontWeight.SemiBold, FontSize = 16 };

        StackPanel content = new()
        {
            Spacing = 6,
            Children =
            {
                isMobile ? CreateMobileCardHeader(previewImage, name, authorRow) : CreateCardHeader(previewImage, name, authorRow),
                new TextBlock
                {
                    Text = mod.Description ?? Localization.Get("mods.noDescription"),
                    Foreground = AppTheme.MutedBrush,
                    TextWrapping = TextWrapping.Wrap,
                    MaxLines = 2,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                },
                ViewsHelper.CreateTagRow(mod.Tags),
            },
        };

        bool isInstalling = InstallTracker.IsRunning(mod.Id);
        bool isInstalled = _installedVersions.TryGetValue(mod.Id, out string? installedVersion);
        string? latestVersion = mod.LatestVerifiedVersion?.Version;
        bool hasUpdate = isInstalled
            && !string.IsNullOrWhiteSpace(latestVersion)
            && !string.Equals(installedVersion, latestVersion, StringComparison.OrdinalIgnoreCase);

        string buttonText;
        if (isInstalling)
            buttonText = Localization.Get("mods.installingLabel");
        else if (hasUpdate)
            buttonText = Localization.Get("mods.update");
        else if (isInstalled)
            buttonText = Localization.Get("mods.installedLabel");
        else
            buttonText = Localization.Get("mods.install");

        Button installButton = ViewsHelper.CreateButton(
            buttonText,
            () =>
            {
                if (!WasJustScrolled())
                    _ = InstallModAsync(mod);
            },
            isInstalled && !hasUpdate ? "outline" : "primary");
        installButton.HorizontalAlignment = HorizontalAlignment.Stretch;
        installButton.HorizontalContentAlignment = HorizontalAlignment.Center;
        installButton.IsEnabled = !isInstalling && (!isInstalled || hasUpdate);
        content.Children.Add(installButton);
        content.Children.Add(new ProgressBar { IsIndeterminate = true, IsVisible = isInstalling });

        Border card = ViewsHelper.CreateCard(new Control[] { content }, isMobile ? double.NaN : 300);
        card.Margin = new Thickness(isMobile ? 0 : 6);
        card.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand);
        card.Tapped += (_, args) =>
        {
            Button? tappedButton = (args.Source as Visual)?.FindAncestorOfType<Button>(true);
            if (tappedButton is null && !WasJustScrolled())
                Nav.NavigateTo(new ModView(Nav, mod));
        };
        return card;
    }

    private static Control CreateCardHeader(Image previewImage, TextBlock name, Control authorRow)
    {
        return new StackPanel { Spacing = 6, Children = { previewImage, name, authorRow } };
    }

    private static Control CreateMobileCardHeader(Image previewImage, TextBlock name, Control authorRow)
    {
        name.TextTrimming = TextTrimming.CharacterEllipsis;

        StackPanel text = new()
        {
            Spacing = 6,
            Margin = new Thickness(12, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Children = { name, authorRow },
        };

        Grid header = new() { ColumnDefinitions = new ColumnDefinitions("Auto, *") };
        Grid.SetColumn(previewImage, 0);
        Grid.SetColumn(text, 1);
        header.Children.Add(previewImage);
        header.Children.Add(text);
        return header;
    }

    private Task InstallModAsync(Mod mod)
    {
        return InstallTracker.RunAsync(mod.Id, async () =>
        {
            try
            {
                _resultsLabel.Text = Localization.Get("mods.installing", mod.Name);
                byte[] bytes = await BackendApi.DownloadModAsync(App.Backend, mod.Id);
                ModInstallResult result = await ModInstaller.InstallAsync(Settings.ExecutablePath, mod.Id, bytes);
                await LoadPageAsync();

                if (result.Missing.Count > 0)
                    _resultsLabel.Text = Localization.Get("mods.dependenciesMissing", mod.Name, string.Join(", ", result.Missing));
                else if (result.Installed.Count > 1)
                    _resultsLabel.Text = Localization.Get("mods.installedWithDependencies", mod.Name, result.Installed.Count - 1);
            }
            catch (Exception exception)
            {
                _resultsLabel.Text = Localization.Get("mods.installFailed", mod.Name, exception.Message);
            }
        });
    }
}
