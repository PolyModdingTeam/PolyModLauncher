using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace PolyModLauncher.Core;

public sealed record InstalledArchive(
    string Id,
    string Checksum,
    string ArchivePath,
    string? Version,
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
            ?? throw new Exception("No executable found");

        Directory.CreateDirectory(modsDirectory);
        string checksum = Convert.ToHexString(SHA256.HashData(archiveBytes)); // to remove

        List<InstalledArchive> installed = await ReadAsync(executablePath);
        InstalledArchive? existing = installed.FirstOrDefault(archive =>
            archive.Id.Equals(modId, StringComparison.OrdinalIgnoreCase) &&
            archive.Checksum.Equals(checksum, StringComparison.OrdinalIgnoreCase));

        if (existing is not null)
            return existing.ArchivePath;

        string fileName = GetArchiveFileName(modId, checksum, installed);
        string archivePath = Path.Combine(modsDirectory, fileName);
        string temporaryPath = archivePath + ".tmp";
        await File.WriteAllBytesAsync(temporaryPath, archiveBytes);
        File.Move(temporaryPath, archivePath, overwrite: false);
        return archivePath;
    }

    public static Task RemoveAsync(string archivePath)
    {
        return Task.Run(() => File.Delete(archivePath));
    }

    private static List<InstalledArchive> Read(string? executablePath)
    {
        List<InstalledArchive> installed = new();
        string? modsDirectory = GetModsDirectory(executablePath);
        if (modsDirectory is null || !Directory.Exists(modsDirectory))
            return installed;

        foreach (string archivePath in Directory.EnumerateFiles(modsDirectory, "*.polymod"))
        {
            try
            {
                (string? id, string? version, List<string> dependencies) = ReadManifest(archivePath);
                if (!string.IsNullOrWhiteSpace(id))
                {
                    string checksum = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(archivePath)));
                    installed.Add(new InstalledArchive(id, checksum, archivePath, version, dependencies));
                }
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
            {
                Console.WriteLine($"[InstalledMods] Failed to read '{archivePath}': {exception.Message}");
            }
        }

        return installed;
    }

    private static (string? Id, string? Version, List<string> Dependencies) ReadManifest(string archivePath)
    {
        using ZipArchive archive = ZipFile.OpenRead(archivePath);
        ZipArchiveEntry? manifestEntry = archive.GetEntry("manifest.json");
        if (manifestEntry is null)
            return (null, null, new List<string>());

        using Stream stream = manifestEntry.Open();
        using JsonDocument manifest = JsonDocument.Parse(stream);
        string? id = manifest.RootElement.TryGetProperty("id", out JsonElement idElement) &&
            idElement.ValueKind == JsonValueKind.String
            ? idElement.GetString()
            : null;
        string? version = manifest.RootElement.TryGetProperty("version", out JsonElement versionElement) &&
            versionElement.ValueKind == JsonValueKind.String
            ? versionElement.GetString()
            : null;
        return (id, version, ModInstaller.ReadRequiredDependencies(manifest.RootElement));
    }

    private static string? GetModsDirectory(string? executablePath)
    {
        string? gameDirectory = Path.GetDirectoryName(executablePath);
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