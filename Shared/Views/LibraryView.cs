using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Material.Icons;
using Material.Icons.Avalonia;
using PolyModLauncher.Core;
using PolyModLauncher.Game;
using PolyModLauncher.Mods;
using PolyModLauncher.Platforms;
using PolyModLauncher.PolyMod;
using PolyModLauncher.UI;

namespace PolyModLauncher.Views;

public sealed class LibraryView : ViewBase
{
    private readonly StackPanel _loaderArea = new() { Spacing = 10 };
    private readonly StackPanel _modsArea = new() { Spacing = 10 };

    private readonly StackPanel _restartNotice = new() { Spacing = 10 };

    private List<InstalledMod> _installed = new();
    private string? _pendingRemovalPath;
    private string? _statusMessage;
    private string? _addedMessage;
    private bool _modsChanged;
    private int _refreshCount;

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
                        UiElements.CreateIcon(MaterialIconKind.Archive, 28, AppTheme.PrimaryBrush),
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
                UiElements.CreateIcon(MaterialIconKind.PuzzleOutline, 22, AppTheme.PrimaryBrush),
                new TextBlock { Text = Localization.Get("library.installedMods"), FontSize = 20, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center },
            },
        };

        StackPanel page = new()
        {
            Spacing = 10,
            MaxWidth = 900,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = UiElements.PageMargin,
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
        _ = ShowModsAsync();
    }

    private async Task ShowModsAsync()
    {
        await RefreshModsAsync();

        while (OpenedModFiles.TakeNext() is byte[] archiveBytes)
        {
            await AddOpenedModAsync(archiveBytes);
            await RefreshModsAsync();
        }
    }

    private async Task AddOpenedModAsync(byte[] archiveBytes)
    {
        string? modId = ModManifest.ReadId(archiveBytes);
        if (string.IsNullOrWhiteSpace(modId))
        {
            _statusMessage = Localization.Get("library.notAMod");
            return;
        }

        try
        {
            Settings.ExecutablePath ??= await Task.Run(() => Platform.Current.FindGame());
            ModInstallResult result = await ModInstaller.InstallAsync(Settings.ExecutablePath, modId, archiveBytes);

            _modsChanged = true;
            _statusMessage = null;
            _addedMessage = ModInstaller.DescribeDependencies(modId, result) ?? Localization.Get("library.modAdded", modId);
        }
        catch (Exception exception)
        {
            _statusMessage = Localization.Get("mods.installFailed", modId, exception.Message);
            Console.WriteLine($"[LibraryView] {_statusMessage}");
        }
    }

    private void ShowLoaderRow()
    {
        _loaderArea.Children.Clear();

        bool installed = Platform.Current.IsPolyModInstalled(Settings.ExecutablePath);
        string status = installed
            ? Localization.Get("library.loaderInstalled", Settings.SelectedPolyModVersion ?? "")
            : Localization.Get("library.loaderNotInstalled");

        Image icon = new() { Width = 48, Height = 48 };
        AssetImages.Show(icon, "logo_halfbg.png", 120);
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
                    UiElements.CreateIcon(installed ? MaterialIconKind.Cog : MaterialIconKind.Download, 16, AppTheme.PrimaryContentBrush),
                    new TextBlock { Text = Localization.Get("library.manage"), VerticalAlignment = VerticalAlignment.Center, Foreground = AppTheme.PrimaryContentBrush },
                },
            },
            Classes = { "primary" },
            VerticalAlignment = VerticalAlignment.Center,
        };
        manage.Click += (_, _) => Nav.Reset(new HomeView(Nav));

        Border card = UiElements.CreateCard(new Control[] { UiElements.CreateSplitRow(left, manage) });
        card.Padding = new Avalonia.Thickness(20);
        _loaderArea.Children.Add(card);
    }

    private async Task RefreshModsAsync()
    {
        _refreshCount++;
        int thisRefresh = _refreshCount;

        _modsArea.Children.Clear();
        _modsArea.Children.Add(new TextBlock { Text = Localization.Get("mods.loading"), Foreground = AppTheme.MutedBrush });

        List<InstalledMod> installed;
        HashSet<string> disabled;
        try
        {
            installed = await InstalledMods.ReadAsync(Settings.ExecutablePath);
            disabled = await PolyModConfig.ReadDisabledModsAsync(Settings.ExecutablePath);
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[LibraryView] Couldn't read installed mods: {exception.Message}");
            installed = new List<InstalledMod>();
            disabled = new HashSet<string>();
        }

        if (thisRefresh != _refreshCount)
            return;

        _installed = installed;
        RefreshRestartNotice();
        _modsArea.Children.Clear();

        if (_statusMessage is not null)
            _modsArea.Children.Add(BuildWarning(_statusMessage));

        if (_addedMessage is not null)
        {
            _modsArea.Children.Add(BuildMessage(MaterialIconKind.CheckCircleOutline, AppTheme.SuccessBrush, _addedMessage));
            _addedMessage = null;
        }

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

        foreach (InstalledMod mod in installed)
        {
            _modsArea.Children.Add(BuildModRow(mod, disabled.Contains(mod.Id)));

            await UiElements.LetScreenUpdateAsync();
            if (thisRefresh != _refreshCount)
                return;
        }
    }

    private void RefreshRestartNotice()
    {
        _restartNotice.Children.Clear();

        if (!_modsChanged || !Platform.Current.IsGameRunning(Settings.ExecutablePath))
            return;

        _restartNotice.Children.Add(UiElements.CreateBanner(
            MaterialIconKind.Restart,
            Localization.Get("mods.restartRequired"),
            Localization.Get("mods.restartGame"),
            () => _ = RestartGameAsync()));
    }

    private async Task RestartGameAsync()
    {
        await Platform.Current.StopGameAsync(Settings.ExecutablePath);
        _modsChanged = false;
        RefreshRestartNotice();

        if (!string.IsNullOrWhiteSpace(Settings.ExecutablePath))
            await GameLauncher.LaunchAsync(Settings.ExecutablePath);
    }

    private List<string> FindDependents(string modId)
    {
        return _installed
            .Where(mod => !mod.Id.Equals(modId, StringComparison.OrdinalIgnoreCase)
                && mod.Dependencies.Contains(modId, StringComparer.OrdinalIgnoreCase))
            .Select(mod => mod.Id)
            .ToList();
    }

    private bool HasDuplicate(InstalledMod mod)
    {
        return _installed.Count(other => other.Id.Equals(mod.Id, StringComparison.OrdinalIgnoreCase)) > 1;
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
                    UiElements.CreateIcon(MaterialIconKind.PuzzleOutline, 16, AppTheme.PrimaryContentBrush),
                    new TextBlock { Text = Localization.Get("library.browseCatalogue"), VerticalAlignment = VerticalAlignment.Center, Foreground = AppTheme.PrimaryContentBrush },
                },
            },
            Classes = { "primary" },
            HorizontalAlignment = HorizontalAlignment.Center,
            Padding = new Avalonia.Thickness(18, 12),
        };
        browse.Click += (_, _) => Nav.Reset(new CatalogueView(Nav));

        return new StackPanel
        {
            Spacing = 16,
            Margin = new Avalonia.Thickness(0, 48, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            Children =
            {
                UiElements.CreateIcon(MaterialIconKind.GhostOutline, 56, AppTheme.Base300Brush),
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

    private Control BuildModRow(InstalledMod mod, bool isDisabled)
    {
        StackPanel nameRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children =
            {
                new TextBlock
                {
                    Text = mod.Id,
                    FontWeight = FontWeight.SemiBold,
                    VerticalAlignment = VerticalAlignment.Center,
                },
            },
        };

        if (isDisabled)
        {
            Border disabledTag = UiElements.CreateTag(Localization.Get("mods.disabledLabel"));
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
                    Text = $"{mod.Version ?? ""}   {Localization.Get("mods.checksum", ModChecksum.Shorten(mod.Checksum))}",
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
                await PolyModConfig.SetModDisabledAsync(Settings.ExecutablePath, mod.Id, !isDisabled);
                _modsChanged = true;
            }
            catch (Exception exception)
            {
                _statusMessage = Localization.Get("mods.disableFailed", exception.Message);
                Console.WriteLine($"[LibraryView] {_statusMessage}");
            }

            await RefreshModsAsync();
        };

        bool hasDuplicate = HasDuplicate(mod);
        List<string> dependents = hasDuplicate ? new List<string>() : FindDependents(mod.Id);
        bool isConfirming = _pendingRemovalPath == mod.ArchivePath;

        Button remove = new()
        {
            Content = Localization.Get(isConfirming ? "mods.removeAnyway" : "mods.remove"),
            Classes = { "danger" },
        };
        remove.Click += async (_, _) =>
        {
            if ((dependents.Count > 0 || mod.AddedByHand) && !isConfirming)
            {
                _pendingRemovalPath = mod.ArchivePath;
                await RefreshModsAsync();
                return;
            }

            _pendingRemovalPath = null;
            try
            {
                await InstalledMods.RemoveAsync(mod.ArchivePath);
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
                _pendingRemovalPath = null;
                await RefreshModsAsync();
            };
            actions.Children.Add(cancel);
        }

        actions.Children.Add(remove);

        StackPanel rowContent = new() { Spacing = 10, Children = { UiElements.CreateSplitRow(text, actions) } };

        if (hasDuplicate)
            rowContent.Children.Add(BuildWarning(Localization.Get("mods.duplicateId", Path.GetFileName(mod.ArchivePath))));

        if (mod.AddedByHand)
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
        return BuildMessage(MaterialIconKind.AlertOutline, AppTheme.WarningBrush, text);
    }

    private static Control BuildMessage(MaterialIconKind iconKind, IBrush brush, string text)
    {
        MaterialIcon icon = UiElements.CreateIcon(iconKind, 15, brush);
        icon.Margin = new Avalonia.Thickness(0, 0, 8, 0);
        DockPanel.SetDock(icon, Dock.Left);

        return new DockPanel
        {
            Children =
            {
                icon,
                new TextBlock
                {
                    Text = text,
                    Foreground = brush,
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center,
                },
            },
        };
    }
}
