using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using PolyModLauncher.Views;

namespace PolyModLauncher.Core;

public abstract class DesktopPlatform : IPlatform
{
    private const string VersionsManifestUrl = "https://github.com/PolyModdingTeam/PolyMod/releases/latest/download/versions.json";
    private const string LauncherReleasesUrl = "https://github.com/PolyModdingTeam/PolyModLauncher/releases";
    private const string DisabledSuffix = ".disabled";
    private const string ReplacedSuffix = ".replaced";

    protected const string SteamLaunchUri = "steam://rungameid/874390";

    private static readonly HttpClient Http = new()
    {
        DefaultRequestHeaders = { { "User-Agent", "PolyModLauncher" } },
    };

    private static readonly HttpClient HttpWithoutRedirects = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        DefaultRequestHeaders = { { "User-Agent", "PolyModLauncher" } },
    };

    private static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(30);

    private static readonly HttpClient DownloadHttp = new()
    {
        Timeout = System.Threading.Timeout.InfiniteTimeSpan,
        DefaultRequestHeaders = { { "User-Agent", "PolyModLauncher" } },
    };

    private string? _pendingReleaseTag;

    protected abstract string ManifestPlatformKey { get; }
    protected abstract string LoaderFileName { get; }

    public abstract string ExecutableFilterName { get; }
    public abstract IReadOnlyList<string> ExecutableExtensions { get; }
    public abstract PlatformSubtype Subtype { get; }
    public abstract Task PlayAsync(string executablePath);

    public bool IsInstalled(string? executablePath)
    {
        string? gameFolder = ResolveGameFolder(executablePath);
        return gameFolder is not null
            && File.Exists(Path.Combine(gameFolder, "BepInEx", "plugins", "PolyMod.dll"));
    }

    public string? GetInstalledPolyModVersion(string? executablePath)
    {
        string? gameFolder = ResolveGameFolder(executablePath);
        if (gameFolder is null)
            return null;

        string pluginPath = Path.Combine(gameFolder, "BepInEx", "plugins", "PolyMod.dll");
        if (!File.Exists(pluginPath))
            return null;

        string? version = FileVersionInfo.GetVersionInfo(pluginPath).ProductVersion;
        if (string.IsNullOrWhiteSpace(version))
            return null;

        int buildInfoStart = version.IndexOf('+', StringComparison.Ordinal);
        return buildInfoStart < 0 ? version : version.Substring(0, buildInfoStart);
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

        byte[] zipBytes = await DownloadAsync($"{LauncherReleasesUrl}/download/{_pendingReleaseTag}/{assetName}", assetName, new Progress<InstallProgress>());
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
        Dictionary<string, VersionManifestEntry> manifest = await GetManifestAsync();

        List<PolyModVersion> versions = manifest
            .Select(pair => CreateVersion(pair.Key, pair.Value))
            .Where(version => version is not null)
            .Select(version => version!)
            .ToList();

        string? targetGameVersion = FindTargetGameVersion(versions, gameVersion);
        if (targetGameVersion is null)
            return new List<PolyModVersion>();

        return versions
            .Where(version => version.PolytopiaVersion == targetGameVersion)
            .OrderByDescending(version => version.Version, Comparer<string>.Create(VersionComparer.Compare))
            .ToList();
    }

    private static string? FindTargetGameVersion(List<PolyModVersion> versions, string gameVersion)
    {
        string? closestLowerVersion = null;

        foreach (PolyModVersion version in versions)
        {
            int comparison = VersionComparer.Compare(version.PolytopiaVersion, gameVersion);
            if (comparison == 0)
                return version.PolytopiaVersion;

            if (comparison > 0)
                continue;

            if (closestLowerVersion is null || VersionComparer.Compare(version.PolytopiaVersion, closestLowerVersion) > 0)
                closestLowerVersion = version.PolytopiaVersion;
        }

        return closestLowerVersion;
    }

    public async Task InstallAsync(string executablePath, IProgress<InstallProgress> progress)
    {
        string gameFolder = ResolveGameFolder(executablePath)
            ?? throw new InvalidOperationException("Couldn't resolve the game folder from the selected executable.");

        progress.Report(new InstallProgress(Localization.Get("install.preparing"), null));
        PolyModVersion selectedVersion = await SelectVersionAsync(executablePath);

        byte[] bepInExBytes = await DownloadAsync(selectedVersion.BepinexZip, "BepInEx", progress);
        await Task.Run(() => ExtractZip(bepInExBytes, gameFolder, "BepInEx", progress));

        await WritePluginAsync(gameFolder, selectedVersion, progress);

        if (!string.IsNullOrWhiteSpace(selectedVersion.AdditionalZip))
        {
            string name = Localization.Get("install.additionalFiles");
            byte[] additionalBytes = await DownloadAsync(selectedVersion.AdditionalZip, name, progress);
            await Task.Run(() => ExtractZip(additionalBytes, gameFolder, name, progress));
        }

        SetLoaderEnabled(executablePath, false);
    }

    public async Task InstallPluginOnlyAsync(string executablePath, IProgress<InstallProgress> progress)
    {
        string gameFolder = ResolveGameFolder(executablePath)
            ?? throw new InvalidOperationException("Couldn't resolve the game folder from the selected executable.");

        progress.Report(new InstallProgress(Localization.Get("install.preparing"), null));
        PolyModVersion selectedVersion = await SelectVersionAsync(executablePath);
        await WritePluginAsync(gameFolder, selectedVersion, progress);
        SetLoaderEnabled(executablePath, false);
    }

    public Task UninstallPluginOnlyAsync(string executablePath)
    {
        string gameFolder = ResolveGameFolder(executablePath)
            ?? throw new InvalidOperationException("Couldn't resolve the game folder from the selected executable.");

        File.Delete(Path.Combine(gameFolder, "BepInEx", "plugins", "PolyMod.dll"));
        return Task.CompletedTask;
    }

    private async Task<PolyModVersion> SelectVersionAsync(string executablePath)
    {
        IReadOnlyList<PolyModVersion> compatibleVersions = await GetCompatibleVersionsAsync(executablePath);
        PolyModVersion selectedVersion = compatibleVersions.FirstOrDefault(version =>
            string.Equals(version.Version, Settings.SelectedPolyModVersion, StringComparison.OrdinalIgnoreCase))
            ?? (compatibleVersions.Count > 0 ? compatibleVersions[0] : null)
            ?? throw new InvalidOperationException("No compatible PolyMod version was found for this copy of Polytopia.");

        Settings.SelectedPolyModVersion = selectedVersion.Version;
        return selectedVersion;
    }

    private static async Task WritePluginAsync(string gameFolder, PolyModVersion version, IProgress<InstallProgress> progress)
    {
        byte[] polyModBytes = await DownloadAsync(version.PolymodDll, "PolyMod.dll", progress);

        string pluginsFolder = Path.Combine(gameFolder, "BepInEx", "plugins");
        Directory.CreateDirectory(pluginsFolder);
        await File.WriteAllBytesAsync(Path.Combine(pluginsFolder, "PolyMod.dll"), polyModBytes);
    }

    private static async Task<byte[]> DownloadAsync(string url, string name, IProgress<InstallProgress> progress)
    {
        progress.Report(new InstallProgress(Localization.Get("install.connecting", name), null));

        using HttpResponseMessage response = await GetResponseAsync(url);
        response.EnsureSuccessStatusCode();

        long? totalBytes = response.Content.Headers.ContentLength;
        using Stream stream = await response.Content.ReadAsStreamAsync();
        using MemoryStream result = new();
        byte[] buffer = new byte[81920];

        while (true)
        {
            int read = await ReadChunkAsync(stream, buffer);
            if (read == 0)
                break;

            result.Write(buffer, 0, read);
            progress.Report(CreateDownloadProgress(name, result.Length, totalBytes));
        }

        return result.ToArray();
    }

    private static InstallProgress CreateDownloadProgress(string name, long readBytes, long? totalBytes)
    {
        if (totalBytes is null || totalBytes <= 0)
            return new InstallProgress(Localization.Get("install.downloadingUnknownSize", name, ViewsHelper.FormatFileSize(readBytes)), null);

        string message = Localization.Get("install.downloading", name, ViewsHelper.FormatFileSize(readBytes), ViewsHelper.FormatFileSize(totalBytes.Value));
        return new InstallProgress(message, (double)readBytes / totalBytes.Value);
    }

    private static async Task<HttpResponseMessage> GetResponseAsync(string url)
    {
        using CancellationTokenSource timeout = new(StallTimeout);
        try
        {
            return await DownloadHttp.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        }
        catch (OperationCanceledException)
        {
            throw new TimeoutException(Localization.Get("install.stalled"));
        }
    }

    private static async Task<int> ReadChunkAsync(Stream stream, byte[] buffer)
    {
        using CancellationTokenSource timeout = new(StallTimeout);
        try
        {
            return await stream.ReadAsync(buffer, timeout.Token);
        }
        catch (OperationCanceledException)
        {
            throw new TimeoutException(Localization.Get("install.stalled"));
        }
    }

    private static void ExtractZip(byte[] zipBytes, string folder, string name, IProgress<InstallProgress> progress)
    {
        string fullFolder = Path.GetFullPath(folder);
        using ZipArchive zip = new(new MemoryStream(zipBytes), ZipArchiveMode.Read);
        int total = zip.Entries.Count;
        int done = 0;

        foreach (ZipArchiveEntry entry in zip.Entries)
        {
            string targetPath = Path.GetFullPath(Path.Combine(fullFolder, entry.FullName));
            if (!targetPath.StartsWith(fullFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"The archive contains an unsafe path: {entry.FullName}");

            if (string.IsNullOrEmpty(entry.Name))
            {
                Directory.CreateDirectory(targetPath);
            }
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
                entry.ExtractToFile(targetPath, overwrite: true);
            }

            done++;
            progress.Report(new InstallProgress(Localization.Get("install.extracting", name, done, total), (double)done / total));
        }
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

    protected static string? ResolveGameFolder(string? executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath) || !File.Exists(executablePath))
            return null;

        string? folder = Path.GetDirectoryName(executablePath);
        if (folder is null || !Directory.Exists(Path.Combine(folder, "Polytopia_Data")))
            return null;

        return folder;
    }

    private static async Task<Dictionary<string, VersionManifestEntry>> GetManifestAsync()
    {
        string json = await Http.GetStringAsync(VersionsManifestUrl);
        return JsonSerializer.Deserialize<Dictionary<string, VersionManifestEntry>>(json)
            ?? throw new InvalidOperationException("Failed to parse the PolyMod versions manifest.");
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

    private PolyModVersion? CreateVersion(string version, VersionManifestEntry entry)
    {
        List<VersionManifestPlatform> platforms = entry.Platforms
            .Where(candidate => string.Equals(candidate.Type, ManifestPlatformKey, StringComparison.OrdinalIgnoreCase))
            .ToList();

        VersionManifestPlatform? platform = platforms.FirstOrDefault(candidate =>
                string.Equals(candidate.Subtype, Subtype.ToString(), StringComparison.OrdinalIgnoreCase))
            ?? platforms.FirstOrDefault(candidate => string.IsNullOrWhiteSpace(candidate.Subtype));

        if (platform is null
            || string.IsNullOrWhiteSpace(entry.PolytopiaVersion)
            || string.IsNullOrWhiteSpace(platform.BepinexZip)
            || string.IsNullOrWhiteSpace(platform.PolymodDll))
            return null;

        return new PolyModVersion(version, entry.PolytopiaVersion, platform.BepinexZip, platform.PolymodDll, platform.AdditionalZip);
    }
}
