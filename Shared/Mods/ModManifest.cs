using System.IO.Compression;
using System.Text.Json;

namespace PolyModLauncher.Mods;

public sealed record ModManifest(
    string? Id,
    string? Version,
    bool Client,
    IReadOnlyList<string> Dependencies)
{
    public const string GameId = "polytopia";

    private const string FileName = "manifest.json";

    public static string? ReadId(byte[] archiveBytes)
    {
        try
        {
            return Read(archiveBytes).Id;
        }
        catch (Exception exception) when (exception is InvalidDataException or JsonException)
        {
            Console.WriteLine($"[ModManifest] Couldn't read the mod: {exception.Message}");
            return null;
        }
    }

    public static ModManifest Read(byte[] archiveBytes)
    {
        using MemoryStream stream = new(archiveBytes);
        using ZipArchive archive = new(stream, ZipArchiveMode.Read);
        return Read(archive);
    }

    public static ModManifest Read(ZipArchive archive)
    {
        ZipArchiveEntry? entry = archive.GetEntry(FileName);
        if (entry is null)
            return new ModManifest(null, null, false, new List<string>());

        using Stream stream = entry.Open();
        return Read(stream);
    }

    public static ModManifest? ReadFromFolder(string folder)
    {
        string path = Path.Combine(folder, FileName);
        if (!File.Exists(path))
            return null;

        using FileStream stream = File.OpenRead(path);
        return Read(stream);
    }

    private static ModManifest Read(Stream stream)
    {
        using JsonDocument document = JsonDocument.Parse(stream);
        JsonElement root = document.RootElement;

        bool client = root.TryGetProperty("client", out JsonElement clientElement)
            && clientElement.ValueKind == JsonValueKind.True;

        return new ModManifest(ReadText(root, "id"), ReadText(root, "version"), client, ReadRequiredDependencies(root));
    }

    private static string? ReadText(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.String)
            return null;

        return value.GetString();
    }

    private static List<string> ReadRequiredDependencies(JsonElement root)
    {
        List<string> dependencyIds = new();
        if (!root.TryGetProperty("dependencies", out JsonElement dependencies)
            || dependencies.ValueKind != JsonValueKind.Array)
            return dependencyIds;

        foreach (JsonElement dependency in dependencies.EnumerateArray())
        {
            if (dependency.ValueKind != JsonValueKind.Object)
                continue;

            bool isRequired = !dependency.TryGetProperty("required", out JsonElement required)
                || required.ValueKind != JsonValueKind.False;
            string? id = ReadText(dependency, "id");

            if (isRequired && !string.IsNullOrWhiteSpace(id) && !id.Equals(GameId, StringComparison.OrdinalIgnoreCase))
                dependencyIds.Add(id);
        }

        return dependencyIds;
    }
}
