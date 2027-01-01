using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Material.Icons.Avalonia;
using System.Reflection;
using PolyModLauncher.Core;
using PolyModLauncher.Game;
using PolyModLauncher.Mods;
using PolyModLauncher.Net;
using PolyModLauncher.Platforms;
using PolyModLauncher.UI;
using PolyModLauncher.Updates;
using PolyModLauncher.Views;

namespace PolyModLauncher;

public class App : Application
{
    public static string LauncherVersion
    {
        get
        {
            return typeof(App).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(attribute => attribute.Key == "LauncherVersion")?.Value ?? "";
        }
    }

    public static BackendClient Backend { get; } = new(new BackendOptions
    {
        BaseUrl = "https://polymod.dev/api"
    });

    public static AuthSession Session { get; } = new();

    private static Task? _restoreTask;

    static App()
    {
        Backend.TokenRefreshHandler = ct => Session.TryRefreshAsync(Backend, ct);
    }

    public override void Initialize()
    {
        Localization.Load();
        ApplyThemeResources();

        Styles.Add(new FluentTheme());
        Styles.Add(new MaterialIconStyles(null));
        Styles.Add(GlobalStyles.Create());

        AppTheme.Changed += OnThemeChanged;

        if (Platform.Current.IsMobile)
            TouchScrolling.Enable();
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            GameLauncher.ListenForGame();

            MainWindow window = new(CreateMainView());
            desktop.MainWindow = window;
            desktop.ShutdownRequested += (_, _) => GameLauncher.DisableLoader();
            window.Opened += (_, _) => _ = OfferLauncherUpdateAsync(window);
            OpenedModFiles.Received += () => Dispatcher.UIThread.Post(window.BringToFront);
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
        {
            MainView mainView = CreateMainView();
            singleView.MainView = mainView;
            _ = OfferLauncherUpdateAsync(mainView);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static MainView CreateMainView()
    {
        Navigator navigator = new();
        MainView mainView = new(navigator);

        if (OpenedModFiles.HasWaiting)
            navigator.NavigateTo(new LibraryView(navigator));
        else
            navigator.NavigateTo(new HomeView(navigator));

        OpenedModFiles.Received += () => Dispatcher.UIThread.Post(() => ShowOpenedMods(navigator));
        _ = EnsureSessionRestoredAsync();

        return mainView;
    }

    private static void ShowOpenedMods(Navigator navigator)
    {
        if (navigator.Current is LibraryView library)
            library.OnShown();
        else
            navigator.Reset(new LibraryView(navigator));
    }

    private static async Task OfferLauncherUpdateAsync(Window owner)
    {
        string? newVersion = await FindNewVersionAsync();
        if (newVersion is not null)
            await new LauncherUpdateWindow(newVersion).ShowDialog(owner);
    }

    private static async Task OfferLauncherUpdateAsync(MainView mainView)
    {
        string? newVersion = await FindNewVersionAsync();
        if (newVersion is not null)
            mainView.ShowUpdatePopup(newVersion);
    }

    private static async Task<string?> FindNewVersionAsync()
    {
        try
        {
            return await Platform.Current.FindLauncherUpdateAsync();
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[App] Couldn't check for launcher updates: {exception.Message}");
            return null;
        }
    }

    public static Task EnsureSessionRestoredAsync()
    {
        return _restoreTask ??= Session.TryRestoreAsync(Backend);
    }

    private void OnThemeChanged()
    {
        ApplyThemeResources();

        if (Styles.Count > 0)
            Styles.RemoveAt(Styles.Count - 1);

        Styles.Add(GlobalStyles.Create());
    }

    private void ApplyThemeResources()
    {
        RequestedThemeVariant = AppTheme.IsDark ? ThemeVariant.Dark : ThemeVariant.Light;

        Resources["SystemAccentColor"] = AppTheme.Primary;
        Resources["SystemAccentColorLight1"] = AppTheme.Mix(AppTheme.Primary, Colors.White, 0.15);
        Resources["SystemAccentColorLight2"] = AppTheme.Mix(AppTheme.Primary, Colors.White, 0.30);
        Resources["SystemAccentColorLight3"] = AppTheme.Mix(AppTheme.Primary, Colors.White, 0.45);
        Resources["SystemAccentColorDark1"] = AppTheme.Mix(AppTheme.Primary, Colors.Black, 0.15);
        Resources["SystemAccentColorDark2"] = AppTheme.Mix(AppTheme.Primary, Colors.Black, 0.30);
        Resources["SystemAccentColorDark3"] = AppTheme.Mix(AppTheme.Primary, Colors.Black, 0.45);
    }
}
