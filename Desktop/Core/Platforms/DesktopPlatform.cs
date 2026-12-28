using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;

namespace PolyModLauncher.Core;

public abstract class DesktopPlatform : IPlatform
{
    private const string LauncherReleasesUrl = "https://github.com/PolyModdingTeam/PolyModLauncher/releases";
    private const string DisabledSuffix = ".disabled";
    private const string ReplacedSuffix = ".replaced";
    private const string ManifestPlatformKey = "win";
    private const string LoaderFileName = "winhttp.dll";

    protected const string SteamLaunchUri = "steam://rungameid/874390";

    private static readonly HttpClient HttpWithoutRedirects = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        DefaultRequestHeaders = { { "User-Agent", "PolyModLauncher" } },
    };

    private string? _pendingReleaseTag;

    public abstract IReadOnlyList<string> ExecutableExtensions { get; }
    public abstract Task PlayAsync(string executablePath);

    public string ExecutableFilterName
    {
        get { return "Executable"; }
    }

    public PlatformSubtype Subtype
    {
        get { return DetectSubtype(Settings.ExecutablePath); }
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

    public bool IsInstalled(string? executablePath)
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

    public async Task<string?> FindNewVersionAsync()
    {
        string? releaseTag;
        try
        {
            releaseTag = await GetLatestReleaseTagAsync();
        }
        catch (HttpRequestException exception)
        {
            Console.WriteLine($"[DesktopPlatform] Couldn't reach {LauncherReleasesUrl}: {exception.Message}");
            return null;
        }

        if (releaseTag is null)
            return null;

        string releaseVersion = releaseTag.TrimStart('v', 'V');
        if (VersionComparer.Compare(releaseVersion, App.LauncherVersion) <= 0)
            return null;

        _pendingReleaseTag = releaseTag;
        return releaseVersion;
    }

    public async Task ApplyUpdateAndRestartAsync()
    {
        if (_pendingReleaseTag is null)
            return;

        string executablePath = Environment.ProcessPath
            ?? throw new InvalidOperationException("Couldn't find the launcher executable.");
        string installFolder = AppContext.BaseDirectory;
        string assetName = $"PolyModLauncher-{RuntimeInformation.RuntimeIdentifier}.zip";

        byte[] zipBytes = await FileDownloader.DownloadAsync($"{LauncherReleasesUrl}/download/{_pendingReleaseTag}/{assetName}", assetName, new Progress<InstallProgress>());
        using (ZipArchive zip = new(new MemoryStream(zipBytes), ZipArchiveMode.Read))
            ReplaceInstalledFiles(zip, installFolder);

        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(executablePath, File.GetUnixFileMode(executablePath) | UnixFileMode.UserExecute);

        Process.Start(new ProcessStartInfo(executablePath) { UseShellExecute = false, WorkingDirectory = installFolder });

        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.TryShutdown();
    }

    public static void DeleteReplacedFiles()
    {
        EnumerationOptions options = new() { RecurseSubdirectories = true, IgnoreInaccessible = true };
        foreach (string path in Directory.EnumerateFiles(AppContext.BaseDirectory, "*" + ReplacedSuffix, options))
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Console.WriteLine($"[DesktopPlatform] Couldn't delete {path}: {exception.Message}");
            }
        }
    }

    private static async Task<string?> GetLatestReleaseTagAsync()
    {
        using HttpResponseMessage response = await HttpWithoutRedirects.GetAsync($"{LauncherReleasesUrl}/latest");
        if (response.StatusCode != HttpStatusCode.Found && response.StatusCode != HttpStatusCode.MovedPermanently)
            return null;

        string? location = response.Headers.Location?.ToString();
        if (location is null || !location.Contains("/releases/tag/", StringComparison.Ordinal))
            return null;

        return Uri.UnescapeDataString(location.Substring(location.LastIndexOf('/') + 1));
    }

    private static void ReplaceInstalledFiles(ZipArchive zip, string installFolder)
    {
        string fullInstallFolder = Path.GetFullPath(installFolder);
        List<string> replacedFiles = new();
        List<string> writtenFiles = new();

        try
        {
            foreach (ZipArchiveEntry entry in zip.Entries)
            {
                if (string.IsNullOrEmpty(entry.Name))
                    continue;

                string targetPath = Path.GetFullPath(Path.Combine(fullInstallFolder, entry.FullName));
                if (!targetPath.StartsWith(fullInstallFolder, StringComparison.OrdinalIgnoreCase))
                    continue;

                Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);

                if (File.Exists(targetPath))
                {
                    string replacedPath = targetPath + ReplacedSuffix;
                    File.Delete(replacedPath);
                    File.Move(targetPath, replacedPath);
                    replacedFiles.Add(targetPath);
                }

                writtenFiles.Add(targetPath);
                entry.ExtractToFile(targetPath);
            }
        }
        catch
        {
            foreach (string writtenPath in writtenFiles)
                File.Delete(writtenPath);

            foreach (string replacedPath in replacedFiles)
                File.Move(replacedPath + ReplacedSuffix, replacedPath);

            throw;
        }
    }

    public async Task<string?> GetInstalledGameVersionAsync(string executablePath)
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
        return await VersionManifest.GetCompatibleVersionsAsync(gameVersion, ManifestPlatformKey, Subtype, true);
    }

    public async Task InstallAsync(string executablePath, IProgress<InstallProgress> progress)
    {
        string gameFolder = ResolveGameFolder(executablePath)
            ?? throw new InvalidOperationException("Couldn't resolve the game folder from the selected executable.");

        progress.Report(new InstallProgress(Localization.Get("install.preparing"), null));
        PolyModVersion selectedVersion = VersionManifest.SelectVersion(await GetCompatibleVersionsAsync(executablePath));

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
        PolyModVersion selectedVersion = VersionManifest.SelectVersion(await GetCompatibleVersionsAsync(executablePath));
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

    public Task UninstallAsync(string executablePath)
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

    private static PlatformSubtype DetectSubtype(string? executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath))
            return PlatformSubtype.Steam;

        string? gameFolder = Path.GetDirectoryName(executablePath);
        return gameFolder is not null && File.Exists(Path.Combine(gameFolder, "EOSBootstrapper.exe"))
            ? PlatformSubtype.Epic
            : PlatformSubtype.Steam;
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
