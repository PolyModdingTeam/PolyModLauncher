using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Material.Icons;
using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Views;

public sealed class ModView : ViewBase
{
    private const int PreviewSize = 800;
    private const int AvatarSize = 80;

    private readonly StackPanel _page = new() { Spacing = 28 };
    private readonly StackPanel _installArea = new() { Spacing = 8 };
    private readonly StackPanel _releases = new() { Spacing = 10 };
    private readonly HashSet<string> _openVersions = new();

    private Mod _mod;
    private string? _gameVersion;
    private bool _isInstalled;
    private string? _installedVersion;
    private string? _installMessage;
    private string? _requestedVersion;

    public ModView(Navigator navigator, Mod mod) : base(navigator)
    {
        _mod = mod;
    }

    public override Control Build()
    {
        _page.MaxWidth = 1000;
        _page.Margin = ViewsHelper.PageMargin;
        ShowMod();

        return new ScrollViewer
        {
            Content = _page,
            HorizontalContentAlignment = HorizontalAlignment.Center,
        };
    }

    public override void OnShown()
    {
        InstallTracker.Changed += ShowInstallState;
        _ = LoadAsync();
    }

    public override void OnHidden()
    {
        InstallTracker.Changed -= ShowInstallState;
    }

    private async Task LoadAsync()
    {
        _gameVersion = await ModCompatibility.ReadGameVersionAsync();
        await ReadInstalledStateAsync();
        OpenFirstVersion();
        ShowInstallState();

        try
        {
            _mod = await BackendApi.GetModAsync(App.Backend, _mod.Id) ?? _mod;
            OpenFirstVersion();
            ShowMod();
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[ModView] Couldn't load the details of '{_mod.Id}': {exception.Message}");
        }
    }

    private async Task ReadInstalledStateAsync()
    {
        try
        {
            List<InstalledArchive> installed = await InstalledMods.ReadAsync(Settings.ExecutablePath);
            InstalledArchive? match = installed.FirstOrDefault(archive =>
                archive.Id.Equals(_mod.Id, StringComparison.OrdinalIgnoreCase));
            _installedVersion = match?.Version;
            _isInstalled = match is not null;
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[ModView] Couldn't read installed mods: {exception.Message}");
        }
    }

    private void OpenFirstVersion()
    {
        ModFileVersion? version = ModCompatibility.FindBestVersion(_mod, _gameVersion) ?? _mod.LatestVerifiedVersion;
        if (version is not null && _openVersions.Count == 0)
            _openVersions.Add(version.Version);
    }

    private void ShowMod()
    {
        _page.Children.Clear();
        _page.Children.Add(BuildBackButton());
        _page.Children.Add(BuildHeader());
        _page.Children.Add(BuildSection(MaterialIconKind.History, Localization.Get("mods.releases"), _releases));
        _page.Children.Add(BuildDetailCards());
        _page.Children.Add(BuildSection(MaterialIconKind.CommentTextOutline, Localization.Get("mods.reviews"), BuildReviews()));
        ShowInstallState();
    }

    private void ShowInstallState()
    {
        _installArea.Children.Clear();
        _installArea.Children.Add(InstallButton.Create(
            _mod, _gameVersion, _isInstalled, _installedVersion, version => _ = InstallAsync(version)));
        _installArea.Children.Add(new ProgressBar { IsIndeterminate = true, IsVisible = InstallTracker.IsRunning(_mod.Id) });

        if (_installMessage is not null)
            _installArea.Children.Add(CreateMutedText(_installMessage));

        _releases.Children.Clear();
        foreach (ModFileVersion version in _mod.Versions.Where(version => version.IsVerified))
            _releases.Children.Add(BuildRelease(version));
    }

    private Task InstallAsync(ModFileVersion version)
    {
        return InstallTracker.RunAsync(_mod.Id, async () =>
        {
            _installMessage = null;
            _requestedVersion = version.Version;

            try
            {
                ModInstallResult result = await ModInstaller.DownloadAndInstallAsync(
                    Settings.ExecutablePath, _mod.Id, version.Version);
                _installMessage = ModInstaller.DescribeDependencies(_mod.Name, result);
                await ReadInstalledStateAsync();
            }
            catch (Exception exception)
            {
                _installMessage = Localization.Get("mods.installFailed", _mod.Name, exception.Message);
            }
        });
    }

    private Button BuildBackButton()
    {
        Button button = ViewsHelper.CreateButton("", Nav.GoBack);
        button.Content = CreateIconText(MaterialIconKind.ArrowLeft, Localization.Get("mods.back"), AppTheme.BaseContentBrush);
        return button;
    }

    private Control BuildHeader()
    {
        Image picture = new() { Stretch = Stretch.UniformToFill, Height = Platforms.Current.IsMobile ? 200 : 230 };
        ViewsHelper.FetchImage(picture, _mod.PreviewUrl, PreviewSize);

        Border preview = new()
        {
            CornerRadius = new CornerRadius(14),
            ClipToBounds = true,
            Background = AppTheme.Base200Brush,
            VerticalAlignment = VerticalAlignment.Top,
            Child = picture,
        };

        string authors = _mod.Authors.Count > 0
            ? string.Join(", ", _mod.Authors.Select(author => author.Name))
            : _mod.OwnerId ?? Localization.Get("mods.communityOwner");

        StackPanel information = new()
        {
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = _mod.Name, FontSize = 28, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap },
                BuildBadges(),
                MarkdownText.Create(string.IsNullOrWhiteSpace(_mod.Description)
                    ? Localization.Get("mods.noDescription")
                    : _mod.Description),
                CreateIconText(MaterialIconKind.AccountGroup, authors, AppTheme.MutedBrush),
                BuildTags(),
                DetachFromParent(_installArea),
            },
        };

        Control? links = BuildLinks();
        if (links is not null)
            information.Children.Add(links);

        if (Platforms.Current.IsMobile)
            return new StackPanel { Spacing = 16, Children = { preview, information } };

        Grid header = new() { ColumnDefinitions = new ColumnDefinitions("2*, 28, 3*") };
        Grid.SetColumn(information, 2);
        header.Children.Add(preview);
        header.Children.Add(information);
        return header;
    }

    private WrapPanel BuildBadges()
    {
        WrapPanel badges = new();
        ModFileVersion? latest = _mod.LatestVerifiedVersion;

        if (latest is not null)
            badges.Children.Add(CreateBadge(MaterialIconKind.CubeOutline, latest.Version));

        badges.Children.Add(CreateBadge(MaterialIconKind.Download, Localization.Get("mods.downloads", _mod.DownloadsCount)));

        if (latest?.FileSize is not null)
            badges.Children.Add(CreateBadge(MaterialIconKind.FileOutline, ViewsHelper.FormatFileSize(latest.FileSize.Value)));

        return badges;
    }

    private static Border CreateBadge(MaterialIconKind icon, string text)
    {
        return new Border
        {
            BorderBrush = AppTheme.BorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(20),
            Padding = new Thickness(10, 4),
            Margin = new Thickness(0, 0, 8, 6),
            Child = CreateIconText(icon, text, AppTheme.BaseContentBrush),
        };
    }

    private WrapPanel BuildTags()
    {
        WrapPanel tags = new();
        foreach (ModTag tag in _mod.Tags)
        {
            Border label = ViewsHelper.CreateTag(tag.Name, tag.Color);
            label.Margin = new Thickness(0, 0, 6, 6);
            tags.Children.Add(label);
        }

        return tags;
    }

    private StackPanel? BuildLinks()
    {
        StackPanel links = new() { Orientation = Orientation.Horizontal, Spacing = 8 };

        if (!string.IsNullOrWhiteSpace(_mod.SourceCodeUrl))
            links.Children.Add(ViewsHelper.CreateButton(
                Localization.Get("settings.source"), () => ViewsHelper.OpenUrl(_mod.SourceCodeUrl)));

        if (!string.IsNullOrWhiteSpace(_mod.DiscordLink))
            links.Children.Add(ViewsHelper.CreateButton(
                Localization.Get("settings.discord"), () => ViewsHelper.OpenUrl(_mod.DiscordLink)));

        return links.Children.Count == 0 ? null : links;
    }

    private Border BuildRelease(ModFileVersion version)
    {
        bool isOpen = _openVersions.Contains(version.Version);
        bool isCompatible = ModCompatibility.IsCompatible(version, _gameVersion);

        WrapPanel title = new()
        {
            Children =
            {
                new TextBlock
                {
                    Text = Localization.Get("mods.version", version.Version),
                    FontWeight = FontWeight.SemiBold,
                    Margin = new Thickness(0, 0, 8, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                },
            },
        };
        if (version == _mod.LatestVerifiedVersion)
            title.Children.Add(CreateLabel(Localization.Get("mods.latest"), AppTheme.SuccessBrush));
        if (_isInstalled && InstallButton.IsSameVersion(_installedVersion, version))
            title.Children.Add(CreateLabel(Localization.Get("mods.installedLabel"), AppTheme.PrimaryBrush));

        StackPanel summary = new()
        {
            Spacing = 4,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { title, CreateMutedText(DescribeRelease(version)) },
        };
        if (!isCompatible)
            summary.Children.Add(new TextBlock
            {
                Text = Localization.Get("mods.needsGameVersion", DescribeGameRange(version)),
                Foreground = AppTheme.WarningBrush,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
            });

        Button install = BuildReleaseInstallButton(version, isCompatible);
        Control arrow = ViewsHelper.CreateIcon(
            isOpen ? MaterialIconKind.ChevronUp : MaterialIconKind.ChevronDown, 22, AppTheme.MutedBrush);

        Grid header = new()
        {
            ColumnDefinitions = new ColumnDefinitions("*, 12, Auto, 12, Auto"),
            Background = Brushes.Transparent,
            Cursor = new Cursor(StandardCursorType.Hand),
        };
        Grid.SetColumn(install, 2);
        Grid.SetColumn(arrow, 4);
        header.Children.Add(summary);
        header.Children.Add(install);
        header.Children.Add(arrow);
        header.Tapped += (_, args) =>
        {
            Button? tappedButton = (args.Source as Visual)?.FindAncestorOfType<Button>(true);
            if (tappedButton is null && !TouchScrolling.LastPressStoppedGlide)
                ToggleRelease(version);
        };

        StackPanel content = new() { Spacing = 14, Children = { header } };
        if (_installMessage is not null && _requestedVersion == version.Version)
            content.Children.Add(CreateMutedText(_installMessage));
        if (isOpen)
            content.Children.Add(BuildReleaseDetails(version));

        return new Border { Classes = { "card" }, Padding = new Thickness(16, 12), Child = content };
    }

    private Button BuildReleaseInstallButton(ModFileVersion version, bool isCompatible)
    {
        bool isThisInstalled = _isInstalled && InstallButton.IsSameVersion(_installedVersion, version);

        Button button = ViewsHelper.CreateButton(
            Localization.Get(isCompatible || isThisInstalled ? "mods.install" : "mods.installAnyway"),
            () => _ = InstallAsync(version));
        button.VerticalAlignment = VerticalAlignment.Center;
        button.IsVisible = !isThisInstalled;
        button.IsEnabled = !InstallTracker.IsRunning(_mod.Id);
        return button;
    }

    private void ToggleRelease(ModFileVersion version)
    {
        if (!_openVersions.Remove(version.Version))
            _openVersions.Add(version.Version);

        ShowInstallState();
    }

    private static string DescribeRelease(ModFileVersion version)
    {
        List<string> details = new();

        if (version.CreatedAt.HasValue)
            details.Add(FormatDate(version.CreatedAt));
        if (version.FileSize.HasValue)
            details.Add(ViewsHelper.FormatFileSize(version.FileSize.Value));

        return string.Join(" · ", details);
    }

    private static string DescribeGameRange(ModFileVersion version)
    {
        ModDependency? game = version.Dependencies.FirstOrDefault(dependency => dependency.Id == ModCompatibility.GameId);
        return game is null ? "" : DescribeRange(game);
    }

    private static string DescribeRange(ModDependency dependency)
    {
        if (dependency.Min is not null && dependency.Max is not null)
            return dependency.Min == dependency.Max ? dependency.Min : $"{dependency.Min} - {dependency.Max}";
        if (dependency.Min is not null)
            return Localization.Get("mods.versionOrLater", dependency.Min);
        if (dependency.Max is not null)
            return Localization.Get("mods.versionOrEarlier", dependency.Max);

        return Localization.Get("mods.anyVersion");
    }

    private StackPanel BuildReleaseDetails(ModFileVersion version)
    {
        StackPanel details = new() { Spacing = 10 };
        details.Children.Add(new Border { Height = 1, Background = AppTheme.BorderBrush });

        if (!string.IsNullOrWhiteSpace(version.Changelog))
        {
            details.Children.Add(CreateHeading(MaterialIconKind.FormatListBulleted, Localization.Get("mods.changelog"), 15));
            details.Children.Add(MarkdownText.Create(version.Changelog));
        }

        if (version.Dependencies.Count > 0)
        {
            details.Children.Add(CreateHeading(MaterialIconKind.CubeUnfolded, Localization.Get("mods.dependencies"), 15));
            foreach (ModDependency dependency in version.Dependencies)
                details.Children.Add(BuildDependency(dependency));
        }

        if (details.Children.Count == 1)
            details.Children.Add(CreateMutedText(Localization.Get("mods.noReleaseDetails")));

        return details;
    }

    private Border BuildDependency(ModDependency dependency)
    {
        bool isGame = dependency.Id == ModCompatibility.GameId;
        bool canOpen = dependency.Preview is not null;

        Control icon = ViewsHelper.CreateIcon(
            isGame ? MaterialIconKind.GamepadVariant : MaterialIconKind.Puzzle, 24, AppTheme.PrimaryBrush);
        if (dependency.Preview?.PreviewUrl is not null)
            icon = CreatePicture(dependency.Preview.PreviewUrl, 8);

        StackPanel text = new()
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new TextBlock
                {
                    Text = isGame ? "Polytopia" : dependency.Preview?.Name ?? dependency.Id,
                    FontWeight = FontWeight.SemiBold,
                    TextWrapping = TextWrapping.Wrap,
                },
                CreateMutedText(DescribeRange(dependency)),
            },
        };

        Border label = CreateLabel(
            Localization.Get(dependency.Required ? "mods.required" : "mods.optional"),
            dependency.Required ? AppTheme.PrimaryBrush : AppTheme.MutedBrush);

        Grid content = new() { ColumnDefinitions = new ColumnDefinitions("32, 12, *, 12, Auto") };
        Grid.SetColumn(text, 2);
        Grid.SetColumn(label, 4);
        content.Children.Add(icon);
        content.Children.Add(text);
        content.Children.Add(label);

        Border card = new() { Classes = { "row" }, Padding = new Thickness(12, 8), Child = content };
        if (canOpen)
        {
            card.Cursor = new Cursor(StandardCursorType.Hand);
            card.Tapped += (_, _) =>
            {
                if (!TouchScrolling.LastPressStoppedGlide)
                    _ = OpenModAsync(dependency.Id);
            };
        }

        return card;
    }

    private async Task OpenModAsync(string modId)
    {
        try
        {
            Mod? mod = await BackendApi.GetModAsync(App.Backend, modId);
            if (mod is not null && Nav.Current == this)
                Nav.NavigateTo(new ModView(Nav, mod));
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[ModView] Couldn't open '{modId}': {exception.Message}");
        }
    }

    private UniformGrid BuildDetailCards()
    {
        string rating = _mod.Reviews.Count > 0
            ? $"{_mod.AverageRating.ToString(CultureInfo.CurrentCulture)} / 5"
            : Localization.Get("mods.noRatings");

        return new UniformGrid
        {
            Columns = Platforms.Current.IsMobile ? 2 : 4,
            Margin = new Thickness(-5, 0),
            Children =
            {
                CreateDetailCard(MaterialIconKind.Star, AppTheme.WarningBrush, Localization.Get("mods.ratingLabel"), rating),
                CreateDetailCard(MaterialIconKind.Calendar, AppTheme.PrimaryBrush, Localization.Get("mods.releaseDate"), FormatDate(_mod.CreatedAt)),
                CreateDetailCard(MaterialIconKind.ClockOutline, AppTheme.AccentBrush, Localization.Get("mods.updatedLabel"), FormatDate(_mod.UpdatedAt)),
                CreateDetailCard(MaterialIconKind.Account, AppTheme.SuccessBrush, Localization.Get("mods.owner"), _mod.OwnerId ?? "-"),
            },
        };
    }

    private static Border CreateDetailCard(MaterialIconKind icon, IBrush iconBrush, string label, string value)
    {
        StackPanel heading = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            Children = { ViewsHelper.CreateIcon(icon, 16, iconBrush), CreateMutedText(label) },
        };

        Border card = ViewsHelper.CreateCard(
            heading,
            new TextBlock { Text = value, FontSize = 17, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap });
        card.Margin = new Thickness(5);
        return card;
    }

    private StackPanel BuildReviews()
    {
        StackPanel reviews = new() { Spacing = 10 };

        if (_mod.Reviews.Count == 0)
            reviews.Children.Add(CreateMutedText(Localization.Get("mods.noReviews")));

        foreach (ModReview review in _mod.Reviews)
            reviews.Children.Add(BuildReview(review));

        return reviews;
    }

    private static Border BuildReview(ModReview review)
    {
        TextBlock name = new()
        {
            Text = review.UserId,
            FontWeight = FontWeight.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
        };

        StackPanel stars = new() { Orientation = Orientation.Horizontal };
        for (int star = 1; star <= 5; star++)
            stars.Children.Add(ViewsHelper.CreateIcon(
                star <= review.Rating ? MaterialIconKind.Star : MaterialIconKind.StarOutline, 16, AppTheme.WarningBrush));

        Control avatar = review.UserIcon is null
            ? ViewsHelper.CreateIcon(MaterialIconKind.AccountCircle, 32, AppTheme.MutedBrush)
            : CreatePicture(review.UserIcon, 16);

        Grid header = new() { ColumnDefinitions = new ColumnDefinitions("Auto, 10, *, 10, Auto") };
        Grid.SetColumn(name, 2);
        Grid.SetColumn(stars, 4);
        header.Children.Add(avatar);
        header.Children.Add(name);
        header.Children.Add(stars);

        Border card = ViewsHelper.CreateCard(header);
        if (!string.IsNullOrWhiteSpace(review.Comment))
            ((StackPanel)card.Child!).Children.Add(MarkdownText.Create(review.Comment));

        return card;
    }

    private static StackPanel BuildSection(MaterialIconKind icon, string title, Control content)
    {
        return new StackPanel { Spacing = 14, Children = { CreateHeading(icon, title, 20), DetachFromParent(content) } };
    }

    private static StackPanel CreateHeading(MaterialIconKind icon, string text, double size)
    {
        return new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Children =
            {
                ViewsHelper.CreateIcon(icon, size + 2, AppTheme.PrimaryBrush),
                new TextBlock { Text = text, FontSize = size, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center },
            },
        };
    }

    private static DockPanel CreateIconText(MaterialIconKind icon, string text, IBrush brush)
    {
        Control glyph = ViewsHelper.CreateIcon(icon, 15, brush);
        glyph.Margin = new Thickness(0, 0, 6, 0);
        DockPanel.SetDock(glyph, Dock.Left);

        return new DockPanel
        {
            Children =
            {
                glyph,
                new TextBlock { Text = text, Foreground = brush, FontSize = 13, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center },
            },
        };
    }

    private static Border CreateLabel(string text, IBrush brush)
    {
        return new Border
        {
            BorderBrush = brush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(20),
            Padding = new Thickness(8, 1),
            Margin = new Thickness(0, 0, 6, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = text, FontSize = 11, Foreground = brush },
        };
    }

    private static Border CreatePicture(string url, double cornerRadius)
    {
        Image picture = new() { Stretch = Stretch.UniformToFill };
        ViewsHelper.FetchImage(picture, url, AvatarSize);

        return new Border
        {
            Width = 32,
            Height = 32,
            CornerRadius = new CornerRadius(cornerRadius),
            ClipToBounds = true,
            Child = picture,
        };
    }

    private static TextBlock CreateMutedText(string text)
    {
        return new TextBlock
        {
            Text = text,
            Foreground = AppTheme.MutedBrush,
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        };
    }

    private static Control DetachFromParent(Control control)
    {
        (control.Parent as Panel)?.Children.Remove(control);
        return control;
    }

    private static string FormatDate(DateTime? date)
    {
        return date?.ToString("d MMM yyyy", CultureInfo.CurrentCulture) ?? "-";
    }
}
