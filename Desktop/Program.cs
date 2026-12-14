using Avalonia;
using PolyModLauncher.Core;

namespace PolyModLauncher;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, error) => LogCrash(error.ExceptionObject as Exception);

        try
        {
            DesktopPlatform.DeleteReplacedFiles();
            DesktopPlatformConfiguration.Configure();
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception exception)
        {
            LogCrash(exception);
            throw;
        }
    }

    public static string CrashLogPath
    {
        get
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "PolyModLauncher", "crash.log");
        }
    }

    private static void LogCrash(Exception? exception)
    {
        if (exception is null) return;

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CrashLogPath)!);
            File.AppendAllText(CrashLogPath, $"{DateTime.Now:u}{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}");
        }
        catch
        {
        }
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
    }
}
