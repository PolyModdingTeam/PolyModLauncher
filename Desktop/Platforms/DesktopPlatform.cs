using System.Diagnostics;
using PolyModLauncher.Core;
using PolyModLauncher.Game;
using PolyModLauncher.Installation;
using PolyModLauncher.PolyMod;
using PolyModLauncher.Updates;

namespace PolyModLauncher.Platforms;

public abstract class DesktopPlatform : IPlatform
{
    private const string DisabledSuffix = ".disabled";
    private const string ManifestPlatformKey = "win";
    private const string LoaderFileName = "winhttp.dll";

    protected const string SteamLaunchUri = "steam://rungameid/874390";

    public abstract IReadOnlyList<string> ExecutableExtensions { get; }
    public abstract Task StartGameAsync(string executablePath);

    public string ExecutableFilterName
    {
        get { return "Executable"; }
    }

    public GameStore Store
    {
        get { return DetectStore(Settings.ExecutablePath); }
    }

    public bool IsMobile
    {
        get { return false; }
    }

    public bool CanPickGame
    {
        get { return true; }
    }

    public bool HasStoreLaunch
    {
        get { return true; }
    }

    public bool CanUpdateItself
    {
        get { return true; }
    }

    public IReadOnlyList<InstalledGame> FindGames()
    {
        return Array.Empty<InstalledGame>();
    }

    public virtual string? FindGame()
    {
        return Settings.ExecutablePath;
    }

    public virtual bool NeedsWindowsVersion(string? executablePath)
    {
        return false;
    }

    public virtual Task SwitchToWindowsVersionAsync(string executablePath, IProgress<InstallProgress> progress)
    {
        return Task.CompletedTask;
    }

    public virtual string GetUserFolder(string? executablePath)
    {
        return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    }

    protected virtual Task PrepareInstallAsync(IProgress<InstallProgress> progress)
    {
        return Task.CompletedTask;
    }

    public string? GetGameFolder(string? executablePath)
    {
        return Path.GetDirectoryName(executablePath);
    }

    public bool IsGameRunning(string? executablePath)
    {
        return GameProcess.IsRunning(executablePath);
    }

    public Task StopGameAsync(string? executablePath)
    {
        GameProcess.Stop(executablePath);
        return Task.CompletedTask;
    }

    public void OpenUrl(string url)
    {
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }

    public bool IsPolyModInstalled(string? executablePath)
    {
        return PolyModPlugin.IsInstalled(ResolveGameFolder(executablePath));
    }

    public string? GetInstalledPolyModVersion(string? executablePath)
    {
        return PolyModPlugin.GetInstalledVersion(ResolveGameFolder(executablePath));
    }

    public bool IsLoaderEnabled(string? executablePath)
    {
        string? gameFolder = ResolveGameFolder(executablePath);
        return gameFolder is not null && File.Exists(Path.Combine(gameFolder, LoaderFileName));
    }

    public void SetLoaderEnabled(string? executablePath, bool enabled)
    {
        string? gameFolder = ResolveGameFolder(executablePath);
        if (gameFolder is null)
            return;

        string activePath = Path.Combine(gameFolder, LoaderFileName);
        string disabledPath = activePath + DisabledSuffix;

        if (enabled)
        {
            if (File.Exists(activePath) || !File.Exists(disabledPath))
                return;

            File.Move(disabledPath, activePath);
            return;
        }

        if (!File.Exists(activePath))
            return;

        if (File.Exists(disabledPath))
            File.Delete(disabledPath);

        File.Move(activePath, disabledPath);
    }

    public Task<string?> FindLauncherUpdateAsync()
    {
        return LauncherUpdater.FindNewVersionAsync();
    }

    public Task InstallLauncherUpdateAsync()
    {
        return LauncherUpdater.InstallAndRestartAsync();
    }

    public async Task<string?> GetGameVersionAsync(string executablePath)
    {
        try
        {
            return await ReadGameVersionAsync(executablePath);
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException)
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<PolyModVersion>> GetCompatibleVersionsAsync(string executablePath)
    {
        string gameVersion = await ReadGameVersionAsync(executablePath);
        return await PolyModVersions.GetCompatibleVersionsAsync(gameVersion, ManifestPlatformKey, Store, true);
    }

    public async Task InstallPolyModAsync(string executablePath, IProgress<InstallProgress> progress)
    {
        string gameFolder = ResolveGameFolder(executablePath)
            ?? throw new InvalidOperationException("Couldn't resolve the game folder from the selected executable.");

        progress.Report(new InstallProgress(Localization.Get("install.preparing"), null));
        PolyModVersion selectedVersion = PolyModVersions.SelectVersion(await GetCompatibleVersionsAsync(executablePath));

        await PrepareInstallAsync(progress);

        byte[] bepInExBytes = await FileDownloader.DownloadAsync(selectedVersion.BepinexZip, "BepInEx", progress);
        await ZipExtractor.ExtractAsync(bepInExBytes, gameFolder, "BepInEx", progress);

        await PolyModPlugin.InstallAsync(gameFolder, selectedVersion, progress);
        await PolyModPlugin.InstallAdditionalFilesAsync(gameFolder, selectedVersion, progress);

        SetLoaderEnabled(executablePath, false);
    }

    public async Task InstallPluginOnlyAsync(string executablePath, IProgress<InstallProgress> progress)
    {
        string gameFolder = ResolveGameFolder(executablePath)
            ?? throw new InvalidOperationException("Couldn't resolve the game folder from the selected executable.");

        progress.Report(new InstallProgress(Localization.Get("install.preparing"), null));
        PolyModVersion selectedVersion = PolyModVersions.SelectVersion(await GetCompatibleVersionsAsync(executablePath));
        await PolyModPlugin.InstallAsync(gameFolder, selectedVersion, progress);
        SetLoaderEnabled(executablePath, false);
    }

    public Task UninstallPluginOnlyAsync(string executablePath)
    {
        string gameFolder = ResolveGameFolder(executablePath)
            ?? throw new InvalidOperationException("Couldn't resolve the game folder from the selected executable.");

        PolyModPlugin.Remove(gameFolder);
        return Task.CompletedTask;
    }

    public Task UninstallPolyModAsync(string executablePath)
    {
        string gameFolder = ResolveGameFolder(executablePath)
            ?? throw new InvalidOperationException("Couldn't resolve the game folder from the selected executable.");

        string[] folders = { "BepInEx", "dotnet" };
        string[] files =
        {
            ".doorstop_version",
            "changelog.txt",
            "doorstop_config.ini",
            "winhttp.dll",
            "libdoorstop.so",
            "libdoorstop.dylib",
            "run_bepinex.sh",
        };

        foreach (string folder in folders)
        {
            string folderPath = Path.Combine(gameFolder, folder);
            if (Directory.Exists(folderPath))
                Directory.Delete(folderPath, recursive: true);
        }

        foreach (string file in files)
        {
            File.Delete(Path.Combine(gameFolder, file));
            File.Delete(Path.Combine(gameFolder, file + DisabledSuffix));
        }

        return Task.CompletedTask;
    }

    private static GameStore DetectStore(string? executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath))
            return GameStore.Steam;

        string? gameFolder = Path.GetDirectoryName(executablePath);
        return gameFolder is not null && File.Exists(Path.Combine(gameFolder, "EOSBootstrapper.exe"))
            ? GameStore.Epic
            : GameStore.Steam;
    }

    private static string? ResolveGameFolder(string? executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath) || !File.Exists(executablePath))
            return null;

        string? folder = Path.GetDirectoryName(executablePath);
        if (folder is null || !Directory.Exists(Path.Combine(folder, "Polytopia_Data")))
            return null;

        return folder;
    }

    private static async Task<string> ReadGameVersionAsync(string executablePath)
    {
        string gameFolder = ResolveGameFolder(executablePath)
            ?? throw new InvalidOperationException("Couldn't resolve the selected game folder.");

        string versionPath = Path.Combine(gameFolder, "version.txt");
        if (!File.Exists(versionPath))
            throw new FileNotFoundException("The selected game folder does not contain version.txt.", versionPath);

        string version = (await File.ReadAllTextAsync(versionPath)).Trim();
        if (string.IsNullOrWhiteSpace(version))
            throw new InvalidOperationException("version.txt is empty.");

        return version;
    }
}
