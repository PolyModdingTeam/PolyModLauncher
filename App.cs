using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using PolyModLauncher.Core;
using PolyModLauncher.Net;
using PolyModLauncher.Views;

namespace PolyModLauncher;

public class App : Application
{
    public static BackendClient Backend { get; } = new(new BackendOptions
    {
        BaseUrl = "https://polymod.dev/api"
    });

    public static AuthSession Session { get; } = new();

    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        // RequestedThemeVariant = ThemeVariant.Dark;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var navigator = new Navigator();
            var window = new ShellWindow(navigator);

            navigator.NavigateTo(new LoginView(navigator));
            _ = RestoreSessionAsync(navigator);

            desktop.MainWindow = window;
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static async Task RestoreSessionAsync(Navigator navigator)
    {
        if (await Session.TryRestoreAsync(Backend))
            navigator.Reset(new HomeView(navigator));
    }
}
