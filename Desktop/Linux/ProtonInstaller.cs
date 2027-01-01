using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;
using PolyModLauncher.Core;
using PolyModLauncher.Installation;

namespace PolyModLauncher.Linux;

public static class ProtonInstaller
{
    public const string ToolName = "PolyMod-Proton";

    private const string ProtonVersion = "GE-Proton11-20";
    private const string ArchiveFolderName = "GE-Proton11-20-x86_64";
    private const string ArchiveUrl = "https://github.com/GloriousEggroll/proton-ge-custom/releases/download/GE-Proton11-20/GE-Proton11-20-x86_64.tar.gz";
    private const string ArchiveChecksum = "8cc9094e25aebf227393b50ebcc4810758f45b39c7361031a063e0c4f91d718b38d1738abbadf52cfd5e0efa50bbaedb349e360b05c4d6ed7f493d5af1a08e0f";

    private const string UserSettings = "user_settings = {\"WINEDLLOVERRIDES\": \"winhttp=n,b\"}\n";

    public static string GetScriptPath(string toolsFolder)
    {
        return Path.Combine(toolsFolder, ToolName, "proton");
    }

    public static bool IsInstalled(string toolsFolder)
    {
        string versionPath = Path.Combine(toolsFolder, ToolName, "version");
        return File.Exists(versionPath) && File.ReadAllText(versionPath).Contains(ProtonVersion, StringComparison.Ordinal);
    }

    public static Task InstallAsync(string toolsFolder, IProgress<InstallProgress> progress)
    {
        return Task.Run(() => DownloadAndExtractAsync(toolsFolder, progress));
    }

    private static async Task DownloadAndExtractAsync(string toolsFolder, IProgress<InstallProgress> progress)
    {
        string protonFolder = Path.Combine(toolsFolder, ToolName);
        string temporaryFolder = protonFolder + ".new";

        DeleteFolder(temporaryFolder);
        Directory.CreateDirectory(temporaryFolder);

        try
        {
            string archivePath = Path.Combine(temporaryFolder, "proton.tar.gz");
            using (FileStream archive = File.Create(archivePath))
                await FileDownloader.DownloadToAsync(ArchiveUrl, "Proton", archive, progress);

            progress.Report(new InstallProgress(Localization.Get("install.unpackingProton"), null));
            await CheckArchiveAsync(archivePath);

            using (FileStream archive = File.OpenRead(archivePath))
            using (GZipStream unzipped = new(archive, CompressionMode.Decompress))
                await TarFile.ExtractToDirectoryAsync(unzipped, temporaryFolder, overwriteFiles: true);

            string extractedFolder = Path.Combine(temporaryFolder, ArchiveFolderName);
            await ConfigureAsync(extractedFolder);

            DeleteFolder(protonFolder);
            Directory.Move(extractedFolder, protonFolder);
        }
        finally
        {
            DeleteFolder(temporaryFolder);
        }
    }

    private static async Task CheckArchiveAsync(string archivePath)
    {
        using FileStream archive = File.OpenRead(archivePath);
        string checksum = Convert.ToHexString(await SHA512.HashDataAsync(archive));

        if (!string.Equals(checksum, ArchiveChecksum, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(Localization.Get("install.protonDamaged"));
    }

    private static async Task ConfigureAsync(string protonFolder)
    {
        await File.WriteAllTextAsync(Path.Combine(protonFolder, "user_settings.py"), UserSettings);

        string toolPath = Path.Combine(protonFolder, "compatibilitytool.vdf");
        string tool = await File.ReadAllTextAsync(toolPath);
        await File.WriteAllTextAsync(toolPath, tool.Replace(ArchiveFolderName, ToolName).Replace(ProtonVersion, ToolName));
    }

    private static void DeleteFolder(string folder)
    {
        if (Directory.Exists(folder))
            Directory.Delete(folder, recursive: true);
    }
}
