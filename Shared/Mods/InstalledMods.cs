using System.IO.Compression;
using System.Text.Json;
using PolyModLauncher.Platforms;

namespace PolyModLauncher.Mods;

public static class InstalledMods
{
    public static Task<List<InstalledMod>> ReadAsync(string? executablePath)
    {
        return Task.Run(() => Read(executablePath));
    }

    public static async Task<string> InstallAsync(
        string? executablePath, string modId, byte[] archiveBytes)
    {
        string modsDirectory = GetModsDirectory(executablePath)
            ?? throw new InvalidOperationException("No executable found");

        Directory.CreateDirectory(modsDirectory);
        string checksum = ReadChecksum(modId, archiveBytes);

        List<InstalledMod> installed = await ReadAsync(executablePath);
        List<InstalledMod> copies = installed
            .Where(mod => mod.Id.Equals(modId, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (copies.Count == 1 && copies[0].Checksum.Equals(checksum, StringComparison.OrdinalIgnoreCase))
            return copies[0].ArchivePath;

        List<InstalledMod> oldCopies = copies.Where(mod => !mod.AddedByHand).ToList();
        string archivePath = oldCopies.Count > 0
            ? oldCopies[0].ArchivePath
            : Path.Combine(modsDirectory, GetArchiveFileName(modId, checksum, installed));

        string temporaryPath = archivePath + ".tmp";
        await File.WriteAllBytesAsync(temporaryPath, archiveBytes);
        File.Move(temporaryPath, archivePath, overwrite: true);

        foreach (InstalledMod oldCopy in oldCopies.Skip(1))
            await RemoveAsync(oldCopy.ArchivePath);

        return archivePath;
    }

    public static Task RemoveAsync(string archivePath)
    {
        return Task.Run(() =>
        {
            if (Directory.Exists(archivePath))
                Directory.Delete(archivePath, recursive: true);
            else
                File.Delete(archivePath);
        });
    }

    private static List<InstalledMod> Read(string? executablePath)
    {
        List<InstalledMod> installed = new();
        string? modsDirectory = GetModsDirectory(executablePath);
        if (modsDirectory is null || !Directory.Exists(modsDirectory))
            return installed;

        IEnumerable<string> containers = Directory.EnumerateDirectories(modsDirectory)
            .Concat(Directory.EnumerateFiles(modsDirectory, "*.polymod"))
            .Concat(Directory.EnumerateFiles(modsDirectory, "*.zip"));

        foreach (string containerPath in containers)
        {
            try
            {
                InstalledMod? mod = ReadContainer(containerPath);
                if (mod is not null)
                    installed.Add(mod);
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
            {
                Console.WriteLine($"[InstalledMods] Failed to read '{containerPath}': {exception.Message}");
            }
        }

        return installed;
    }

    private static InstalledMod? ReadContainer(string containerPath)
    {
        if (Directory.Exists(containerPath))
            return ReadFolder(containerPath);

        using ZipArchive archive = ZipFile.OpenRead(containerPath);
        ModManifest manifest = ModManifest.Read(archive);
        if (string.IsNullOrWhiteSpace(manifest.Id))
            return null;

        string checksum = ModChecksum.Compute(manifest.Id, manifest.Version, archive);
        bool addedByHand = !containerPath.EndsWith(".polymod", StringComparison.OrdinalIgnoreCase);
        return new InstalledMod(
            manifest.Id, checksum, containerPath, manifest.Version, manifest.Client, addedByHand, manifest.Dependencies);
    }

    private static InstalledMod? ReadFolder(string folder)
    {
        ModManifest? manifest = ModManifest.ReadFromFolder(folder);
        if (manifest is null || string.IsNullOrWhiteSpace(manifest.Id))
            return null;

        string checksum = ModChecksum.Compute(manifest.Id, manifest.Version, folder);
        return new InstalledMod(
            manifest.Id, checksum, folder, manifest.Version, manifest.Client, true, manifest.Dependencies);
    }

    private static string ReadChecksum(string modId, byte[] archiveBytes)
    {
        using MemoryStream stream = new(archiveBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);
        return ModChecksum.Compute(modId, ModManifest.Read(archive).Version, archive);
    }

    private static string? GetModsDirectory(string? executablePath)
    {
        string? gameDirectory = Platform.Current.GetGameFolder(executablePath);
        return string.IsNullOrWhiteSpace(gameDirectory)
            ? null
            : Path.Combine(gameDirectory, "Mods");
    }

    private static string GetArchiveFileName(
        string modId, string checksum, IEnumerable<InstalledMod> installed)
    {
        string safeId = string.Concat(modId.Select(character =>
            Path.GetInvalidFileNameChars().Contains(character) ? '_' : character));

        string baseName = $"{safeId}.polymod";
        if (!installed.Any(mod => Path.GetFileName(mod.ArchivePath)
            .Equals(baseName, StringComparison.OrdinalIgnoreCase)))
            return baseName;

        return $"{safeId}-{checksum[..8]}.polymod";
    }
}
