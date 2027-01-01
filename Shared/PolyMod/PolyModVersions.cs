using System.Text.Json;
using PolyModLauncher.Core;
using PolyModLauncher.Platforms;

namespace PolyModLauncher.PolyMod;

public static class PolyModVersions
{
    private const string ManifestUrl = "https://github.com/PolyModdingTeam/PolyMod/releases/latest/download/versions.json";

    private static readonly HttpClient Http = new()
    {
        DefaultRequestHeaders = { { "User-Agent", "PolyModLauncher" } },
    };

    public static async Task<IReadOnlyList<PolyModVersion>> GetCompatibleVersionsAsync(
        string gameVersion, string platformKey, GameStore store, bool needsBepInEx)
    {
        Dictionary<string, VersionManifestEntry> manifest = await GetManifestAsync();
        List<PolyModVersion> versions = new();

        foreach (KeyValuePair<string, VersionManifestEntry> entry in manifest)
        {
            PolyModVersion? version = CreateVersion(entry.Key, entry.Value, platformKey, store, needsBepInEx);
            if (version is not null)
                versions.Add(version);
        }

        string? targetGameVersion = FindTargetGameVersion(versions, gameVersion);
        if (targetGameVersion is null)
            return new List<PolyModVersion>();

        return versions
            .Where(version => version.PolytopiaVersion == targetGameVersion)
            .OrderByDescending(version => version.Version, Comparer<string>.Create(VersionComparer.Compare))
            .ToList();
    }

    public static PolyModVersion SelectVersion(IReadOnlyList<PolyModVersion> compatibleVersions)
    {
        if (compatibleVersions.Count == 0)
            throw new InvalidOperationException("No compatible PolyMod version was found for this copy of Polytopia.");

        PolyModVersion selectedVersion = compatibleVersions.FirstOrDefault(version =>
            string.Equals(version.Version, Settings.SelectedPolyModVersion, StringComparison.OrdinalIgnoreCase))
            ?? compatibleVersions[0];

        Settings.SelectedPolyModVersion = selectedVersion.Version;
        return selectedVersion;
    }

    public static PolyModVersion? FindNewer(IReadOnlyList<PolyModVersion> versions, string? installedVersion)
    {
        if (installedVersion is null)
            return null;

        PolyModVersion? newest = null;
        foreach (PolyModVersion version in versions)
        {
            if (VersionComparer.Compare(version.Version, installedVersion) <= 0)
                continue;
            if (newest is null || VersionComparer.Compare(version.Version, newest.Version) > 0)
                newest = version;
        }

        return newest;
    }

    private static async Task<Dictionary<string, VersionManifestEntry>> GetManifestAsync()
    {
        string json = await Http.GetStringAsync(ManifestUrl);
        return JsonSerializer.Deserialize<Dictionary<string, VersionManifestEntry>>(json)
            ?? throw new InvalidOperationException("Failed to parse the PolyMod versions manifest.");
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

    private static PolyModVersion? CreateVersion(
        string version, VersionManifestEntry entry, string platformKey, GameStore store, bool needsBepInEx)
    {
        List<VersionManifestPlatform> platforms = entry.Platforms
            .Where(candidate => string.Equals(candidate.Type, platformKey, StringComparison.OrdinalIgnoreCase))
            .ToList();

        VersionManifestPlatform? platform = platforms.FirstOrDefault(candidate =>
                string.Equals(candidate.Subtype, store.ToString(), StringComparison.OrdinalIgnoreCase))
            ?? platforms.FirstOrDefault(candidate => string.IsNullOrWhiteSpace(candidate.Subtype));

        if (platform is null
            || string.IsNullOrWhiteSpace(entry.PolytopiaVersion)
            || string.IsNullOrWhiteSpace(platform.PolymodDll))
            return null;

        if (needsBepInEx && string.IsNullOrWhiteSpace(platform.BepinexZip))
            return null;

        return new PolyModVersion(version, entry.PolytopiaVersion, platform.BepinexZip, platform.PolymodDll, platform.AdditionalZip);
    }
}
