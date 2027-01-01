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
using PolyModLauncher.Game;
using PolyModLauncher.Installation;
using PolyModLauncher.Mods;
using PolyModLauncher.Net;
using PolyModLauncher.Platforms;
using PolyModLauncher.UI;
using PolyModLauncher.Views.Components;

namespace PolyModLauncher.Views;

public sealed class ModView : ViewBase
{
    private const int PreviewSize = 800;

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
        _page.Margin = UiElements.PageMargin;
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
        _gameVersion = await GameVersion.ReadAsync();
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
            List<InstalledMod> installed = await InstalledMods.ReadAsync(Settings.ExecutablePath);
            InstalledMod? match = installed.FirstOrDefault(installedMod =>
                installedMod.Id.Equals(_mod.Id, StringComparison.OrdinalIgnoreCase));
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
        _page.Children.Add(BuildSection(MaterialIconKind.CommentTextOutline, Localization.Get("mods.reviews"), ModReviews.Create(_mod)));
        ShowInstallState();
    }

    private void ShowInstallState()
    {
        _installArea.Children.Clear();
        _installArea.Children.Add(InstallButton.Create(
            _mod, _gameVersion, _isInstalled, _installedVersion, version => _ = InstallAsync(version)));
        _installArea.Children.Add(new ProgressBar { IsIndeterminate = true, IsVisible = InstallTracker.IsRunning(_mod.Id) });

        if (_installMessage is not null)
            _installArea.Children.Add(UiElements.CreateMutedText(_installMessage));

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
        Button button = UiElements.CreateButton("", Nav.GoBack);
        button.Content = UiElements.CreateIconText(MaterialIconKind.ArrowLeft, Localization.Get("mods.back"), AppTheme.BaseContentBrush);
        return button;
    }

    private Control BuildHeader()
    {
        Image picture = new() { Stretch = Stretch.UniformToFill, Height = Platform.Current.IsMobile ? 200 : 230 };
        RemoteImages.Show(picture, _mod.PreviewUrl, PreviewSize);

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
                UiElements.CreateIconText(MaterialIconKind.AccountGroup, authors, AppTheme.MutedBrush),
                BuildTags(),
                DetachFromParent(_installArea),
            },
        };

        Control? links = BuildLinks();
        if (links is not null)
            information.Children.Add(links);

        if (Platform.Current.IsMobile)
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
            badges.Children.Add(CreateBadge(MaterialIconKind.FileOutline, FileSize.Format(latest.FileSize.Value)));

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
            Child = UiElements.CreateIconText(icon, text, AppTheme.BaseContentBrush),
        };
    }

    private WrapPanel BuildTags()
    {
        WrapPanel tags = new();
        foreach (ModTag tag in _mod.Tags)
        {
            Border label = UiElements.CreateTag(tag.Name, tag.Color);
            label.Margin = new Thickness(0, 0, 6, 6);
            tags.Children.Add(label);
        }

        return tags;
    }

    private StackPanel? BuildLinks()
    {
        StackPanel links = new() { Orientation = Orientation.Horizontal, Spacing = 8 };

        if (!string.IsNullOrWhiteSpace(_mod.SourceCodeUrl))
            links.Children.Add(UiElements.CreateButton(
                Localization.Get("settings.source"), () => WebLinks.Open(_mod.SourceCodeUrl)));

        if (!string.IsNullOrWhiteSpace(_mod.DiscordLink))
            links.Children.Add(UiElements.CreateButton(
                Localization.Get("settings.discord"), () => WebLinks.Open(_mod.DiscordLink)));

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
            title.Children.Add(UiElements.CreateLabel(Localization.Get("mods.latest"), AppTheme.SuccessBrush));
        if (_isInstalled && InstallButton.IsSameVersion(_installedVersion, version))
            title.Children.Add(UiElements.CreateLabel(Localization.Get("mods.installedLabel"), AppTheme.PrimaryBrush));

        StackPanel summary = new()
        {
            Spacing = 4,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { title, UiElements.CreateMutedText(DescribeRelease(version)) },
        };
        if (!isCompatible)
            summary.Children.Add(new TextBlock
            {
                Text = Localization.Get("mods.needsGameVersion", ModReleaseDetails.DescribeGameRange(version)),
                Foreground = AppTheme.WarningBrush,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
            });

        Button install = BuildReleaseInstallButton(version, isCompatible);
        Control arrow = UiElements.CreateIcon(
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
            content.Children.Add(UiElements.CreateMutedText(_installMessage));
        if (isOpen)
            content.Children.Add(ModReleaseDetails.Create(version, modId => _ = OpenModAsync(modId)));

        return new Border { Classes = { "card" }, Padding = new Thickness(16, 12), Child = content };
    }

    private Button BuildReleaseInstallButton(ModFileVersion version, bool isCompatible)
    {
        bool isThisInstalled = _isInstalled && InstallButton.IsSameVersion(_installedVersion, version);

        Button button = UiElements.CreateButton(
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
            details.Add(FileSize.Format(version.FileSize.Value));

        return string.Join(" · ", details);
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
            Columns = Platform.Current.IsMobile ? 2 : 4,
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
            Children = { UiElements.CreateIcon(icon, 16, iconBrush), UiElements.CreateMutedText(label) },
        };

        Border card = UiElements.CreateCard(
            heading,
            new TextBlock { Text = value, FontSize = 17, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap });
        card.Margin = new Thickness(5);
        return card;
    }

    private static StackPanel BuildSection(MaterialIconKind icon, string title, Control content)
    {
        return new StackPanel { Spacing = 14, Children = { UiElements.CreateHeading(icon, title, 20), DetachFromParent(content) } };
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
