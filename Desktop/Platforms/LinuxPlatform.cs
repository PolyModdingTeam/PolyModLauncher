using System.Diagnostics;
using PolyModLauncher.Core;
using PolyModLauncher.Installation;
using PolyModLauncher.Linux;
using PolyModLauncher.PolyMod;

namespace PolyModLauncher.Platforms;

public sealed class LinuxPlatform : DesktopPlatform
{
    private static readonly string[] GameFileNames = { "Polytopia.exe", "Polytopia.x86_64", "UnityPlayer.so" };

    public override IReadOnlyList<string> ExecutableExtensions => new[] { "exe", "x86_64" };

    public override string? FindGame()
    {
        return FindExecutable(Path.GetDirectoryName(Settings.ExecutablePath))
            ?? FindExecutable(SteamLibrary.FindGameFolder())
            ?? FindExecutable(HeroicLibrary.FindGame()?.GameFolder);
    }

    public override bool NeedsWindowsVersion(string? executablePath)
    {
        return executablePath is not null && !executablePath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
    }

    public override async Task SwitchToWindowsVersionAsync(string executablePath, IProgress<InstallProgress> progress)
    {
        await InstallSteamProtonAsync(progress);
        OpenUrl($"steam://nav/games/details/{SteamLibrary.AppId}");
    }

    public override string GetUserFolder(string? executablePath)
    {
        string? gameFolder = GetGameFolder(executablePath);
        if (gameFolder is null)
            return base.GetUserFolder(executablePath);

        return Path.Combine(GetPrefixFolder(gameFolder), "pfx", "drive_c", "users", "steamuser");
    }

    public override async Task StartGameAsync(string executablePath)
    {
        if (IsPolyModInstalled(executablePath))
            await PolyModConfig.SetSkipLaunchDataAsync(executablePath, true);

        HeroicGame? heroicGame = Store == GameStore.Epic ? HeroicLibrary.FindGame() : null;
        string? toolsFolder = FindToolsFolder(heroicGame);

        if (!Settings.UseStoreLaunch && toolsFolder is not null && ProtonInstaller.IsInstalled(toolsFolder))
        {
            RunWithProton(executablePath, toolsFolder);
            return;
        }

        if (heroicGame is not null)
            OpenUrl($"heroic://launch/legendary/{heroicGame.AppName}");
        else
            OpenUrl(SteamLaunchUri);
    }

    protected override Task PrepareInstallAsync(IProgress<InstallProgress> progress)
    {
        return Store == GameStore.Epic
            ? InstallHeroicProtonAsync(progress)
            : InstallSteamProtonAsync(progress);
    }

    private static async Task InstallSteamProtonAsync(IProgress<InstallProgress> progress)
    {
        string steamFolder = SteamLibrary.FindSteamFolder()
            ?? throw new InvalidOperationException(Localization.Get("install.steamNotFound"));
        string toolsFolder = SteamLibrary.GetToolsFolder(steamFolder);

        bool isProtonInstalled = ProtonInstaller.IsInstalled(toolsFolder);
        if (isProtonInstalled && SteamLibrary.UsesProton(steamFolder))
            return;

        ThrowIfRunning("steam", "Steam");
        if (!isProtonInstalled)
            await ProtonInstaller.InstallAsync(toolsFolder, progress);

        ThrowIfRunning("steam", "Steam");
        SteamLibrary.UseProton(steamFolder);
    }

    private static async Task InstallHeroicProtonAsync(IProgress<InstallProgress> progress)
    {
        HeroicGame game = HeroicLibrary.FindGame()
            ?? throw new InvalidOperationException(Localization.Get("install.heroicNotFound"));
        string toolsFolder = HeroicLibrary.GetToolsFolder(game);

        bool isProtonInstalled = ProtonInstaller.IsInstalled(toolsFolder);
        if (isProtonInstalled && HeroicLibrary.UsesProton(game))
            return;

        ThrowIfRunning("heroic", "Heroic");
        if (!isProtonInstalled)
            await ProtonInstaller.InstallAsync(toolsFolder, progress);

        ThrowIfRunning("heroic", "Heroic");
        HeroicLibrary.UseProton(game);
    }

    private static void ThrowIfRunning(string processName, string storeName)
    {
        if (Process.GetProcessesByName(processName).Length > 0)
            throw new InvalidOperationException(Localization.Get("install.closeStore", storeName));
    }

    private static void RunWithProton(string executablePath, string toolsFolder)
    {
        string gameFolder = Path.GetDirectoryName(executablePath)!;
        string prefixFolder = GetPrefixFolder(gameFolder);
        Directory.CreateDirectory(prefixFolder);

        ProcessStartInfo startInfo = new(ProtonInstaller.GetScriptPath(toolsFolder))
        {
            WorkingDirectory = gameFolder,
            UseShellExecute = false,
        };
        startInfo.ArgumentList.Add("run");
        startInfo.ArgumentList.Add(executablePath);
        startInfo.Environment["STEAM_COMPAT_DATA_PATH"] = prefixFolder;
        startInfo.Environment["STEAM_COMPAT_CLIENT_INSTALL_PATH"] = SteamLibrary.FindSteamFolder() ?? "";
        startInfo.Environment["SteamAppId"] = SteamLibrary.AppId;
        startInfo.Environment["SteamGameId"] = SteamLibrary.AppId;

        Process.Start(startInfo);
    }

    private static string? FindToolsFolder(HeroicGame? heroicGame)
    {
        if (heroicGame is not null)
            return HeroicLibrary.GetToolsFolder(heroicGame);

        string? steamFolder = SteamLibrary.FindSteamFolder();
        return steamFolder is null ? null : SteamLibrary.GetToolsFolder(steamFolder);
    }

    private static string GetPrefixFolder(string gameFolder)
    {
        string? steamAppsFolder = Path.GetDirectoryName(Path.GetDirectoryName(gameFolder));
        if (Path.GetFileName(steamAppsFolder) == "steamapps")
            return Path.Combine(steamAppsFolder!, "compatdata", SteamLibrary.AppId);

        return Path.Combine(LauncherFolders.Data, "prefix");
    }

    private static string? FindExecutable(string? gameFolder)
    {
        if (gameFolder is null)
            return null;

        return GameFileNames
            .Select(name => Path.Combine(gameFolder, name))
            .FirstOrDefault(File.Exists);
    }
}
