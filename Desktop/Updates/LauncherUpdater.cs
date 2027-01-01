using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using PolyModLauncher.Installation;

namespace PolyModLauncher.Updates;

public static class LauncherUpdater
{
    private const string ReplacedSuffix = ".replaced";

    private static string? _pendingReleaseTag;

    public static async Task<string?> FindNewVersionAsync()
    {
        string? releaseTag = await LauncherReleases.FindNewReleaseTagAsync();
        if (releaseTag is null)
            return null;

        _pendingReleaseTag = releaseTag;
        return LauncherReleases.GetVersion(releaseTag);
    }

    public static async Task InstallAndRestartAsync()
    {
        if (_pendingReleaseTag is null)
            return;

        string executablePath = Environment.ProcessPath
            ?? throw new InvalidOperationException("Couldn't find the launcher executable.");
        string installFolder = AppContext.BaseDirectory;
        string assetName = $"PolyModLauncher-{RuntimeInformation.RuntimeIdentifier}.zip";

        byte[] zipBytes = await FileDownloader.DownloadAsync(LauncherReleases.GetAssetUrl(_pendingReleaseTag, assetName), assetName, new Progress<InstallProgress>());
        using (ZipArchive zip = new(new MemoryStream(zipBytes), ZipArchiveMode.Read))
            ReplaceInstalledFiles(zip, installFolder);

        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(executablePath, File.GetUnixFileMode(executablePath) | UnixFileMode.UserExecute);

        Process.Start(new ProcessStartInfo(executablePath) { UseShellExecute = false, WorkingDirectory = installFolder });

        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.TryShutdown();
    }

    public static void DeleteReplacedFiles()
    {
        EnumerationOptions options = new() { RecurseSubdirectories = true, IgnoreInaccessible = true };
        foreach (string path in Directory.EnumerateFiles(AppContext.BaseDirectory, "*" + ReplacedSuffix, options))
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Console.WriteLine($"[LauncherUpdater] Couldn't delete {path}: {exception.Message}");
            }
        }
    }

    private static void ReplaceInstalledFiles(ZipArchive zip, string installFolder)
    {
        string fullInstallFolder = Path.GetFullPath(installFolder);
        List<string> replacedFiles = new();
        List<string> writtenFiles = new();

        try
        {
            foreach (ZipArchiveEntry entry in zip.Entries)
            {
                if (string.IsNullOrEmpty(entry.Name))
                    continue;

                string targetPath = Path.GetFullPath(Path.Combine(fullInstallFolder, entry.FullName));
                if (!targetPath.StartsWith(fullInstallFolder, StringComparison.OrdinalIgnoreCase))
                    continue;

                Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);

                if (File.Exists(targetPath))
                {
                    string replacedPath = targetPath + ReplacedSuffix;
                    File.Delete(replacedPath);
                    File.Move(targetPath, replacedPath);
                    replacedFiles.Add(targetPath);
                }

                writtenFiles.Add(targetPath);
                entry.ExtractToFile(targetPath);
            }
        }
        catch
        {
            foreach (string writtenPath in writtenFiles)
                File.Delete(writtenPath);

            foreach (string replacedPath in replacedFiles)
                File.Move(replacedPath + ReplacedSuffix, replacedPath);

            throw;
        }
    }
}
