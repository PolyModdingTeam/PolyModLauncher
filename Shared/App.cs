using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Material.Icons.Avalonia;
using System.Reflection;
using PolyModLauncher.Core;
using PolyModLauncher.Net;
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
    public static LaunchPipeServer LaunchPipeServer { get; } = new();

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

        if (Platforms.Current.IsMobile)
            TouchScrolling.Enable();
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            LaunchPipeServer.PayloadDelivered += LaunchGate.Disarm;
            LaunchPipeServer.Start();
            LaunchGate.Disarm();

            ShellWindow window = new(CreateShell());
            desktop.MainWindow = window;
            desktop.ShutdownRequested += (_, _) => LaunchGate.Disarm();
            window.Opened += (_, _) => _ = OfferLauncherUpdateAsync(window);
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
        {
            singleView.MainView = CreateShell();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static ShellView CreateShell()
    {
        Navigator navigator = new();
        ShellView shell = new(navigator);

        navigator.NavigateTo(new HomeView(navigator));
        _ = EnsureSessionRestoredAsync();

        return shell;
    }

    private static async Task OfferLauncherUpdateAsync(Window owner)
    {
        string? newVersion;
        try
        {
            newVersion = await Platforms.Current.FindNewVersionAsync();
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[App] Couldn't check for launcher updates: {exception.Message}");
            return;
        }

        if (newVersion is null)
            return;

        await new LauncherUpdateWindow(newVersion).ShowDialog(owner);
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
