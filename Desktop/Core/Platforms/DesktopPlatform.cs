using System.IO.Compression;
using System.Text.Json;
using Velopack;

namespace PolyModLauncher.Core;

public abstract class DesktopPlatform : IPlatform
{
    private const string VersionsManifestUrl = "https://polymod.dev/data/PolyMod/versions.json";
    private const string LauncherFeedUrl = "https://polymod.dev/data/PolyModLauncher";
    private const string DisabledSuffix = ".disabled";

    protected const string SteamLaunchUri = "steam://rungameid/874390";

    private static readonly HttpClient Http = new()
    {
        DefaultRequestHeaders = { { "User-Agent", "PolyModLauncher" } },
    };

    private UpdateInfo? _pendingUpdate;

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
        UpdateManager manager = new(LauncherFeedUrl);
        if (!manager.IsInstalled)
            return null;

        try
        {
            _pendingUpdate = await manager.CheckForUpdatesAsync();
        }
        catch (HttpRequestException exception)
        {
            Console.WriteLine($"[DesktopPlatform] No update feed at {LauncherFeedUrl}: {exception.Message}");
            return null;
        }

        return _pendingUpdate?.TargetFullRelease.Version.ToString();
    }

    public async Task ApplyUpdateAndRestartAsync()
    {
        if (_pendingUpdate is null)
            return;

        UpdateManager manager = new(LauncherFeedUrl);
        await manager.DownloadUpdatesAsync(_pendingUpdate);
        manager.ApplyUpdatesAndRestart(_pendingUpdate);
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

        return manifest
            .Select(pair => CreateVersion(pair.Key, pair.Value))
            .Where(version => version is not null
                && string.Equals(version.PolytopiaVersion, gameVersion, StringComparison.OrdinalIgnoreCase))
            .Select(version => version!)
            .OrderByDescending(version => version.Version, Comparer<string>.Create(CompareVersions))
            .ToList();
    }

    public async Task InstallAsync(string executablePath)
    {
        string gameFolder = ResolveGameFolder(executablePath)
            ?? throw new InvalidOperationException("Couldn't resolve the game folder from the selected executable.");

        PolyModVersion selectedVersion = await SelectVersionAsync(executablePath);

        byte[] bepInExBytes = await Http.GetByteArrayAsync(selectedVersion.BepinexZip);
        using (ZipArchive bepInExZip = new(new MemoryStream(bepInExBytes), ZipArchiveMode.Read))
            bepInExZip.ExtractToDirectory(gameFolder, overwriteFiles: true);

        await WritePluginAsync(gameFolder, selectedVersion);

        if (!string.IsNullOrWhiteSpace(selectedVersion.AdditionalZip))
        {
            byte[] additionalBytes = await Http.GetByteArrayAsync(selectedVersion.AdditionalZip);
            using ZipArchive additionalZip = new(new MemoryStream(additionalBytes), ZipArchiveMode.Read);
            additionalZip.ExtractToDirectory(gameFolder, overwriteFiles: true);
        }

        SetLoaderEnabled(executablePath, false);
    }

    public async Task InstallPluginOnlyAsync(string executablePath)
    {
        string gameFolder = ResolveGameFolder(executablePath)
            ?? throw new InvalidOperationException("Couldn't resolve the game folder from the selected executable.");

        PolyModVersion selectedVersion = await SelectVersionAsync(executablePath);
        await WritePluginAsync(gameFolder, selectedVersion);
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

    private static async Task WritePluginAsync(string gameFolder, PolyModVersion version)
    {
        string pluginsFolder = Path.Combine(gameFolder, "BepInEx", "plugins");
        Directory.CreateDirectory(pluginsFolder);

        byte[] polyModBytes = await Http.GetByteArrayAsync(version.PolymodDll);
        await File.WriteAllBytesAsync(Path.Combine(pluginsFolder, "PolyMod.dll"), polyModBytes);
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
        VersionManifestPlatform? platform = entry.Platforms.FirstOrDefault(candidate =>
            string.Equals(candidate.Type, ManifestPlatformKey, StringComparison.OrdinalIgnoreCase));

        if (platform is null
            || string.IsNullOrWhiteSpace(entry.PolytopiaVersion)
            || string.IsNullOrWhiteSpace(platform.BepinexZip)
            || string.IsNullOrWhiteSpace(platform.PolymodDll))
            return null;

        return new PolyModVersion(version, entry.PolytopiaVersion, platform.BepinexZip, platform.PolymodDll, platform.AdditionalZip);
    }

    private static int CompareVersions(string left, string right)
    {
        string[] leftParts = left.Split('-', 2);
        string[] rightParts = right.Split('-', 2);
        int[] leftNumbers = leftParts[0].Split('.').Select(ParseVersionPart).ToArray();
        int[] rightNumbers = rightParts[0].Split('.').Select(ParseVersionPart).ToArray();

        for (int index = 0; index < Math.Max(leftNumbers.Length, rightNumbers.Length); index++)
        {
            int leftNumber = index < leftNumbers.Length ? leftNumbers[index] : 0;
            int rightNumber = index < rightNumbers.Length ? rightNumbers[index] : 0;
            int comparison = leftNumber.CompareTo(rightNumber);
            if (comparison != 0)
                return comparison;
        }

        bool leftIsPrerelease = leftParts.Length > 1;
        bool rightIsPrerelease = rightParts.Length > 1;
        if (leftIsPrerelease != rightIsPrerelease)
            return leftIsPrerelease ? -1 : 1;

        return string.Compare(left, right, StringComparison.OrdinalIgnoreCase);
    }

    private static int ParseVersionPart(string value)
    {
        return int.TryParse(value, out int number) ? number : 0;
    }
}
