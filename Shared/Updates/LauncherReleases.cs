using System.Net;
using PolyModLauncher.Core;

namespace PolyModLauncher.Updates;

public static class LauncherReleases
{
    private const string ReleasesUrl = "https://github.com/PolyModdingTeam/PolyModLauncher/releases";

    private static readonly HttpClient HttpWithoutRedirects = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        DefaultRequestHeaders = { { "User-Agent", "PolyModLauncher" } },
    };

    public static async Task<string?> FindNewReleaseTagAsync()
    {
        string? releaseTag;
        try
        {
            releaseTag = await GetLatestReleaseTagAsync();
        }
        catch (HttpRequestException exception)
        {
            Console.WriteLine($"[LauncherReleases] Couldn't reach {ReleasesUrl}: {exception.Message}");
            return null;
        }

        if (releaseTag is null || VersionComparer.Compare(GetVersion(releaseTag), App.LauncherVersion) <= 0)
            return null;

        return releaseTag;
    }

    public static string GetVersion(string releaseTag)
    {
        return releaseTag.TrimStart('v', 'V');
    }

    public static string GetAssetUrl(string releaseTag, string assetName)
    {
        return $"{ReleasesUrl}/download/{releaseTag}/{assetName}";
    }

    public static async Task<bool> HasAssetAsync(string releaseTag, string assetName)
    {
        using HttpRequestMessage request = new(HttpMethod.Head, GetAssetUrl(releaseTag, assetName));
        using HttpResponseMessage response = await HttpWithoutRedirects.SendAsync(request);
        return response.StatusCode == HttpStatusCode.Found;
    }

    private static async Task<string?> GetLatestReleaseTagAsync()
    {
        using HttpResponseMessage response = await HttpWithoutRedirects.GetAsync($"{ReleasesUrl}/latest");
        if (response.StatusCode != HttpStatusCode.Found && response.StatusCode != HttpStatusCode.MovedPermanently)
            return null;

        string? location = response.Headers.Location?.ToString();
        if (location is null || !location.Contains("/releases/tag/", StringComparison.Ordinal))
            return null;

        return Uri.UnescapeDataString(location.Substring(location.LastIndexOf('/') + 1));
    }
}
