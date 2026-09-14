using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;

namespace PolyModLauncher.Core;

public sealed class WindowsPlatform : IPlatform
// TODO: Add a distinction between STEAM and EPIC. Add an endpoint to polymod.dev which tells which PolyMod ver is for each ver of the game
// make autoupdate of polymod, mods installing, etc....
{
    private const string BepInExUrlList = "https://polymod.dev/data/bepinex.txt";
    private const string PolyModReleasesApi = "https://api.github.com/repos/PolyModdingTeam/PolyMod/releases";
    private const int SteamAppId = 874390;

    private static readonly HttpClient Http = new()
    {
        DefaultRequestHeaders = { { "User-Agent", "PolyModLauncher" } },
    };

    public string ExecutableFilterName => "Executable";
    public IReadOnlyList<string> ExecutableExtensions => new[] { "exe" };

    public bool IsInstalled(string? executablePath)
    {
        var gamePath = ResolveGameFolder(executablePath);
        if (gamePath is null) return false;

        bool polymodExists = File.Exists(Path.Combine(gamePath, "BepInEx", "plugins", "PolyMod.dll"));
        Console.WriteLine($"[Platform] Does PolyMod.dll exist? {polymodExists}");
        return polymodExists;
    }

    public async Task InstallAsync(string executablePath)
    {
        var gamePath = ResolveGameFolder(executablePath)
            ?? throw new InvalidOperationException("Couldn't resolve the game folder from the selected executable.");

        var urlTemplate = (await Http.GetStringAsync(BepInExUrlList)).Trim();
        var bepInExUrl = urlTemplate.Replace("{os}", "win");
        var bepInExBytes = await Http.GetByteArrayAsync(bepInExUrl);

        using (var zip = new ZipArchive(new MemoryStream(bepInExBytes), ZipArchiveMode.Read))
            zip.ExtractToDirectory(gamePath, overwriteFiles: true);

        var releasesJson = await Http.GetStringAsync(PolyModReleasesApi);
        var releases = JsonSerializer.Deserialize<List<GitHubRelease>>(releasesJson)
            ?? throw new InvalidOperationException("Failed to parse PolyMod releases");

        var latest = releases.FirstOrDefault(r => !r.Prerelease)
            ?? throw new InvalidOperationException("No stable PolyMod release found");

        var asset = latest.Assets.FirstOrDefault()
            ?? throw new InvalidOperationException("Latest PolyMod release has no assets");

        var pluginsDir = Path.Combine(gamePath, "BepInEx", "plugins");
        Directory.CreateDirectory(pluginsDir);

        var dllBytes = await Http.GetByteArrayAsync(asset.BrowserDownloadUrl);
        await File.WriteAllBytesAsync(Path.Combine(pluginsDir, "PolyMod.dll"), dllBytes);
    }

    public Task PlayAsync(string executablePath)
    {
        Process.Start(new ProcessStartInfo("cmd", $"/c start steam://rungameid/{SteamAppId}")
        {
            UseShellExecute = true,
            CreateNoWindow = true,
        });
        return Task.CompletedTask;
    }

    private static string? ResolveGameFolder(string? executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath) || !File.Exists(executablePath))
            return null;

        var folder = Path.GetDirectoryName(executablePath);
        if (folder is null || !Directory.Exists(Path.Combine(folder, "Polytopia_Data")))
            return null;

        return folder;
    }
}