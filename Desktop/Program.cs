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
            string? modPath = args.FirstOrDefault(File.Exists);
            if (IsHandledByRunningLauncher(modPath))
                return;

            if (modPath is not null)
                OpenedModFiles.Add(File.ReadAllBytes(modPath));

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

    private static bool IsHandledByRunningLauncher(string? modPath)
    {
        if (modPath is not null && ModFilePipe.TrySend(modPath))
            return true;

        bool isFirstLauncher = ModFilePipe.TryListen();
        return !isFirstLauncher && modPath is not null && ModFilePipe.TrySend(modPath);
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
