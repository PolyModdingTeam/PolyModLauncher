using PolyModLauncher.Core;
using PolyModLauncher.Installation;
using PolyModLauncher.Platforms;

namespace PolyModLauncher.PolyMod;

public static class PolyModInstaller
{
    private const string InstallId = "polymod-loader";

    private static InstallProgress? _status;

    public static event Action? StatusChanged;

    public static string? Error { get; private set; }
    public static string? UpdatingToVersion { get; private set; }
    public static bool SwitchedToWindowsVersion { get; private set; }

    public static bool IsRunning
    {
        get
        {
            return InstallTracker.IsRunning(InstallId);
        }
    }

    public static InstallProgress? Status
    {
        get
        {
            return IsRunning ? _status : null;
        }
    }

    public static Task InstallAsync(string executablePath)
    {
        return RunInstallAsync(async progress =>
        {
            if (Settings.DeveloperMode)
                await Platform.Current.InstallPluginOnlyAsync(executablePath, progress);
            else
                await Platform.Current.InstallPolyModAsync(executablePath, progress);
        });
    }

    public static async Task UpdateAsync(string executablePath, PolyModVersion version)
    {
        Settings.SelectedPolyModVersion = version.Version;
        UpdatingToVersion = version.Version;

        try
        {
            await InstallAsync(executablePath);
        }
        finally
        {
            UpdatingToVersion = null;
        }
    }

    public static Task SwitchToWindowsVersionAsync(string executablePath)
    {
        return RunInstallAsync(async progress =>
        {
            await Platform.Current.SwitchToWindowsVersionAsync(executablePath, progress);
            SwitchedToWindowsVersion = true;
        });
    }

    public static async Task UninstallAsync(string executablePath)
    {
        Error = null;

        await InstallTracker.RunAsync(InstallId, async () =>
        {
            try
            {
                if (Settings.DeveloperMode)
                    await Platform.Current.UninstallPluginOnlyAsync(executablePath);
                else
                    await Platform.Current.UninstallPolyModAsync(executablePath);
            }
            catch (Exception exception)
            {
                Console.WriteLine($"[PolyModInstaller] Uninstall failed: {exception.Message}");
                Error = Localization.Get("home.uninstallFailed", exception.Message);
            }
        });
    }

    private static async Task RunInstallAsync(Func<IProgress<InstallProgress>, Task> install)
    {
        Error = null;
        _status = null;

        Progress<InstallProgress> progress = new(status =>
        {
            if (!IsRunning)
                return;

            _status = status;
            StatusChanged?.Invoke();
        });

        await InstallTracker.RunAsync(InstallId, async () =>
        {
            try
            {
                await install(progress);
            }
            catch (Exception exception)
            {
                Console.WriteLine($"[PolyModInstaller] Install failed: {exception.Message}");
                Error = Localization.Get("home.installFailed", exception.Message);
            }
            finally
            {
                _status = null;
            }
        });
    }
}
