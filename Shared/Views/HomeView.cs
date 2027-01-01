using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Material.Icons;
using PolyModLauncher.Core;
using PolyModLauncher.Game;
using PolyModLauncher.Installation;
using PolyModLauncher.Platforms;
using PolyModLauncher.PolyMod;
using PolyModLauncher.UI;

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

    public HomeView(Navigator navigator) : base(navigator)
    {
        AssetImages.Show(_appIcon, "logo_halfbg.png", 160);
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

        Border card = UiElements.CreateCard(new Control[] { cardContent });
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
        PolyModInstaller.StatusChanged += ApplyInstallStatus;
        _ = RefreshAsync();
    }

    public override void OnHidden()
    {
        InstallTracker.Changed -= OnInstallStateChanged;
        PolyModInstaller.StatusChanged -= ApplyInstallStatus;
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
            if (Platform.Current.IsGameRunning(Settings.ExecutablePath))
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

        if (!PolyModInstaller.IsRunning)
            await ReadInstalledPolyModVersionAsync();

        if (Platform.Current.NeedsWindowsVersion(Settings.ExecutablePath))
            ShowWindowsVersionNeededState();
        else
            ShowReadyControls();
    }

    private async Task ReadInstalledPolyModVersionAsync()
    {
        string? executablePath = Settings.ExecutablePath;
        _installedPolyModVersion = await Task.Run(() => Platform.Current.GetInstalledPolyModVersion(executablePath));
    }

    private async Task RefreshAsync()
    {
        _loadCancellation?.Cancel();
        _loadCancellation = new CancellationTokenSource();
        CancellationToken cancellationToken = _loadCancellation.Token;

        _subtitle.Text = Localization.Get("home.detecting");
        _statusArea.Children.Clear();

        string? executablePath = await Task.Run(() => Platform.Current.FindGame());
        Settings.ExecutablePath = executablePath;
        if (cancellationToken.IsCancellationRequested) return;

        if (string.IsNullOrWhiteSpace(executablePath))
        {
            if (Platform.Current.CanPickGame)
                ShowNoFolderState();
            else
                ShowGameNotInstalledState();
            return;
        }

        if (Platform.Current.NeedsWindowsVersion(executablePath))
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
        selectFolder.Click += (_, _) => _ = PickGameAsync();
        _statusArea.Children.Add(selectFolder);
    }

    private void ShowWindowsVersionNeededState()
    {
        bool isBusy = PolyModInstaller.IsRunning;
        _subtitle.Text = Localization.Get("home.linuxVersion");
        _taglineAction.Text = Localization.Get("home.installPolyMod");
        _statusArea.Children.Clear();

        if (!isBusy && PolyModInstaller.Error is not null)
            _statusArea.Children.Add(UiElements.CreateBanner(MaterialIconKind.AlertCircleOutline, PolyModInstaller.Error));

        _statusArea.Children.Add(new TextBlock
        {
            Text = Localization.Get(PolyModInstaller.SwitchedToWindowsVersion ? "home.waitForWindowsVersion" : "home.windowsVersionNeeded"),
            Foreground = AppTheme.MutedBrush,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
        });

        if (PolyModInstaller.SwitchedToWindowsVersion)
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
        switchVersion.Click += (_, _) => _ = PolyModInstaller.SwitchToWindowsVersionAsync(Settings.ExecutablePath!);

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
            IReadOnlyList<PolyModVersion> allVersions = await Task.Run(() => Platform.Current.GetCompatibleVersionsAsync(executablePath));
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

        if (Platform.Current.IsPolyModInstalled(Settings.ExecutablePath))
        {
            ShowReadyControls(null);
            _statusArea.Children.Insert(0, UiElements.CreateBanner(
                MaterialIconKind.WifiOff,
                Localization.Get("home.offline"),
                Localization.Get("home.retry"),
                () => _ = RefreshAsync()));
            return;
        }

        _statusArea.Children.Clear();
        _statusArea.Children.Add(UiElements.CreateBanner(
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

        bool installed = Platform.Current.IsPolyModInstalled(Settings.ExecutablePath);
        bool isBusy = PolyModInstaller.IsRunning;
        bool isGameRunning = _gameWatch is not null || Platform.Current.IsGameRunning(Settings.ExecutablePath);
        _taglineAction.Text = Localization.Get(installed ? "home.readyToPlay" : "home.installPolyMod");

        if (!isBusy && PolyModInstaller.Error is not null)
            _statusArea.Children.Add(UiElements.CreateBanner(MaterialIconKind.AlertCircleOutline, PolyModInstaller.Error));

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
        if (isBusy && PolyModInstaller.UpdatingToVersion is not null)
            primaryText = Localization.Get("home.updating", PolyModInstaller.UpdatingToVersion);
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
            ? PolyModVersions.FindNewer(compatibleVersions, _installedPolyModVersion)
            : null;
        if (newerVersion is not null)
            _statusArea.Children.Add(UiElements.CreateBanner(
                MaterialIconKind.ArrowUpBoldCircleOutline,
                Localization.Get("home.polyModUpdate", newerVersion.Version),
                Localization.Get("home.update"),
                () => _ = PolyModInstaller.UpdateAsync(Settings.ExecutablePath!, newerVersion)));

        if (selectedVersion is not null && _gameVersion is not null
            && VersionComparer.Compare(selectedVersion.PolytopiaVersion, _gameVersion) != 0)
            _statusArea.Children.Add(UiElements.CreateBanner(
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

            if (Platform.Current.IsPolyModInstalled(path))
            {
                await GameLauncher.LaunchAsync(path);
                StartGameWatch();
                return;
            }

            await PolyModInstaller.InstallAsync(path);
        };

        uninstallButton.Click += (_, _) => _ = PolyModInstaller.UninstallAsync(Settings.ExecutablePath!);

        _statusArea.Children.Add(primaryButton);

        if (isGameRunning && installed)
        {
            Button restartButton = CreateWideButton(
                new TextBlock { Text = Localization.Get("home.restart"), VerticalAlignment = VerticalAlignment.Center },
                MaterialIconKind.Restart,
                "outline");
            restartButton.Click += async (_, _) =>
            {
                await Platform.Current.StopGameAsync(Settings.ExecutablePath);
                await GameLauncher.LaunchAsync(Settings.ExecutablePath!);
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

    private void ApplyInstallStatus()
    {
        InstallProgress? status = PolyModInstaller.Status;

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
                UiElements.CreateIcon(MaterialIconKind.SourceBranch, 15, AppTheme.MutedBrush),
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
                    UiElements.CreateIcon(icon, 16, styleClass == "primary" ? AppTheme.PrimaryContentBrush : AppTheme.BaseContentBrush),
                    label,
                },
            },
            Classes = { styleClass },
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            Padding = new Avalonia.Thickness(14, 12),
        };
    }

    private async Task PickGameAsync()
    {
        if (await GameFilePicker.PickAsync(Localization.Get("home.selectFolder")))
            await RefreshAsync();
    }

    private static async Task<string?> TryGetInstalledVersionAsync(string executablePath, CancellationToken cancellationToken)
    {
        try
        {
            return await Platform.Current.GetGameVersionAsync(executablePath);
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
