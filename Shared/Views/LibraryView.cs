using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Material.Icons;
using PolyModLauncher.Core;

namespace PolyModLauncher.Views;

public sealed class LibraryView : ViewBase
{
    private readonly StackPanel _loaderArea = new() { Spacing = 10 };
    private readonly StackPanel _modsArea = new() { Spacing = 10 };

    private readonly StackPanel _restartNotice = new() { Spacing = 10 };

    private List<InstalledArchive> _installed = new();
    private string? _pendingRemovalId;
    private string? _statusMessage;
    private bool _modsChanged;

    public LibraryView(Navigator navigator) : base(navigator)
    {
    }

    public override Control Build()
    {
        StackPanel header = new()
        {
            Spacing = 4,
            Children =
            {
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 10,
                    Children =
                    {
                        ViewsHelper.CreateIcon(MaterialIconKind.Archive, 28, AppTheme.PrimaryBrush),
                        new TextBlock { Text = Localization.Get("library"), Classes = { "page-title" } },
                    },
                },
                new TextBlock { Text = Localization.Get("library.subtitle"), Classes = { "page-subtitle" } },
            },
        };

        StackPanel modsHeader = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Margin = new Avalonia.Thickness(0, 14, 0, 0),
            Children =
            {
                ViewsHelper.CreateIcon(MaterialIconKind.PuzzleOutline, 22, AppTheme.PrimaryBrush),
                new TextBlock { Text = Localization.Get("library.installedMods"), FontSize = 20, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center },
            },
        };

        StackPanel page = new()
        {
            Spacing = 10,
            MaxWidth = 900,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Avalonia.Thickness(28, 32),
            Children = { header, _restartNotice, _loaderArea, modsHeader, _modsArea },
        };

        return new ScrollViewer
        {
            Content = page,
            HorizontalContentAlignment = HorizontalAlignment.Center,
        };
    }

    public override void OnShown()
    {
        ShowLoaderRow();
        _ = RefreshModsAsync();
    }

    private void ShowLoaderRow()
    {
        _loaderArea.Children.Clear();

        bool installed = Platforms.Current.IsInstalled(Settings.ExecutablePath);
        string status = installed
            ? Localization.Get("library.loaderInstalled", Settings.SelectedPolyModVersion ?? "")
            : Localization.Get("library.loaderNotInstalled");

        Image icon = new() { Width = 48, Height = 48, Source = Assets.LoadBitmap("logo_halfbg.png", 120) };
        RenderOptions.SetBitmapInterpolationMode(icon, BitmapInterpolationMode.HighQuality);

        StackPanel text = new()
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new TextBlock { Text = "PolyMod", FontWeight = FontWeight.Bold, FontSize = 16 },
                new TextBlock { Text = status, Foreground = AppTheme.MutedBrush, FontSize = 13 },
            },
        };

        StackPanel left = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 14,
            Children = { icon, text },
        };

        Button manage = new()
        {
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Children =
                {
                    ViewsHelper.CreateIcon(installed ? MaterialIconKind.Cog : MaterialIconKind.Download, 16, AppTheme.PrimaryContentBrush),
                    new TextBlock { Text = Localization.Get("library.manage"), VerticalAlignment = VerticalAlignment.Center, Foreground = AppTheme.PrimaryContentBrush },
                },
            },
            Classes = { "primary" },
            VerticalAlignment = VerticalAlignment.Center,
        };
        manage.Click += (_, _) => Nav.NavigateTo(new HomeView(Nav));

        Grid row = new() { ColumnDefinitions = new ColumnDefinitions("*, Auto") };
        Grid.SetColumn(left, 0);
        Grid.SetColumn(manage, 1);
        row.Children.Add(left);
        row.Children.Add(manage);

        Border card = ViewsHelper.CreateCard(new Control[] { row });
        card.Padding = new Avalonia.Thickness(20);
        _loaderArea.Children.Add(card);
    }

    private async Task RefreshModsAsync()
    {
        _modsArea.Children.Clear();
        _modsArea.Children.Add(new TextBlock { Text = Localization.Get("mods.loading"), Foreground = AppTheme.MutedBrush });

        List<InstalledArchive> installed;
        HashSet<string> disabled;
        try
        {
            installed = await InstalledMods.ReadAsync(Settings.ExecutablePath);
            disabled = await PolyModConfig.ReadDisabledModsAsync(Settings.ExecutablePath);
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[LibraryView] Couldn't read installed mods: {exception.Message}");
            installed = new List<InstalledArchive>();
            disabled = new HashSet<string>();
        }

        _installed = installed;
        RefreshRestartNotice();
        _modsArea.Children.Clear();

        if (_statusMessage is not null)
            _modsArea.Children.Add(BuildWarning(_statusMessage));

        if (installed.Count == 0)
        {
            _modsArea.Children.Add(BuildEmptyState());
            return;
        }

        _modsArea.Children.Add(new TextBlock
        {
            Text = Localization.Get("mods.globalChecksum", ModChecksum.Shorten(ModChecksum.ComputeGlobal(installed, disabled))),
            Foreground = AppTheme.MutedBrush,
            FontSize = 12,
        });

        foreach (InstalledArchive archive in installed)
            _modsArea.Children.Add(BuildModRow(archive, disabled.Contains(archive.Id)));
    }

    private void RefreshRestartNotice()
    {
        _restartNotice.Children.Clear();

        if (!_modsChanged || !GameProcess.IsRunning(Settings.ExecutablePath))
            return;

        _restartNotice.Children.Add(ViewsHelper.CreateBanner(
            MaterialIconKind.Restart,
            Localization.Get("mods.restartRequired"),
            Localization.Get("mods.restartGame"),
            () => _ = RestartGameAsync()));
    }

    private async Task RestartGameAsync()
    {
        GameProcess.Stop(Settings.ExecutablePath);
        _modsChanged = false;
        RefreshRestartNotice();

        if (!string.IsNullOrWhiteSpace(Settings.ExecutablePath))
            await LaunchGate.LaunchAsync(Settings.ExecutablePath);
    }

    private List<string> FindDependents(string modId)
    {
        return _installed
            .Where(archive => !archive.Id.Equals(modId, StringComparison.OrdinalIgnoreCase)
                && archive.Dependencies.Contains(modId, StringComparer.OrdinalIgnoreCase))
            .Select(archive => archive.Id)
            .ToList();
    }

    private Control BuildEmptyState()
    {
        Button browse = new()
        {
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Children =
                {
                    ViewsHelper.CreateIcon(MaterialIconKind.PuzzleOutline, 16, AppTheme.PrimaryContentBrush),
                    new TextBlock { Text = Localization.Get("library.browseCatalogue"), VerticalAlignment = VerticalAlignment.Center, Foreground = AppTheme.PrimaryContentBrush },
                },
            },
            Classes = { "primary" },
            HorizontalAlignment = HorizontalAlignment.Center,
            Padding = new Avalonia.Thickness(18, 12),
        };
        browse.Click += (_, _) => Nav.NavigateTo(new CatalogueView(Nav));

        return new StackPanel
        {
            Spacing = 16,
            Margin = new Avalonia.Thickness(0, 48, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            Children =
            {
                ViewsHelper.CreateIcon(MaterialIconKind.GhostOutline, 56, AppTheme.Base300Brush),
                new TextBlock
                {
                    Text = Localization.Get("mods.noInstalled"),
                    Foreground = AppTheme.MutedBrush,
                    FontSize = 15,
                    HorizontalAlignment = HorizontalAlignment.Center,
                },
                browse,
            },
        };
    }

    private Control BuildModRow(InstalledArchive archive, bool isDisabled)
    {
        StackPanel nameRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children =
            {
                new TextBlock
                {
                    Text = archive.Id,
                    FontWeight = FontWeight.SemiBold,
                    VerticalAlignment = VerticalAlignment.Center,
                },
            },
        };

        if (isDisabled)
        {
            Border disabledTag = ViewsHelper.CreateTag(Localization.Get("mods.disabledLabel"));
            disabledTag.VerticalAlignment = VerticalAlignment.Center;
            nameRow.Children.Add(disabledTag);
        }

        StackPanel text = new()
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                nameRow,
                new TextBlock
                {
                    Text = $"{archive.Version ?? ""}   {Localization.Get("mods.checksum", ModChecksum.Shorten(archive.Checksum))}",
                    Foreground = AppTheme.MutedBrush,
                    FontSize = 12,
                },
            },
        };

        StackPanel actions = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center,
        };

        if (isDisabled)
            text.Opacity = 0.6;

        Button toggle = new()
        {
            Content = Localization.Get(isDisabled ? "mods.enable" : "mods.disable"),
            Classes = { isDisabled ? "primary" : "outline" },
        };
        toggle.Click += async (_, _) =>
        {
            _statusMessage = null;
            try
            {
                await PolyModConfig.SetModDisabledAsync(Settings.ExecutablePath, archive.Id, !isDisabled);
                _modsChanged = true;
            }
            catch (Exception exception)
            {
                _statusMessage = Localization.Get("mods.disableFailed", exception.Message);
                Console.WriteLine($"[LibraryView] {_statusMessage}");
            }

            await RefreshModsAsync();
        };

        List<string> dependents = FindDependents(archive.Id);
        bool isConfirming = _pendingRemovalId == archive.Id;

        Button remove = new()
        {
            Content = Localization.Get(isConfirming ? "mods.removeAnyway" : "mods.remove"),
            Classes = { "danger" },
        };
        remove.Click += async (_, _) =>
        {
            if ((dependents.Count > 0 || archive.AddedByHand) && !isConfirming)
            {
                _pendingRemovalId = archive.Id;
                await RefreshModsAsync();
                return;
            }

            _pendingRemovalId = null;
            try
            {
                await InstalledMods.RemoveAsync(archive.ArchivePath);
                _modsChanged = true;
            }
            catch (Exception exception)
            {
                _statusMessage = Localization.Get("mods.removeFailed", exception.Message);
                Console.WriteLine($"[LibraryView] {_statusMessage}");
            }

            await RefreshModsAsync();
        };

        actions.Children.Add(toggle);

        if (isConfirming)
        {
            Button cancel = new()
            {
                Content = Localization.Get("mods.cancelRemove"),
                Classes = { "outline" },
            };
            cancel.Click += async (_, _) =>
            {
                _pendingRemovalId = null;
                await RefreshModsAsync();
            };
            actions.Children.Add(cancel);
        }

        actions.Children.Add(remove);

        Grid row = new() { ColumnDefinitions = new ColumnDefinitions("*, Auto") };
        Grid.SetColumn(text, 0);
        Grid.SetColumn(actions, 1);
        row.Children.Add(text);
        row.Children.Add(actions);

        StackPanel rowContent = new() { Spacing = 10, Children = { row } };

        if (archive.AddedByHand)
            rowContent.Children.Add(BuildWarning(Localization.Get(
                isConfirming ? "mods.handAddedDeleteWarning" : "mods.handAdded")));

        if (dependents.Count > 0)
            rowContent.Children.Add(BuildDependencyWarning(dependents, isConfirming));

        return new Border { Classes = { "row" }, Child = rowContent };
    }

    private static Control BuildDependencyWarning(List<string> dependents, bool isConfirming)
    {
        string names = string.Join(", ", dependents);

        return BuildWarning(Localization.Get(
            isConfirming ? "mods.dependencyBreakWarning" : "mods.requiredBy", names));
    }

    private static Control BuildWarning(string text)
    {
        return new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children =
            {
                ViewsHelper.CreateIcon(MaterialIconKind.AlertOutline, 15, AppTheme.WarningBrush),
                new TextBlock
                {
                    Text = text,
                    Foreground = AppTheme.WarningBrush,
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center,
                },
            },
        };
    }
}
