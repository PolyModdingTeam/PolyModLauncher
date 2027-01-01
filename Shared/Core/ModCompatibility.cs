using PolyModLauncher.Net;

namespace PolyModLauncher.Core;

public static class ModCompatibility
{
    public const string GameId = "polytopia";

    public static async Task<string?> ReadGameVersionAsync()
    {
        if (string.IsNullOrWhiteSpace(Settings.ExecutablePath))
            return null;

        try
        {
            return await Platforms.Current.GetInstalledGameVersionAsync(Settings.ExecutablePath);
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[ModCompatibility] Couldn't read the game version: {exception.Message}");
            return null;
        }
    }

    public static ModFileVersion? FindBestVersion(Mod mod, string? gameVersion)
    {
        return mod.Versions.FirstOrDefault(version => version.IsVerified && IsCompatible(version, gameVersion));
    }

    public static bool IsCompatible(ModFileVersion version, string? gameVersion)
    {
        if (gameVersion is null)
            return true;

        return version.Dependencies
            .Where(dependency => dependency.Required && dependency.Id == GameId)
            .All(dependency => IsInRange(gameVersion, dependency.Min, dependency.Max));
    }

    private static bool IsInRange(string version, string? min, string? max)
    {
        if (min is not null && VersionComparer.Compare(version, min) < 0)
            return false;

        return max is null || VersionComparer.Compare(version, max) <= 0;
    }
}
