using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;

namespace PolyModLauncher.Core;

public sealed class WindowsPlatform : IPlatform, IVersionProvider
// make autoupdate of polymod, mods installing, etc....
{
    private static readonly HttpClient Http = new()
    {
        DefaultRequestHeaders = { { "User-Agent", "PolyModLauncher" } },
    };

    public PlatformSubtype Subtype => DetectSubtype(Settings.ExecutablePath);
    public string ExecutableFilterName => "Executable";
    public IReadOnlyList<string> ExecutableExtensions => new[] { "exe" };

    public bool IsInstalled(string? executablePath)
    {
        string? gamePath = ResolveGameFolder(executablePath);
        if (gamePath is null) return false;

        bool polymodExists = File.Exists(Path.Combine(gamePath, "BepInEx", "plugins", "PolyMod.dll"));
        Console.WriteLine($"[Platform] Does PolyMod.dll exist? {polymodExists}");
        return polymodExists;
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
        string gamePath = ResolveGameFolder(executablePath)
            ?? throw new InvalidOperationException("Couldn't resolve the game folder from the selected executable.");

        Dictionary<string, VersionManifestEntry> manifest = await GetManifestAsync();
        string gameVersion = await ReadGameVersionAsync(executablePath);
        List<PolyModVersion> compatibleVersions = manifest
            .Select(pair => CreateVersion(pair.Key, pair.Value))
            .Where(version => version is not null
                && string.Equals(version.PolytopiaVersion, gameVersion, StringComparison.OrdinalIgnoreCase))
            .Select(version => version!)
            .OrderByDescending(version => version.Version, Comparer<string>.Create(CompareVersions))
            .ToList();

        PolyModVersion selectedVersion = compatibleVersions.FirstOrDefault(version =>
            string.Equals(version.Version, Settings.SelectedPolyModVersion, StringComparison.OrdinalIgnoreCase))
            ?? compatibleVersions.FirstOrDefault()
            ?? throw new InvalidOperationException($"No compatible PolyMod version was found for Polytopia {gameVersion}.");

        Settings.SelectedPolyModVersion = selectedVersion.Version;

        byte[] bepInExBytes = await Http.GetByteArrayAsync(selectedVersion.BepinexZip);

        using (ZipArchive zip = new(new MemoryStream(bepInExBytes), ZipArchiveMode.Read))
            zip.ExtractToDirectory(gamePath, overwriteFiles: true);

        string pluginsDir = Path.Combine(gamePath, "BepInEx", "plugins");
        Directory.CreateDirectory(pluginsDir);

        byte[] dllBytes = await Http.GetByteArrayAsync(selectedVersion.PolymodDll);
        await File.WriteAllBytesAsync(Path.Combine(pluginsDir, "PolyMod.dll"), dllBytes);

        if (!string.IsNullOrWhiteSpace(selectedVersion.AdditionalZip))
        {
            byte[] additionalBytes = await Http.GetByteArrayAsync(selectedVersion.AdditionalZip);
            using ZipArchive additionalZip = new(new MemoryStream(additionalBytes), ZipArchiveMode.Read);
            additionalZip.ExtractToDirectory(gamePath, overwriteFiles: true);
        }
    }

    public Task UninstallAsync(string executablePath)
    {
        string gamePath = ResolveGameFolder(executablePath)
            ?? throw new InvalidOperationException("Couldn't resolve the game folder from the selected executable.");

        string[] directories = { "BepInEx", "dotnet" };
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

        foreach (string directory in directories)
        {
            string directoryPath = Path.Combine(gamePath, directory);
            if (Directory.Exists(directoryPath))
                Directory.Delete(directoryPath, recursive: true);
        }

        foreach (string file in files)
            File.Delete(Path.Combine(gamePath, file));

        return Task.CompletedTask;
    }

    private const string VersionsManifestUrl = "https://polymod.dev/data/PolyMod/versions.json";
    private const int SteamAppId = 874390;
    private const string EpicAppId = "c28a4972ae574f27af0304e6ac625009%3A8325b3ee3dfa48feb553fbe3175d3971%3A3ce838d7a25c49368a22918b56e88f2a";
    private string SteamLaunchUri = $"steam://rungameid/{SteamAppId}";
    private string EpicLaunchUri = $"com.epicgames.launcher://apps/{EpicAppId}?action=launch&silent=true";

    public Task PlayAsync(string executablePath)
    {
        App.LaunchPipeServer.SetPayload(disabled: Settings.IsPolyModDisabled, token: App.Session.AccessToken ?? "");
        if (Settings.UseStoreLaunch)
        {
            string launchUri = Subtype == PlatformSubtype.Epic
                ? EpicLaunchUri
                : SteamLaunchUri;

            Process.Start(new ProcessStartInfo(launchUri)
            {
                UseShellExecute = true,
            });
            return Task.CompletedTask;
        }

        ProcessStartInfo startInfo = new(executablePath)
        {
            UseShellExecute = true,
        };

        Process.Start(startInfo);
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

    private static PolyModVersion? CreateVersion(string version, VersionManifestEntry entry)
    {
        VersionManifestPlatform? platform = entry.Platforms.FirstOrDefault(platform =>
            string.Equals(platform.Type, "win", StringComparison.OrdinalIgnoreCase));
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

    private static string? ResolveGameFolder(string? executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath) || !File.Exists(executablePath))
            return null;

        string? folder = Path.GetDirectoryName(executablePath);
        if (folder is null || !Directory.Exists(Path.Combine(folder, "Polytopia_Data")))
            return null;

        return folder;
    }
}