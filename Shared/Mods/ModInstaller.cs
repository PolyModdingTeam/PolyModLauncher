using PolyModLauncher.Core;
using PolyModLauncher.Game;
using PolyModLauncher.Net;

namespace PolyModLauncher.Mods;

public static class ModInstaller
{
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
        string? gameVersion = await GameVersion.ReadAsync();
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

        foreach (string dependencyId in ModManifest.Read(archiveBytes).Dependencies)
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
        List<InstalledMod> installed = await InstalledMods.ReadAsync(executablePath);
        return installed.Any(mod => mod.Id.Equals(modId, StringComparison.OrdinalIgnoreCase));
    }
}
