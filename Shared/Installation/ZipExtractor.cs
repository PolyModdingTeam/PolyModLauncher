using System.IO.Compression;
using PolyModLauncher.Core;

namespace PolyModLauncher.Installation;

public static class ZipExtractor
{
    public static Task ExtractAsync(byte[] zipBytes, string folder, string name, IProgress<InstallProgress> progress)
    {
        return Task.Run(() => Extract(zipBytes, folder, name, progress));
    }

    private static void Extract(byte[] zipBytes, string folder, string name, IProgress<InstallProgress> progress)
    {
        string fullFolder = Path.GetFullPath(folder);
        using ZipArchive zip = new(new MemoryStream(zipBytes), ZipArchiveMode.Read);
        int total = zip.Entries.Count;
        int done = 0;

        foreach (ZipArchiveEntry entry in zip.Entries)
        {
            string targetPath = Path.GetFullPath(Path.Combine(fullFolder, entry.FullName));
            if (!targetPath.StartsWith(fullFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"The archive contains an unsafe path: {entry.FullName}");

            if (string.IsNullOrEmpty(entry.Name))
            {
                Directory.CreateDirectory(targetPath);
            }
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
                entry.ExtractToFile(targetPath, overwrite: true);
            }

            done++;
            progress.Report(new InstallProgress(Localization.Get("install.extracting", name, done, total), (double)done / total));
        }
    }
}
