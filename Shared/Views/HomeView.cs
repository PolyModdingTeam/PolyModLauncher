using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Material.Icons;
using PolyModLauncher.Core;

namespace PolyModLauncher.Views;

public sealed class HomeView : ViewBase, IDisposable
{
    private readonly Image _appIcon = new() { Width = 64, Height = 64, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly TextBlock _taglineAction = new()
    {
        FontSize = 36,
        FontWeight = FontWeight.Bold,
        Foreground = AppTheme.PrimaryBrush,
        HorizontalAlignment = HorizontalAlignment.Center,
    };
    private readonly TextBlock _appName = new() { Text = "PolyMod", FontWeight = FontWeight.Bold, FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly TextBlock _subtitle = new() { Foreground = AppTheme.MutedBrush, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel _statusArea = new() { Spacing = 12 };
    private readonly ProgressBar _progressBar = new() { Minimum = 0, Maximum = 1 };
    private readonly TextBlock _progressText = new()
    {
        Foreground = AppTheme.MutedBrush,
        FontSize = 12,
        TextAlignment = TextAlignment.Center,
        TextWrapping = TextWrapping.Wrap,
    };

    private CancellationTokenSource? _loadCancellation;
    private DispatcherTimer? _gameWatch;
    private DateTime _launchedAt;
    private bool _gameSeen;
    private bool _onlyPrereleaseAvailable;
    private IReadOnlyList<PolyModVersion>? _compatibleVersions;
    private string? _gameVersion;
    private string? _installedPolyModVersion;
    private static string? _updatingToVersion;
    private static InstallProgress? _installStatus;
    private static string? _installError;
    private static bool _switchedToWindowsVersion;
    private static event Action? InstallStatusChanged;

    public HomeView(Navigator navigator) : base(navigator)
    {
        Assets.ShowBitmap(_appIcon, "logo_halfbg.png", 160);
        RenderOptions.SetBitmapInterpolationMode(_appIcon, BitmapInterpolationMode.HighQuality);
    }

    public override Control Build()
    {
        TextBlock welcome = new()
        {
            Text = Localization.Get("home.welcome"),
            FontSize = 36,
            FontWeight = FontWeight.Bold,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        TextBlock tagline = new()
        {
            Text = Localization.Get("home.taglineSubtitle"),
            Foreground = AppTheme.MutedBrush,
            FontSize = 14,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 440,
            Margin = new Avalonia.Thickness(0, 6, 0, 0),
        };

        StackPanel header = new()
        {
            Spacing = 0,
            HorizontalAlignment = HorizontalAlignment.Center,
            Children = { welcome, _taglineAction, tagline },
        };

        StackPanel cardContent = new()
        {
            Spacing = 14,
            Children = { _appIcon, _appName, _subtitle, _statusArea },
        };

        Border card = ViewsHelper.CreateCard(new Control[] { cardContent });
        card.Padding = new Avalonia.Thickness(24);

        StackPanel page = new()
        {
            MaxWidth = 460,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Avalonia.Thickness(28, 24),
            Spacing = 26,
            Children = { header, card },
        };

        return new ScrollViewer { Content = page };
    }

    public override void OnShown()
    {
        InstallTracker.Changed += OnInstallStateChanged;
        InstallStatusChanged += ApplyInstallStatus;
        _ = RefreshAsync();
    }

    public override void OnHidden()
    {
        InstallTracker.Changed -= OnInstallStateChanged;
        InstallStatusChanged -= ApplyInstallStatus;
        _loadCancellation?.Cancel();
    }

    public void Dispose()
    {
        StopGameWatch();
        _loadCancellation?.Dispose();
        _loadCancellation = null;
    }

    private void StartGameWatch()
    {
        StopGameWatch();

        _launchedAt = DateTime.UtcNow;
        _gameSeen = false;
        _gameWatch = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _gameWatch.Tick += (_, _) =>
        {
            if (Platforms.Current.IsGameRunning(Settings.ExecutablePath))
            {
                _gameSeen = true;
                return;
            }

            if (!_gameSeen && DateTime.UtcNow - _launchedAt < TimeSpan.FromSeconds(60))
                return;

            StopGameWatch();
            ShowReadyControls();
        };
        _gameWatch.Start();

        ShowReadyControls();
    }

    private void StopGameWatch()
    {
        _gameWatch?.Stop();
        _gameWatch = null;
    }

    private async void OnInstallStateChanged()
    {
        if (string.IsNullOrWhiteSpace(Settings.ExecutablePath))
            return;

        if (!InstallTracker.IsRunning(InstallTracker.LoaderId))
            await ReadInstalledPolyModVersionAsync();

        if (Platforms.Current.NeedsWindowsVersion(Settings.ExecutablePath))
            ShowWindowsVersionNeededState();
        else
            ShowReadyControls();
    }

    private async Task ReadInstalledPolyModVersionAsync()
    {
        string? executablePath = Settings.ExecutablePath;
        _installedPolyModVersion = await Task.Run(() => Platforms.Current.GetInstalledPolyModVersion(executablePath));
    }

    private async Task RefreshAsync()
    {
        _loadCancellation?.Cancel();
        _loadCancellation = new CancellationTokenSource();
        CancellationToken cancellationToken = _loadCancellation.Token;

        _subtitle.Text = Localization.Get("home.detecting");
        _statusArea.Children.Clear();

        string? executablePath = await Task.Run(() => Platforms.Current.FindGame());
        Settings.ExecutablePath = executablePath;
        if (cancellationToken.IsCancellationRequested) return;

        if (string.IsNullOrWhiteSpace(executablePath))
        {
            if (Platforms.Current.CanPickGame)
                ShowNoFolderState();
            else
                ShowGameNotInstalledState();
            return;
        }

        if (Platforms.Current.NeedsWindowsVersion(executablePath))
        {
            ShowWindowsVersionNeededState();
            return;
        }

        string? installedVersion = await TryGetInstalledVersionAsync(executablePath, cancellationToken);
        if (cancellationToken.IsCancellationRequested) return;

        _gameVersion = installedVersion;
        _subtitle.Text = installedVersion is not null
            ? Localization.Get("home.polytopiaVersion", installedVersion)
            : DisplayFolderName(executablePath);

        await LoadCompatibleVersionsAsync(cancellationToken);
    }

    private void ShowNoFolderState()
    {
        _subtitle.Text = Localization.Get("home.noGameFolder");
        _taglineAction.Text = Localization.Get("home.installPolyMod");
        _statusArea.Children.Clear();
        Button selectFolder = CreateWideButton(
            new TextBlock { Text = Localization.Get("home.selectFolder"), VerticalAlignment = VerticalAlignment.Center },
            MaterialIconKind.FolderOpenOutline,
            "primary");
        selectFolder.Click += (_, _) => _ = PickExecutableAsync();
        _statusArea.Children.Add(selectFolder);
    }

    private void ShowWindowsVersionNeededState()
    {
        bool isBusy = InstallTracker.IsRunning(InstallTracker.LoaderId);
        _subtitle.Text = Localization.Get("home.linuxVersion");
        _taglineAction.Text = Localization.Get("home.installPolyMod");
        _statusArea.Children.Clear();

        if (!isBusy && _installError is not null)
            _statusArea.Children.Add(ViewsHelper.CreateBanner(MaterialIconKind.AlertCircleOutline, _installError));

        _statusArea.Children.Add(new TextBlock
        {
            Text = Localization.Get(_switchedToWindowsVersion ? "home.waitForWindowsVersion" : "home.windowsVersionNeeded"),
            Foreground = AppTheme.MutedBrush,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
        });

        if (_switchedToWindowsVersion)
        {
            Button checkAgain = CreateWideButton(
                new TextBlock { Text = Localization.Get("home.checkAgain"), VerticalAlignment = VerticalAlignment.Center },
                MaterialIconKind.Refresh,
                "primary");
            checkAgain.Click += (_, _) => _ = RefreshAsync();
            _statusArea.Children.Add(checkAgain);
            return;
        }

        Button switchVersion = CreateWideButton(
            new TextBlock
            {
                Text = Localization.Get(isBusy ? "home.installing" : "home.switchToWindowsVersion"),
                VerticalAlignment = VerticalAlignment.Center,
            },
            MaterialIconKind.Download,
            "primary");
        switchVersion.IsEnabled = !isBusy;
        switchVersion.Click += (_, _) => _ = SwitchToWindowsVersionAsync(Settings.ExecutablePath!);

        _progressBar.IsVisible = isBusy;
        ApplyInstallStatus();
        _statusArea.Children.Add(switchVersion);
        _statusArea.Children.Add(_progressBar);
        _statusArea.Children.Add(_progressText);
    }

    private void ShowGameNotInstalledState()
    {
        _subtitle.Text = Localization.Get("home.gameNotInstalled");
        _taglineAction.Text = Localization.Get("home.installPolyMod");
        _statusArea.Children.Clear();
        Button checkAgain = CreateWideButton(
            new TextBlock { Text = Localization.Get("home.checkAgain"), VerticalAlignment = VerticalAlignment.Center },
            MaterialIconKind.Refresh,
            "primary");
        checkAgain.Click += (_, _) => _ = RefreshAsync();
        _statusArea.Children.Add(checkAgain);
    }

    private async Task LoadCompatibleVersionsAsync(CancellationToken cancellationToken)
    {
        try
        {
            string executablePath = Settings.ExecutablePath!;
            IReadOnlyList<PolyModVersion> allVersions = await Task.Run(() => Platforms.Current.GetCompatibleVersionsAsync(executablePath));
            await ReadInstalledPolyModVersionAsync();
            if (cancellationToken.IsCancellationRequested) return;

            IReadOnlyList<PolyModVersion> versions = Settings.ShowPrereleaseVersions
                ? allVersions
                : allVersions.Where(version => !version.Version.Contains('-')).ToList();

            _onlyPrereleaseAvailable = versions.Count == 0 && allVersions.Count > 0;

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

        if (Platforms.Current.IsInstalled(Settings.ExecutablePath))
        {
            ShowReadyControls(null);
            _statusArea.Children.Insert(0, ViewsHelper.CreateBanner(
                MaterialIconKind.WifiOff,
                Localization.Get("home.offline"),
                Localization.Get("home.retry"),
                () => _ = RefreshAsync()));
            return;
        }

        _statusArea.Children.Clear();
        _statusArea.Children.Add(ViewsHelper.CreateBanner(
            MaterialIconKind.WifiOff,
            Localization.Get("home.versionListFailed"),
            Localization.Get("home.retry"),
            () => _ = RefreshAsync()));
    }

    private void ShowReadyControls(IReadOnlyList<PolyModVersion>? compatibleVersions)
    {
        _compatibleVersions = compatibleVersions;
        ShowReadyControls();
    }

    private void ShowReadyControls()
    {
        IReadOnlyList<PolyModVersion>? compatibleVersions = _compatibleVersions;
        _statusArea.Children.Clear();

        bool installed = Platforms.Current.IsInstalled(Settings.ExecutablePath);
        bool isBusy = InstallTracker.IsRunning(InstallTracker.LoaderId);
        bool isGameRunning = _gameWatch is not null || Platforms.Current.IsGameRunning(Settings.ExecutablePath);
        _taglineAction.Text = Localization.Get(installed ? "home.readyToPlay" : "home.installPolyMod");

        if (!isBusy && _installError is not null)
            _statusArea.Children.Add(ViewsHelper.CreateBanner(MaterialIconKind.AlertCircleOutline, _installError));

        if (!installed && !isBusy && compatibleVersions is { Count: 0 })
        {
            _statusArea.Children.Add(new TextBlock
            {
                Text = Localization.Get(_onlyPrereleaseAvailable ? "home.onlyPrerelease" : "home.noCompatibleVersion"),
                Foreground = AppTheme.MutedBrush,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
            });
            return;
        }

        PolyModVersion? selectedVersion = null;

        if (compatibleVersions is { Count: > 0 })
        {
            selectedVersion = compatibleVersions.FirstOrDefault(version =>
                string.Equals(version.Version, Settings.SelectedPolyModVersion, StringComparison.OrdinalIgnoreCase))
                ?? compatibleVersions[0];
            Settings.SelectedPolyModVersion = selectedVersion.Version;
        }

        _progressBar.IsVisible = isBusy;
        ApplyInstallStatus();

        string primaryText;
        if (isBusy && _updatingToVersion is not null)
            primaryText = Localization.Get("home.updating", _updatingToVersion);
        else if (isBusy)
            primaryText = Localization.Get(installed ? "home.uninstalling" : "home.installing");
        else if (installed)
            primaryText = Localization.Get("play");
        else if (Settings.DeveloperMode)
            primaryText = Localization.Get("home.installPlugin");
        else if (selectedVersion is null)
            primaryText = Localization.Get("install");
        else
            primaryText = Localization.Get("home.installVersion", selectedVersion.Version);

        TextBlock primaryLabel = new() { Text = primaryText, VerticalAlignment = VerticalAlignment.Center };

        if (isGameRunning && installed && !isBusy)
            primaryLabel.Text = Localization.Get("home.gameRunning");

        Button primaryButton = CreateWideButton(
            primaryLabel,
            installed ? MaterialIconKind.Play : MaterialIconKind.Download,
            "primary");
        primaryButton.IsEnabled = !isBusy && !isGameRunning;

        Button uninstallButton = CreateWideButton(
            new TextBlock
            {
                Text = Localization.Get(Settings.DeveloperMode ? "home.removePlugin" : "uninstall"),
                VerticalAlignment = VerticalAlignment.Center,
            },
            MaterialIconKind.TrashCanOutline,
            "outline");
        uninstallButton.IsEnabled = !isBusy;

        PolyModVersion? newerVersion = installed && !isBusy && !isGameRunning && compatibleVersions is not null
            ? FindNewerPolyModVersion(compatibleVersions, _installedPolyModVersion)
            : null;
        if (newerVersion is not null)
            _statusArea.Children.Add(ViewsHelper.CreateBanner(
                MaterialIconKind.ArrowUpBoldCircleOutline,
                Localization.Get("home.polyModUpdate", newerVersion.Version),
                Localization.Get("home.update"),
                () => _ = UpdatePolyModAsync(newerVersion)));

        if (selectedVersion is not null && _gameVersion is not null
            && VersionComparer.Compare(selectedVersion.PolytopiaVersion, _gameVersion) != 0)
            _statusArea.Children.Add(ViewsHelper.CreateBanner(
                MaterialIconKind.AlertOutline,
                Localization.Get("home.olderGameVersion", selectedVersion.PolytopiaVersion)));

        if (compatibleVersions is { Count: > 0 } && selectedVersion is not null)
            _statusArea.Children.Add(CreateVersionPicker(compatibleVersions, selectedVersion, installed, picked =>
            {
                Settings.SelectedPolyModVersion = picked.Version;
                if (!installed)
                    primaryLabel.Text = Localization.Get("home.installVersion", picked.Version);
            }));

        primaryButton.Click += async (_, _) =>
        {
            string path = Settings.ExecutablePath!;

            if (Platforms.Current.IsInstalled(path))
            {
                await LaunchGate.LaunchAsync(path);
                StartGameWatch();
                return;
            }

            await InstallSelectedVersionAsync(path);
        };

        uninstallButton.Click += async (_, _) =>
        {
            string path = Settings.ExecutablePath!;
            _installError = null;

            await InstallTracker.RunAsync(InstallTracker.LoaderId, async () =>
            {
                try
                {
                    if (Settings.DeveloperMode)
                        await Platforms.Current.UninstallPluginOnlyAsync(path);
                    else
                        await Platforms.Current.UninstallAsync(path);
                }
                catch (Exception exception)
                {
                    Console.WriteLine($"[HomeView] Uninstall failed: {exception.Message}");
                    _installError = Localization.Get("home.uninstallFailed", exception.Message);
                }
            });
        };

        _statusArea.Children.Add(primaryButton);

        if (isGameRunning && installed)
        {
            Button restartButton = CreateWideButton(
                new TextBlock { Text = Localization.Get("home.restart"), VerticalAlignment = VerticalAlignment.Center },
                MaterialIconKind.Restart,
                "outline");
            restartButton.Click += async (_, _) =>
            {
                await Platforms.Current.StopGameAsync(Settings.ExecutablePath);
                await LaunchGate.LaunchAsync(Settings.ExecutablePath!);
                StartGameWatch();
            };
            _statusArea.Children.Add(restartButton);
        }

        if (installed)
            _statusArea.Children.Add(uninstallButton);
        _statusArea.Children.Add(_progressBar);
        _statusArea.Children.Add(_progressText);

        if (installed && Settings.IsPolyModDisabled)
            _statusArea.Children.Add(new TextBlock
            {
                Text = Localization.Get("home.polyModDisabled"),
                Foreground = AppTheme.MutedBrush,
                FontSize = 12,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
            });
    }

    private static PolyModVersion? FindNewerPolyModVersion(IReadOnlyList<PolyModVersion> versions, string? installedVersion)
    {
        if (installedVersion is null)
            return null;

        PolyModVersion? newest = null;
        foreach (PolyModVersion version in versions)
        {
            if (VersionComparer.Compare(version.Version, installedVersion) <= 0)
                continue;

            if (newest is null || VersionComparer.Compare(version.Version, newest.Version) > 0)
                newest = version;
        }

        return newest;
    }

    private static async Task UpdatePolyModAsync(PolyModVersion version)
    {
        Settings.SelectedPolyModVersion = version.Version;
        _updatingToVersion = version.Version;

        try
        {
            await InstallSelectedVersionAsync(Settings.ExecutablePath!);
        }
        finally
        {
            _updatingToVersion = null;
        }
    }

    private static Task InstallSelectedVersionAsync(string path)
    {
        return RunInstallAsync(async progress =>
        {
            if (Settings.DeveloperMode)
                await Platforms.Current.InstallPluginOnlyAsync(path, progress);
            else
                await Platforms.Current.InstallAsync(path, progress);
        });
    }

    private static Task SwitchToWindowsVersionAsync(string path)
    {
        return RunInstallAsync(async progress =>
        {
            await Platforms.Current.SwitchToWindowsVersionAsync(path, progress);
            _switchedToWindowsVersion = true;
        });
    }

    private static async Task RunInstallAsync(Func<IProgress<InstallProgress>, Task> install)
    {
        _installError = null;
        _installStatus = null;

        Progress<InstallProgress> progress = new(status =>
        {
            if (!InstallTracker.IsRunning(InstallTracker.LoaderId))
                return;

            _installStatus = status;
            InstallStatusChanged?.Invoke();
        });

        await InstallTracker.RunAsync(InstallTracker.LoaderId, async () =>
        {
            try
            {
                await install(progress);
            }
            catch (Exception exception)
            {
                Console.WriteLine($"[HomeView] Install failed: {exception.Message}");
                _installError = Localization.Get("home.installFailed", exception.Message);
            }
            finally
            {
                _installStatus = null;
            }
        });
    }

    private void ApplyInstallStatus()
    {
        InstallProgress? status = InstallTracker.IsRunning(InstallTracker.LoaderId) ? _installStatus : null;

        _progressBar.IsIndeterminate = status?.Fraction is null;
        _progressBar.Value = status?.Fraction ?? 0;
        _progressText.Text = status?.Message ?? "";
        _progressText.IsVisible = status is not null;
    }

    private static Control CreateVersionPicker(IReadOnlyList<PolyModVersion> versions, PolyModVersion selected, bool installed, Action<PolyModVersion> onPicked)
    {
        StackPanel label = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children =
            {
                ViewsHelper.CreateIcon(MaterialIconKind.SourceBranch, 15, AppTheme.MutedBrush),
                new TextBlock { Text = Localization.Get("home.version"), FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center },
            },
        };

        ComboBox picker = new()
        {
            ItemsSource = versions,
            SelectedItem = selected,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsEnabled = !installed,
        };
        picker.SelectionChanged += (_, _) =>
        {
            if (picker.SelectedItem is PolyModVersion picked)
                onPicked(picked);
        };

        return new StackPanel { Spacing = 8, Children = { label, picker } };
    }

    private static Button CreateWideButton(TextBlock label, MaterialIconKind icon, string styleClass)
    {
        label.Foreground = styleClass == "primary" ? AppTheme.PrimaryContentBrush : AppTheme.BaseContentBrush;

        return new Button
        {
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                HorizontalAlignment = HorizontalAlignment.Center,
                Children =
                {
                    ViewsHelper.CreateIcon(icon, 16, styleClass == "primary" ? AppTheme.PrimaryContentBrush : AppTheme.BaseContentBrush),
                    label,
                },
            },
            Classes = { styleClass },
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            Padding = new Avalonia.Thickness(14, 12),
        };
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
                        .Select(extension => string.IsNullOrEmpty(extension) ? "*" : $"*.{extension}")
                        .ToArray(),
                }
            }
        });

        IStorageFile? file = files.Count > 0 ? files[0] : null;
        if (file is null) return;

        Settings.ExecutablePath = file.Path.LocalPath;
        LaunchGate.Disarm();
        _ = RefreshAsync();
    }

    private static async Task<string?> TryGetInstalledVersionAsync(string executablePath, CancellationToken cancellationToken)
    {
        try
        {
            return await Platforms.Current.GetInstalledGameVersionAsync(executablePath);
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

    private static string DisplayFolderName(string executablePath)
    {
        string? folder = Path.GetDirectoryName(executablePath);
        return string.IsNullOrEmpty(folder) ? executablePath : folder;
    }
}
