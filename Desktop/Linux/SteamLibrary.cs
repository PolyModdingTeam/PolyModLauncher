using System.Text.RegularExpressions;

namespace PolyModLauncher.Linux;

public static class SteamLibrary
{
    public const string AppId = "874390";

    private const string GameFolderName = "The Battle of Polytopia";

    private static readonly string[] SteamFolders =
    {
        ".local/share/Steam",
        ".steam/steam",
        ".var/app/com.valvesoftware.Steam/.local/share/Steam",
        "snap/steam/common/.local/share/Steam",
    };

    public static string? FindGameFolder()
    {
        foreach (string steamFolder in FindSteamFolders())
        {
            string? gameFolder = FindGameFolder(steamFolder);
            if (gameFolder is not null)
                return gameFolder;
        }

        return null;
    }

    public static string? FindSteamFolder()
    {
        List<string> steamFolders = FindSteamFolders();
        return steamFolders.FirstOrDefault(folder => FindGameFolder(folder) is not null)
            ?? steamFolders.FirstOrDefault();
    }

    public static string GetToolsFolder(string steamFolder)
    {
        return Path.Combine(steamFolder, "compatibilitytools.d");
    }

    public static bool UsesProton(string steamFolder)
    {
        string configPath = GetConfigPath(steamFolder);
        return File.Exists(configPath)
            && SteamConfig.UsesTool(File.ReadAllText(configPath), AppId, ProtonInstaller.ToolName);
    }

    public static void UseProton(string steamFolder)
    {
        string configPath = GetConfigPath(steamFolder);
        string config = File.ReadAllText(configPath);
        File.WriteAllText(configPath, SteamConfig.SetTool(config, AppId, ProtonInstaller.ToolName));
    }

    private static string GetConfigPath(string steamFolder)
    {
        return Path.Combine(steamFolder, "config", "config.vdf");
    }

    private static List<string> FindSteamFolders()
    {
        string userFolder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return SteamFolders
            .Select(folder => Path.Combine(userFolder, folder))
            .Where(folder => File.Exists(GetLibrariesPath(folder)))
            .ToList();
    }

    private static string GetLibrariesPath(string steamFolder)
    {
        return Path.Combine(steamFolder, "steamapps", "libraryfolders.vdf");
    }

    private static string? FindGameFolder(string steamFolder)
    {
        string libraries = File.ReadAllText(GetLibrariesPath(steamFolder));
        foreach (Match match in Regex.Matches(libraries, "\"path\"\\s+\"([^\"]+)\""))
        {
            string libraryFolder = match.Groups[1].Value;
            string gameFolder = Path.Combine(libraryFolder, "steamapps", "common", GameFolderName);
            if (Directory.Exists(gameFolder))
                return gameFolder;
        }

        return null;
    }
}
