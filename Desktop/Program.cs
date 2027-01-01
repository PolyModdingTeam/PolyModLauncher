using Avalonia;
using PolyModLauncher.Core;
using PolyModLauncher.Mods;
using PolyModLauncher.Platforms;
using PolyModLauncher.Updates;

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

            LauncherUpdater.DeleteReplacedFiles();
            Platform.Configure(CreatePlatform());
            if (OperatingSystem.IsWindows())
                ModFileType.Register();

            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception exception)
        {
            LogCrash(exception);
            throw;
        }
    }

    private static DesktopPlatform CreatePlatform()
    {
        if (OperatingSystem.IsWindows())
            return new WindowsPlatform();
        if (OperatingSystem.IsLinux())
            return new LinuxPlatform();

        throw new PlatformNotSupportedException("Only Windows and Linux desktop hosts are supported.");
    }

    private static bool IsHandledByRunningLauncher(string? modPath)
    {
        if (modPath is not null && ModFilePipe.TrySend(modPath))
            return true;

        bool isFirstLauncher = ModFilePipe.TryListen();
        return !isFirstLauncher && modPath is not null && ModFilePipe.TrySend(modPath);
    }

    private static void LogCrash(Exception? exception)
    {
        if (exception is null) return;

        try
        {
            Directory.CreateDirectory(LauncherFolders.Data);
            string crashLogPath = Path.Combine(LauncherFolders.Data, "crash.log");
            File.AppendAllText(crashLogPath, $"{DateTime.Now:u}{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}");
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
