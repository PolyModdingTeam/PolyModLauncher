using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;

namespace PolyModLauncher.Core;

public sealed record HeroicGame(string HeroicFolder, string AppName, string GameFolder);

public static class HeroicLibrary
{
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
    };

    private static readonly string[] HeroicFolders =
    {
        ".config/heroic",
        ".var/app/com.heroicgameslauncher.hgl/config/heroic",
    };

    public static HeroicGame? FindGame()
    {
        string userFolder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        foreach (string folder in HeroicFolders)
        {
            HeroicGame? game = FindGame(Path.Combine(userFolder, folder));
            if (game is not null)
                return game;
        }

        return null;
    }

    public static string GetToolsFolder(HeroicGame game)
    {
        return Path.Combine(game.HeroicFolder, "tools", "proton");
    }

    public static bool UsesProton(HeroicGame game)
    {
        JsonObject? gameSettings = ReadJson(GetGameSettingsPath(game))[game.AppName] as JsonObject;
        return gameSettings?["wineVersion"]?["name"]?.ToString() == ProtonInstaller.ToolName;
    }

    public static void UseProton(HeroicGame game)
    {
        string settingsPath = GetGameSettingsPath(game);
        JsonObject settings = ReadJson(settingsPath);
        if (settings["version"] is null)
        {
            settings["version"] = "v0";
            settings["explicit"] = true;
        }

        if (settings[game.AppName] is not JsonObject gameSettings)
        {
            gameSettings = new JsonObject();
            settings[game.AppName] = gameSettings;
        }

        gameSettings["wineVersion"] = new JsonObject
        {
            ["bin"] = ProtonInstaller.GetScriptPath(GetToolsFolder(game)),
            ["name"] = ProtonInstaller.ToolName,
            ["type"] = "proton",
        };

        Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)!);
        File.WriteAllText(settingsPath, settings.ToJsonString(WriteOptions));
    }

    private static HeroicGame? FindGame(string heroicFolder)
    {
        JsonObject installedGames = ReadJson(Path.Combine(heroicFolder, "legendaryConfig", "legendary", "installed.json"));
        foreach (KeyValuePair<string, JsonNode?> installedGame in installedGames)
        {
            string? gameFolder = installedGame.Value?["install_path"]?.ToString();
            if (gameFolder is not null && Directory.Exists(Path.Combine(gameFolder, "Polytopia_Data")))
                return new HeroicGame(heroicFolder, installedGame.Key, gameFolder);
        }

        return null;
    }

    private static string GetGameSettingsPath(HeroicGame game)
    {
        return Path.Combine(game.HeroicFolder, "GamesConfig", game.AppName + ".json");
    }

    private static JsonObject ReadJson(string path)
    {
        if (!File.Exists(path))
            return new JsonObject();

        return JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? new JsonObject();
    }
}
