using PolyModLauncher.Core;
using PolyModLauncher.Net;

namespace PolyModLauncher.Mods;

public static class ModCompatibility
{
    public static ModFileVersion? FindBestVersion(Mod mod, string? gameVersion)
    {
        return mod.Versions.FirstOrDefault(version => version.IsVerified && IsCompatible(version, gameVersion));
    }

    public static bool IsCompatible(ModFileVersion version, string? gameVersion)
    {
        if (gameVersion is null)
            return true;

        return version.Dependencies
            .Where(dependency => dependency.Required && dependency.Id == ModManifest.GameId)
            .All(dependency => IsInRange(gameVersion, dependency.Min, dependency.Max));
    }

    private static bool IsInRange(string version, string? min, string? max)
    {
        if (min is not null && VersionComparer.Compare(version, min) < 0)
            return false;

        return max is null || VersionComparer.Compare(version, max) <= 0;
    }
}
