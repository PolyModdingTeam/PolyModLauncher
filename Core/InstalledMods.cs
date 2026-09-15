using System.IO.Compression;
using System.Text.Json;

namespace PolyModLauncher.Core;

public static class InstalledMods
{
    public static Task<HashSet<string>> ReadIdsAsync(string? executablePath) =>
        Task.Run(() => ReadIds(executablePath));

    private static HashSet<string> ReadIds(string? executablePath)
    {
        HashSet<string> ids = new();
        string? gameDirectory = Path.GetDirectoryName(executablePath);
        if (string.IsNullOrWhiteSpace(gameDirectory))
            return ids;

        string modsDirectory = Path.Combine(gameDirectory, "Mods");
        if (!Directory.Exists(modsDirectory))
            return ids;

        foreach (string archivePath in Directory.EnumerateFiles(modsDirectory, "*.polymod"))
        {
            try
            {
                using ZipArchive archive = ZipFile.OpenRead(archivePath);
                ZipArchiveEntry? manifestEntry = archive.GetEntry("manifest.json");
                if (manifestEntry is null)
                    continue;

                using Stream stream = manifestEntry.Open();
                using JsonDocument manifest = JsonDocument.Parse(stream);
                if (manifest.RootElement.TryGetProperty("id", out JsonElement id) &&
                    id.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(id.GetString()))
                {
                    ids.Add(id.GetString()!);
                }
            }
            catch (Exception exception) when (
                exception is IOException or InvalidDataException or JsonException)
            {
                Console.WriteLine($"[InstalledMods] Failed to read '{archivePath}': {exception.Message}");
            }
        }

        return ids;
    }
}
