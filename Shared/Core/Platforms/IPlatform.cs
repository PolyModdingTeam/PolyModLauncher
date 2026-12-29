namespace PolyModLauncher.Core;

public interface IPlatform
{
    string ExecutableFilterName { get; }
    PlatformSubtype Subtype { get; }
    IReadOnlyList<string> ExecutableExtensions { get; }
    bool IsMobile { get; }
    bool CanPickGame { get; }
    bool HasStoreLaunch { get; }
    bool CanUpdateItself { get; }

    IReadOnlyList<InstalledGame> FindGames();
    string? FindGame();
    string? GetGameFolder(string? executablePath);
    string GetUserFolder(string? executablePath);
    bool NeedsWindowsVersion(string? executablePath);
    Task SwitchToWindowsVersionAsync(string executablePath, IProgress<InstallProgress> progress);
    bool IsGameRunning(string? executablePath);
    Task StopGameAsync(string? executablePath);
    void OpenUrl(string url);

    bool IsInstalled(string? executablePath);
    bool IsLoaderEnabled(string? executablePath);
    void SetLoaderEnabled(string? executablePath, bool enabled);
    Task PlayAsync(string executablePath);
    Task InstallAsync(string executablePath, IProgress<InstallProgress> progress);
    Task UninstallAsync(string executablePath);
    Task InstallPluginOnlyAsync(string executablePath, IProgress<InstallProgress> progress);
    Task UninstallPluginOnlyAsync(string executablePath);
    Task<IReadOnlyList<PolyModVersion>> GetCompatibleVersionsAsync(string executablePath);
    Task<string?> GetInstalledGameVersionAsync(string executablePath);
    string? GetInstalledPolyModVersion(string? executablePath);

    Task<string?> FindNewVersionAsync();
    Task ApplyUpdateAndRestartAsync();
}
