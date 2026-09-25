using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Material.Icons;
using PolyModLauncher.Core;

namespace PolyModLauncher.Views;

public sealed class HomeView : ViewBase
{
    private readonly Image _appIcon = new() { Width = 56, Height = 56 };
    private readonly TextBlock _appName = new() { Text = "PolyMod", FontWeight = FontWeight.Bold, FontSize = 18 };
    private readonly TextBlock _subtitle = new() { Foreground = AppTheme.MutedBrush };
    private readonly StackPanel _statusArea = new() { Spacing = 12 };
    private readonly StackPanel _cardContent;
    private readonly Border _card;

    private CancellationTokenSource? _loadCancellation;

    public HomeView(Navigator navigator) : base(navigator)
    {
        StackPanel headerRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 14,
            Children = { _appIcon, new StackPanel { Children = { _appName, _subtitle }, VerticalAlignment = VerticalAlignment.Center } },
        };

        _cardContent = new StackPanel { Spacing = 16, Children = { headerRow, _statusArea } };
        _card = ViewsHelper.CreateCard(new Avalonia.Controls.Control[] { _cardContent }, 640);
        _card.Padding = new Avalonia.Thickness(24);

        _appIcon.Source = Assets.LoadBitmap("logo_nobg.png");
    }

    public override Avalonia.Controls.Control Build()
    {
        TextBlock line1 = new() { Text = Localization.Get("home.tagline1"), FontSize = 38, FontWeight = FontWeight.Bold };
        TextBlock line2 = new() { Text = Localization.Get("home.tagline2"), FontSize = 38, FontWeight = FontWeight.Bold, Foreground = AppTheme.PrimaryBrush, Margin = new Avalonia.Thickness(10, 0, 0, 0) };
        WrapPanel title = new()
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Children = { line1, line2 },
        };

        StackPanel page = new()
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Avalonia.Thickness(28, 56, 28, 28),
            Spacing = 28,
            Children = { title, _card },
        };

        return page;
    }

    public override void OnShown()
    {
        _ = RefreshAsync();
    }

    public override void OnHidden()
    {
        _loadCancellation?.Cancel();
    }

    private async Task RefreshAsync()
    {
        _loadCancellation?.Cancel();
        _loadCancellation = new CancellationTokenSource();
        CancellationToken cancellationToken = _loadCancellation.Token;

        string? executablePath = Settings.ExecutablePath;
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            ShowNoFolderState();
            return;
        }

        _subtitle.Text = DisplayFolderName(executablePath);
        _statusArea.Children.Clear();
        _statusArea.Children.Add(new TextBlock { Text = Localization.Get("home.detecting"), Foreground = AppTheme.MutedBrush });

        // Local, offline detection of the installed game version (doesn't need the network).
        if (Platforms.Current is IVersionProvider localVersionProvider)
        {
            string? installedVersion = await TryGetInstalledVersionAsync(localVersionProvider, executablePath, cancellationToken);
            if (cancellationToken.IsCancellationRequested) return;
            if (installedVersion is not null)
                _subtitle.Text = Localization.Get("home.polytopiaVersion", installedVersion);
        }

        await LoadCompatibleVersionsAsync(cancellationToken);
    }

    private void ShowNoFolderState()
    {
        _subtitle.Text = Localization.Get("home.noGameFolder");
        _statusArea.Children.Clear();

        Button selectFolderButton = new()
        {
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                HorizontalAlignment = HorizontalAlignment.Center,
                Children = { ViewsHelper.CreateIcon(MaterialIconKind.FolderOpenOutline, 16, AppTheme.PrimaryContentBrush), new TextBlock { Text = Localization.Get("home.selectFolder") } },
            },
            Classes = { "primary" },
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center,
        };
        selectFolderButton.Click += (_, _) => _ = PickExecutableAsync();
        _statusArea.Children.Add(selectFolderButton);
    }

    private async Task LoadCompatibleVersionsAsync(CancellationToken cancellationToken)
    {
        if (Platforms.Current is not IVersionProvider versionProvider)
        {
            ShowReadyControls(compatibleVersions: null);
            return;
        }

        try
        {
            IReadOnlyList<PolyModVersion> versions = await versionProvider.GetCompatibleVersionsAsync(Settings.ExecutablePath!);
            if (cancellationToken.IsCancellationRequested) return;

            if (!Settings.ShowPrereleaseVersions)
                versions = versions.Where(version => !version.Version.Contains('-')).ToList();

            ShowReadyControls(versions);
        }
        catch (Exception exception)
        {
            if (cancellationToken.IsCancellationRequested) return;
            ShowVersionListFailed(exception);
        }
    }

    private void ShowVersionListFailed(Exception exception)
    {
        Console.WriteLine($"[HomeView] {exception.Message}");
        _statusArea.Children.Clear();
        _statusArea.Children.Add(ViewsHelper.CreateBanner(
            MaterialIconKind.WifiOff,
            Localization.Get("home.versionListFailed"),
            Localization.Get("home.retry"),
            () => _ = RefreshAsync()));
    }

    private void ShowReadyControls(IReadOnlyList<PolyModVersion>? compatibleVersions)
    {
        _statusArea.Children.Clear();

        if (compatibleVersions is not null && compatibleVersions.Count == 0)
        {
            _statusArea.Children.Add(new TextBlock { Text = Localization.Get("home.noCompatibleVersion"), Foreground = AppTheme.MutedBrush });
            return;
        }

        if (compatibleVersions is { Count: > 1 })
        {
            ComboBox versionChoice = new() { ItemsSource = compatibleVersions, HorizontalAlignment = HorizontalAlignment.Stretch };
            PolyModVersion selected = compatibleVersions.FirstOrDefault(version =>
                string.Equals(version.Version, Settings.SelectedPolyModVersion, StringComparison.OrdinalIgnoreCase))
                ?? compatibleVersions[0];
            versionChoice.SelectedItem = selected;
            Settings.SelectedPolyModVersion = selected.Version;
            versionChoice.SelectionChanged += (_, _) =>
            {
                if (versionChoice.SelectedItem is PolyModVersion picked)
                    Settings.SelectedPolyModVersion = picked.Version;
            };
            _statusArea.Children.Add(versionChoice);
        }

        bool installed = Platforms.Current.IsInstalled(Settings.ExecutablePath);

        ProgressBar progress = new() { IsIndeterminate = true, IsVisible = false };

        Button primaryButton = new()
        {
            Content = Localization.Get(installed ? "play" : "install"),
            Classes = { "primary" },
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center,
        };

        Button uninstallButton = new()
        {
            Content = Localization.Get("uninstall"),
            Classes = { "outline" },
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            IsVisible = installed,
        };

        primaryButton.Click += async (_, _) =>
        {
            string path = Settings.ExecutablePath!;
            if (Platforms.Current.IsInstalled(path))
            {
                await Platforms.Current.PlayAsync(path);
                return;
            }

            primaryButton.IsEnabled = false;
            uninstallButton.IsEnabled = false;
            progress.IsVisible = true;
            try
            {
                await Platforms.Current.InstallAsync(path);
            }
            catch (Exception exception)
            {
                Console.WriteLine($"[HomeView] Install failed: {exception.Message}");
            }
            finally
            {
                progress.IsVisible = false;
                primaryButton.IsEnabled = true;
                uninstallButton.IsEnabled = true;
                ShowReadyControls(compatibleVersions);
            }
        };

        uninstallButton.Click += async (_, _) =>
        {
            string path = Settings.ExecutablePath!;
            primaryButton.IsEnabled = false;
            uninstallButton.IsEnabled = false;
            progress.IsVisible = true;
            try
            {
                await Platforms.Current.UninstallAsync(path);
            }
            catch (Exception exception)
            {
                Console.WriteLine($"[HomeView] Uninstall failed: {exception.Message}");
            }
            finally
            {
                progress.IsVisible = false;
                ShowReadyControls(compatibleVersions);
            }
        };

        _statusArea.Children.Add(primaryButton);
        if (installed)
            _statusArea.Children.Add(uninstallButton);
        _statusArea.Children.Add(progress);
    }

    private async Task PickExecutableAsync()
    {
        Window? window = (Avalonia.Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        if (window is null) return;

        IReadOnlyList<IStorageFile> files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Localization.Get("home.selectFolder"),
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType(Platforms.Current.ExecutableFilterName)
                {
                    Patterns = Platforms.Current.ExecutableExtensions
                        .Select(ext => string.IsNullOrEmpty(ext) ? "*" : $"*.{ext}")
                        .ToArray(),
                }
            }
        });

        IStorageFile? file = files.FirstOrDefault();
        if (file is null) return;

        Settings.ExecutablePath = file.Path.LocalPath;
        _ = RefreshAsync();
    }

    private static async Task<string?> TryGetInstalledVersionAsync(IVersionProvider provider, string executablePath, CancellationToken cancellationToken)
    {
        try
        {
            return await provider.GetInstalledGameVersionAsync(executablePath);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[HomeView] Couldn't read the local game version: {exception.Message}");
            return null;
        }
    }

    // The picker still selects a specific executable file (that's what the platform layer
    // needs to install/launch), but we display the containing folder — that's what the
    // "Game folder" copy in the mockups refers to.
    private static string DisplayFolderName(string executablePath)
    {
        string? folder = System.IO.Path.GetDirectoryName(executablePath);
        return string.IsNullOrEmpty(folder) ? executablePath : folder;
    }
}