using System.Diagnostics;
using PolyModLauncher.Core;
using PolyModLauncher.Installation;

namespace PolyModLauncher.PolyMod;

public static class PolyModPlugin
{
    private const string FileName = "PolyMod.dll";

    public static bool IsInstalled(string? gameFolder)
    {
        return gameFolder is not null && File.Exists(GetPath(gameFolder));
    }

    public static string? GetInstalledVersion(string? gameFolder)
    {
        if (gameFolder is null || !IsInstalled(gameFolder))
            return null;

        string? version = FileVersionInfo.GetVersionInfo(GetPath(gameFolder)).ProductVersion;
        if (string.IsNullOrWhiteSpace(version))
            return null;

        int buildInfoStart = version.IndexOf('+', StringComparison.Ordinal);
        return buildInfoStart < 0 ? version : version.Substring(0, buildInfoStart);
    }

    public static async Task InstallAsync(string gameFolder, PolyModVersion version, IProgress<InstallProgress> progress)
    {
        byte[] pluginBytes = await FileDownloader.DownloadAsync(version.PolymodDll, FileName, progress);

        string pluginPath = GetPath(gameFolder);
        Directory.CreateDirectory(Path.GetDirectoryName(pluginPath)!);
        await File.WriteAllBytesAsync(pluginPath, pluginBytes);
    }

    public static async Task InstallAdditionalFilesAsync(string gameFolder, PolyModVersion version, IProgress<InstallProgress> progress)
    {
        if (string.IsNullOrWhiteSpace(version.AdditionalZip))
            return;

        string name = Localization.Get("install.additionalFiles");
        byte[] zipBytes = await FileDownloader.DownloadAsync(version.AdditionalZip, name, progress);
        await ZipExtractor.ExtractAsync(zipBytes, gameFolder, name, progress);
    }

    public static void Remove(string gameFolder)
    {
        if (IsInstalled(gameFolder))
            File.Delete(GetPath(gameFolder));
    }

    private static string GetPath(string gameFolder)
    {
        return Path.Combine(gameFolder, "BepInEx", "plugins", FileName);
    }
}
