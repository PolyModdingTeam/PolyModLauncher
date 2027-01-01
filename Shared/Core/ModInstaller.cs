using System.IO.Compression;
using System.Text.Json;
using PolyModLauncher.Net;

namespace PolyModLauncher.Core;

public sealed record ModInstallResult(List<string> Installed, List<string> Missing);

public static class ModInstaller
{
    private static readonly HashSet<string> BuiltInModIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "polytopia",
    };

    public static async Task<ModInstallResult> InstallAsync(string? executablePath, string modId, byte[] archiveBytes)
    {
        ModInstallResult result = new(new List<string>(), new List<string>());
        HashSet<string> visited = new(StringComparer.OrdinalIgnoreCase);

        await InstallWithDependenciesAsync(executablePath, modId, archiveBytes, visited, result);
        return result;
    }

    public static async Task<ModInstallResult> DownloadAndInstallAsync(string? executablePath, string modId, string version)
    {
        byte[] archiveBytes = await BackendApi.DownloadModAsync(App.Backend, modId, version);
        return await InstallAsync(executablePath, modId, archiveBytes);
    }

    public static string? DescribeDependencies(string modName, ModInstallResult result)
    {
        if (result.Missing.Count > 0)
            return Localization.Get("mods.dependenciesMissing", modName, string.Join(", ", result.Missing));

        if (result.Installed.Count > 1)
            return Localization.Get("mods.installedWithDependencies", modName, result.Installed.Count - 1);

        return null;
    }

    private static async Task<byte[]> DownloadDependencyAsync(string modId)
    {
        Mod? mod = await BackendApi.GetModAsync(App.Backend, modId);
        string? gameVersion = await ModCompatibility.ReadGameVersionAsync();
        ModFileVersion? version = mod is null ? null : ModCompatibility.FindBestVersion(mod, gameVersion);
        return await BackendApi.DownloadModAsync(App.Backend, modId, version?.Version);
    }

    private static async Task InstallWithDependenciesAsync(
        string? executablePath, string modId, byte[] archiveBytes, HashSet<string> visited, ModInstallResult result)
    {
        if (!visited.Add(modId))
            return;

        await InstalledMods.InstallAsync(executablePath, modId, archiveBytes);
        result.Installed.Add(modId);

        foreach (string dependencyId in ReadRequiredDependencies(archiveBytes))
        {
            if (visited.Contains(dependencyId))
                continue;

            if (await IsInstalledAsync(executablePath, dependencyId))
            {
                visited.Add(dependencyId);
                continue;
            }

            try
            {
                byte[] dependencyBytes = await DownloadDependencyAsync(dependencyId);
                await InstallWithDependenciesAsync(executablePath, dependencyId, dependencyBytes, visited, result);
            }
            catch (Exception exception)
            {
                Console.WriteLine($"[ModInstaller] Couldn't install dependency '{dependencyId}': {exception.Message}");
                visited.Add(dependencyId);
                result.Missing.Add(dependencyId);
            }
        }
    }

    private static async Task<bool> IsInstalledAsync(string? executablePath, string modId)
    {
        List<InstalledArchive> installed = await InstalledMods.ReadAsync(executablePath);
        return installed.Any(archive => archive.Id.Equals(modId, StringComparison.OrdinalIgnoreCase));
    }

    public static List<string> ReadRequiredDependencies(JsonElement manifestRoot)
    {
        List<string> dependencyIds = new();

        if (!manifestRoot.TryGetProperty("dependencies", out JsonElement dependencies)
            || dependencies.ValueKind != JsonValueKind.Array)
            return dependencyIds;

        foreach (JsonElement dependency in dependencies.EnumerateArray())
        {
            if (dependency.ValueKind != JsonValueKind.Object
                || !dependency.TryGetProperty("id", out JsonElement idElement)
                || idElement.ValueKind != JsonValueKind.String)
                continue;

            bool required = !dependency.TryGetProperty("required", out JsonElement requiredElement)
                || requiredElement.ValueKind != JsonValueKind.False;

            string? id = idElement.GetString();
            if (required && !string.IsNullOrWhiteSpace(id) && !BuiltInModIds.Contains(id))
                dependencyIds.Add(id);
        }

        return dependencyIds;
    }

    private static List<string> ReadRequiredDependencies(byte[] archiveBytes)
    {
        try
        {
            using MemoryStream stream = new(archiveBytes);
            using ZipArchive archive = new(stream, ZipArchiveMode.Read);

            ZipArchiveEntry? manifestEntry = archive.GetEntry("manifest.json");
            if (manifestEntry is null)
                return new List<string>();

            using Stream manifestStream = manifestEntry.Open();
            using JsonDocument manifest = JsonDocument.Parse(manifestStream);
            return ReadRequiredDependencies(manifest.RootElement);
        }
        catch (Exception exception) when (exception is InvalidDataException or JsonException)
        {
            Console.WriteLine($"[ModInstaller] Couldn't read the mod manifest: {exception.Message}");
            return new List<string>();
        }
    }
}
