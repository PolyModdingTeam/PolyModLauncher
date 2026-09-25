using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Material.Icons;
using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Views;

public sealed class CatalogueView : ViewBase
{
    private const int PreviewSize = 600;

    private readonly TextBlock _resultsLabel = new() { Foreground = AppTheme.MutedBrush };
    private readonly WrapPanel _grid = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly TextBox _searchBox = new() { Watermark = Localization.Get("mods.searchPlaceholder"), Width = 320 };
    private readonly StackPanel _tagFilters = new() { Orientation = Orientation.Horizontal, Spacing = 8 };
    private readonly Button _previousPageButton = new();
    private readonly Button _nextPageButton = new();
    private readonly TextBlock _pageLabel = new() { Foreground = AppTheme.MutedBrush, VerticalAlignment = VerticalAlignment.Center };

    private CancellationTokenSource? _loadCancellation;
    private List<Mod> _currentPageMods = new();
    private string? _selectedTag;
    private SortMode _sortMode = SortMode.Trending;
    private int _page = 1;
    private readonly List<(SortMode Mode, ToggleButton Button)> _sortButtons = new();

    private enum SortMode { Trending, Downloads, Name, Date, Rating }

    public CatalogueView(Navigator navigator) : base(navigator) { }

    public override Control Build()
    {
        StackPanel page = new()
        {
            MaxWidth = 1180,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(28, 32),
            Spacing = 16,
        };

        page.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Children =
            {
                ViewsHelper.CreateIcon(MaterialIconKind.Puzzle, 26, AppTheme.PrimaryBrush),
                new TextBlock { Text = Localization.Get("mods.catalogue"), FontSize = 22, FontWeight = FontWeight.Bold },
            },
        });
        page.Children.Add(new TextBlock { Text = Localization.Get("mods.catalogueSubtitle"), Foreground = AppTheme.MutedBrush });

        page.Children.Add(BuildSearchRow());
        page.Children.Add(BuildFilterRow());
        page.Children.Add(_resultsLabel);
        page.Children.Add(_grid);
        page.Children.Add(BuildPaginationRow());

        return new ScrollViewer { Content = page };
    }

    public override void OnShown()
    {
        _ = LoadPageAsync();
    }

    public override void OnHidden()
    {
        _loadCancellation?.Cancel();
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
            ToggleButton button = new() { Content = ViewsHelper.CreateIcon(icon, 16, AppTheme.MutedBrush), Classes = { "icon-chip" }, IsChecked = _sortMode == mode };
            button.Click += (_, _) => SetSort(mode);
            _sortButtons.Add((mode, button));
            return button;
        }

        ToggleButton MakeSortText(SortMode mode, string text)
        {
            ToggleButton button = new() { Content = text, Classes = { "chip" }, IsChecked = _sortMode == mode };
            button.Click += (_, _) => SetSort(mode);
            _sortButtons.Add((mode, button));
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
        return row;
    }

    private void RebuildTagFilters()
    {
        _tagFilters.Children.Clear();

        ToggleButton allChip = new() { Content = Localization.Get("mods.filterAll"), Classes = { "chip" }, IsChecked = _selectedTag is null };
        allChip.Click += (_, _) => SetTagFilter(null);
        _tagFilters.Children.Add(allChip);

        foreach (string tag in _currentPageMods.SelectMany(mod => mod.Tags.Select(t => t.Name)).Distinct(StringComparer.OrdinalIgnoreCase))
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
        foreach ((SortMode buttonMode, ToggleButton button) in _sortButtons)
            button.IsChecked = buttonMode == mode;
        _page = 1;
        _ = LoadPageAsync();
    }

    private void SetTagFilter(string? tag)
    {
        _selectedTag = tag;
        RebuildTagFilters();
        RenderGrid();
    }

    private async Task SearchAsync()
    {
        _page = 1;
        await LoadPageAsync();
    }

    private void ChangePage(int offset)
    {
        _page = Math.Max(1, _page + offset);
        _ = LoadPageAsync();
    }

    private async Task LoadPageAsync()
    {
        _loadCancellation?.Cancel();
        _loadCancellation = new CancellationTokenSource();
        CancellationToken cancellationToken = _loadCancellation.Token;

        _resultsLabel.Text = Localization.Get("mods.loading");
        try
        {
            ModsReponse? catalogue = await BackendApi.GetModsAsync(App.Backend, _searchBox.Text?.Trim(), _page, cancellationToken);
            if (cancellationToken.IsCancellationRequested) return;

            _currentPageMods = ApplySort(catalogue?.Mods ?? new List<Mod>());
            RebuildTagFilters();
            RenderGrid();

            int total = catalogue?.Total ?? 0;
            _resultsLabel.Text = total == 0 ? Localization.Get("mods.noBrowseResults") : Localization.Get("mods.count", total);

            int pageSize = Math.Max(1, catalogue?.PageSize ?? 1);
            int totalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize);
            _pageLabel.Text = totalPages == 0 ? Localization.Get("mods.pageEmpty") : Localization.Get("mods.page", _page, totalPages);
            _previousPageButton.IsEnabled = _page > 1;
            _nextPageButton.IsEnabled = totalPages > 0 && _page < totalPages;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            _resultsLabel.Text = Localization.Get("mods.catalogueFailed");
            Console.WriteLine($"[CatalogueView] {exception.Message}");
        }
    }

    private List<Mod> ApplySort(List<Mod> mods)
    {
        return _sortMode switch
        {
            SortMode.Downloads => mods.OrderByDescending(m => m.DownloadsCount).ToList(),
            SortMode.Name => mods.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList(),
            // Date and Rating aren't in the current API response — fall back to server order until it is.
            _ => mods,
        };
    }

    private void RenderGrid()
    {
        _grid.Children.Clear();
        IEnumerable<Mod> filtered = _selectedTag is null
            ? _currentPageMods
            : _currentPageMods.Where(mod => mod.Tags.Any(tag => string.Equals(tag.Name, _selectedTag, StringComparison.OrdinalIgnoreCase)));

        foreach (Mod mod in filtered)
            _grid.Children.Add(CreateModCard(mod));
    }

    private Border CreateModCard(Mod mod)
    {
        Image previewImage = new() { Height = 160, Width = 280, HorizontalAlignment = HorizontalAlignment.Stretch, Stretch = Stretch.UniformToFill };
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
                    Children = { ViewsHelper.CreateIcon(MaterialIconKind.AccountCircleOutline, 14, AppTheme.MutedBrush), new TextBlock { Text = Localization.Get("mods.communityOwner"), Foreground = AppTheme.MutedBrush, FontSize = 12 } },
                },
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 4,
                    Children = { ViewsHelper.CreateIcon(MaterialIconKind.Download, 14, AppTheme.MutedBrush), new TextBlock { Text = mod.DownloadsCount.ToString(), Foreground = AppTheme.MutedBrush, FontSize = 12 } },
                },
            },
        };

        StackPanel content = new()
        {
            Spacing = 6,
            Children =
            {
                previewImage,
                new TextBlock { Text = mod.Name, FontWeight = FontWeight.SemiBold, FontSize = 16 },
                authorRow,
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

        Button installButton = ViewsHelper.CreateButton(Localization.Get("mods.install"), () => _ = InstallModAsync(mod), "primary");
        installButton.HorizontalAlignment = HorizontalAlignment.Stretch;
        installButton.HorizontalContentAlignment = HorizontalAlignment.Center;
        content.Children.Add(installButton);

        Border card = ViewsHelper.CreateCard(new Control[] { content }, 300);
        card.Margin = new Thickness(6);
        card.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand);
        card.PointerPressed += (_, args) =>
        {
            if (args.Source is not Button)
                Nav.NavigateTo(new ModView(Nav, mod));
        };
        return card;
    }

    private async Task InstallModAsync(Mod mod)
    {
        try
        {
            _resultsLabel.Text = Localization.Get("mods.installing", mod.Name);
            byte[] bytes = await BackendApi.DownloadModAsync(App.Backend, mod.Id);
            await InstalledMods.InstallAsync(Settings.ExecutablePath, mod.Id, bytes);
            await LoadPageAsync();
        }
        catch (Exception exception)
        {
            _resultsLabel.Text = Localization.Get("mods.installFailed", mod.Name, exception.Message);
        }
    }
}