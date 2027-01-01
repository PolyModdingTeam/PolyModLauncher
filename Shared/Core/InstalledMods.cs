using System.IO.Compression;
using System.Text.Json;

namespace PolyModLauncher.Core;

public sealed record InstalledArchive(
    string Id,
    string Checksum,
    string ArchivePath,
    string? Version,
    bool Client,
    bool AddedByHand,
    IReadOnlyList<string> Dependencies);

public static class InstalledMods
{
    public static Task<List<InstalledArchive>> ReadAsync(string? executablePath)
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

        List<InstalledArchive> installed = await ReadAsync(executablePath);
        List<InstalledArchive> copies = installed
            .Where(archive => archive.Id.Equals(modId, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (copies.Count == 1 && copies[0].Checksum.Equals(checksum, StringComparison.OrdinalIgnoreCase))
            return copies[0].ArchivePath;

        List<InstalledArchive> oldArchives = copies.Where(archive => !archive.AddedByHand).ToList();
        string archivePath = oldArchives.Count > 0
            ? oldArchives[0].ArchivePath
            : Path.Combine(modsDirectory, GetArchiveFileName(modId, checksum, installed));

        string temporaryPath = archivePath + ".tmp";
        await File.WriteAllBytesAsync(temporaryPath, archiveBytes);
        File.Move(temporaryPath, archivePath, overwrite: true);

        foreach (InstalledArchive oldArchive in oldArchives.Skip(1))
            await RemoveAsync(oldArchive.ArchivePath);

        return archivePath;
    }

    public static string? ReadId(byte[] archiveBytes)
    {
        try
        {
            using MemoryStream stream = new(archiveBytes);
            using ZipArchive archive = new(stream, ZipArchiveMode.Read);
            return ReadManifest(archive).Id;
        }
        catch (Exception exception) when (exception is InvalidDataException or JsonException)
        {
            Console.WriteLine($"[InstalledMods] Couldn't read the mod: {exception.Message}");
            return null;
        }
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

    private static List<InstalledArchive> Read(string? executablePath)
    {
        List<InstalledArchive> installed = new();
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
                InstalledArchive? mod = ReadContainer(containerPath);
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

    private static InstalledArchive? ReadContainer(string containerPath)
    {
        if (Directory.Exists(containerPath))
        {
            string manifestPath = Path.Combine(containerPath, "manifest.json");
            if (!File.Exists(manifestPath))
                return null;

            using FileStream manifestStream = File.OpenRead(manifestPath);
            ModManifest folderManifest = ReadManifest(manifestStream);
            if (string.IsNullOrWhiteSpace(folderManifest.Id))
                return null;

            return new InstalledArchive(
                folderManifest.Id,
                ModChecksum.Compute(folderManifest.Id, folderManifest.Version, containerPath),
                containerPath,
                folderManifest.Version,
                folderManifest.Client,
                true,
                folderManifest.Dependencies);
        }

        using ZipArchive archive = ZipFile.OpenRead(containerPath);
        ModManifest manifest = ReadManifest(archive);
        if (string.IsNullOrWhiteSpace(manifest.Id))
            return null;

        return new InstalledArchive(
            manifest.Id,
            ModChecksum.Compute(manifest.Id, manifest.Version, archive),
            containerPath,
            manifest.Version,
            manifest.Client,
            !containerPath.EndsWith(".polymod", StringComparison.OrdinalIgnoreCase),
            manifest.Dependencies);
    }

    private static string ReadChecksum(string modId, byte[] archiveBytes)
    {
        using MemoryStream stream = new(archiveBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);
        ModManifest manifest = ReadManifest(archive);
        return ModChecksum.Compute(modId, manifest.Version, archive);
    }

    private sealed record ModManifest(
        string? Id,
        string? Version,
        bool Client,
        IReadOnlyList<string> Dependencies);

    private static ModManifest ReadManifest(ZipArchive archive)
    {
        ZipArchiveEntry? manifestEntry = archive.GetEntry("manifest.json");
        if (manifestEntry is null)
            return new ModManifest(null, null, false, new List<string>());

        using Stream stream = manifestEntry.Open();
        return ReadManifest(stream);
    }

    private static ModManifest ReadManifest(Stream stream)
    {
        using JsonDocument manifest = JsonDocument.Parse(stream);

        string? id = manifest.RootElement.TryGetProperty("id", out JsonElement idElement) &&
            idElement.ValueKind == JsonValueKind.String
            ? idElement.GetString()
            : null;
        string? version = manifest.RootElement.TryGetProperty("version", out JsonElement versionElement) &&
            versionElement.ValueKind == JsonValueKind.String
            ? versionElement.GetString()
            : null;
        bool client = manifest.RootElement.TryGetProperty("client", out JsonElement clientElement) &&
            clientElement.ValueKind == JsonValueKind.True;

        return new ModManifest(id, version, client, ModInstaller.ReadRequiredDependencies(manifest.RootElement));
    }

    private static string? GetModsDirectory(string? executablePath)
    {
        string? gameDirectory = Platforms.Current.GetGameFolder(executablePath);
        return string.IsNullOrWhiteSpace(gameDirectory)
            ? null
            : Path.Combine(gameDirectory, "Mods");
    }

    private static string GetArchiveFileName(
        string modId, string checksum, IEnumerable<InstalledArchive> installed)
    {
        string safeId = string.Concat(modId.Select(character =>
            Path.GetInvalidFileNameChars().Contains(character) ? '_' : character));

        string baseName = $"{safeId}.polymod";
        if (!installed.Any(archive => Path.GetFileName(archive.ArchivePath)
            .Equals(baseName, StringComparison.OrdinalIgnoreCase)))
            return baseName;

        return $"{safeId}-{checksum[..8]}.polymod";
    }
}
