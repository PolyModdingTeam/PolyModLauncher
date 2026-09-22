namespace PolyModLauncher.Core;

public interface IPlatform
{
    string ExecutableFilterName { get; }
    PlatformSubtype Subtype { get; }
    IReadOnlyList<string> ExecutableExtensions { get; }

    bool IsInstalled(string? executablePath);
    Task PlayAsync(string executablePath);
    Task InstallAsync(string executablePath);
    Task UninstallAsync(string executablePath);
}

public interface IVersionProvider
{
    Task<IReadOnlyList<PolyModVersion>> GetCompatibleVersionsAsync(string executablePath);
}