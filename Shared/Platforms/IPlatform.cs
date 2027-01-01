using PolyModLauncher.Installation;
using PolyModLauncher.PolyMod;

namespace PolyModLauncher.Platforms;

public interface IPlatform
{
    bool IsMobile { get; }
    bool CanPickGame { get; }
    bool HasStoreLaunch { get; }
    bool CanUpdateItself { get; }
    void OpenUrl(string url);

    GameStore Store { get; }
    string ExecutableFilterName { get; }
    IReadOnlyList<string> ExecutableExtensions { get; }
    IReadOnlyList<InstalledGame> FindGames();
    string? FindGame();
    string? GetGameFolder(string? executablePath);
    string GetUserFolder(string? executablePath);
    Task<string?> GetGameVersionAsync(string executablePath);
    bool NeedsWindowsVersion(string? executablePath);
    Task SwitchToWindowsVersionAsync(string executablePath, IProgress<InstallProgress> progress);

    Task StartGameAsync(string executablePath);
    bool IsGameRunning(string? executablePath);
    Task StopGameAsync(string? executablePath);

    Task<IReadOnlyList<PolyModVersion>> GetCompatibleVersionsAsync(string executablePath);
    bool IsPolyModInstalled(string? executablePath);
    string? GetInstalledPolyModVersion(string? executablePath);
    Task InstallPolyModAsync(string executablePath, IProgress<InstallProgress> progress);
    Task UninstallPolyModAsync(string executablePath);
    Task InstallPluginOnlyAsync(string executablePath, IProgress<InstallProgress> progress);
    Task UninstallPluginOnlyAsync(string executablePath);
    bool IsLoaderEnabled(string? executablePath);
    void SetLoaderEnabled(string? executablePath, bool enabled);

    Task<string?> FindLauncherUpdateAsync();
    Task InstallLauncherUpdateAsync();
}
