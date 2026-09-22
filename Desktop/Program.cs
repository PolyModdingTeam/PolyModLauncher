using Avalonia;

namespace PolyModLauncher;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        DesktopPlatformConfiguration.Configure();
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
    }
}
