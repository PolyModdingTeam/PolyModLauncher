using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using PolyModLauncher.Platforms;

namespace PolyModLauncher.PolyMod;

public static class PolyModConfig
{
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
    };

    public static Task<HashSet<string>> ReadDisabledModsAsync(string? executablePath)
    {
        return Task.Run(() => ReadDisabledMods(executablePath));
    }

    public static Task SetModDisabledAsync(string? executablePath, string modId, bool disabled)
    {
        return Task.Run(() => SetModDisabled(executablePath, modId, disabled));
    }

    public static Task SetDebugAsync(string? executablePath, bool enabled)
    {
        return Task.Run(() => SetFlag(executablePath, "debug", enabled));
    }

    public static Task SetSkipLaunchDataAsync(string? executablePath, bool enabled)
    {
        return Task.Run(() => SetFlag(executablePath, "skipLaunchData", enabled));
    }

    private static void SetFlag(string? executablePath, string name, bool enabled)
    {
        string? configPath = GetConfigPath(executablePath);
        if (configPath is null)
            return;

        try
        {
            JsonObject config = ReadConfig(executablePath);
            config[name] = enabled;
            File.WriteAllText(configPath, config.ToJsonString(WriteOptions));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"[PolyModConfig] Couldn't set {name}: {exception.Message}");
        }
    }

    private static HashSet<string> ReadDisabledMods(string? executablePath)
    {
        JsonObject config = ReadConfig(executablePath);
        HashSet<string> disabledMods = new(StringComparer.OrdinalIgnoreCase);

        if (config["disabledMods"] is JsonArray values)
        {
            foreach (JsonNode? value in values)
            {
                if (value is JsonValue jsonValue && jsonValue.TryGetValue<string>(out string? modId)
                    && !string.IsNullOrWhiteSpace(modId))
                    disabledMods.Add(modId);
            }
        }

        return disabledMods;
    }

    private static void SetModDisabled(string? executablePath, string modId, bool disabled)
    {
        string configPath = GetConfigPath(executablePath)
            ?? throw new InvalidOperationException("No executable found.");
        JsonObject config = ReadConfig(executablePath);
        JsonArray disabledMods = config["disabledMods"] as JsonArray ?? new JsonArray();

        for (int index = disabledMods.Count - 1; index >= 0; index--)
        {
            if (disabledMods[index] is JsonValue value
                && value.TryGetValue<string>(out string? existingId)
                && string.Equals(existingId, modId, StringComparison.OrdinalIgnoreCase))
                disabledMods.RemoveAt(index);
        }

        if (disabled)
            disabledMods.Add(modId);

        config["disabledMods"] = disabledMods;
        File.WriteAllText(configPath, config.ToJsonString(WriteOptions));
    }

    private static JsonObject ReadConfig(string? executablePath)
    {
        string? configPath = GetConfigPath(executablePath);
        if (configPath is null || !File.Exists(configPath))
            return new JsonObject();

        try
        {
            return JsonNode.Parse(File.ReadAllText(configPath)) as JsonObject ?? new JsonObject();
        }
        catch (JsonException)
        {
            return new JsonObject();
        }
    }

    private static string? GetConfigPath(string? executablePath)
    {
        string? directory = Platform.Current.GetGameFolder(executablePath);
        return string.IsNullOrWhiteSpace(directory) ? null : Path.Combine(directory, "PolyMod.json");
    }
}
