namespace PolyModLauncher.Core;

public interface IPlatform
{
    string ExecutableFilterName { get; }
    PlatformSubtype Subtype { get; }
    IReadOnlyList<string> ExecutableExtensions { get; }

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
