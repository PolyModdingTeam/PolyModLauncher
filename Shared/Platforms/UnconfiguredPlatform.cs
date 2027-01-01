using PolyModLauncher.Installation;
using PolyModLauncher.PolyMod;

namespace PolyModLauncher.Platforms;

internal sealed class UnconfiguredPlatform : IPlatform
{
    private const string Message = "The host platform has not been configured.";

    public bool IsMobile => false;
    public bool CanPickGame => false;
    public bool HasStoreLaunch => false;
    public bool CanUpdateItself => false;
    public void OpenUrl(string url) => throw new InvalidOperationException(Message);

    public GameStore Store => throw new InvalidOperationException(Message);
    public string ExecutableFilterName => throw new InvalidOperationException(Message);
    public IReadOnlyList<string> ExecutableExtensions => throw new InvalidOperationException(Message);
    public IReadOnlyList<InstalledGame> FindGames() => Array.Empty<InstalledGame>();
    public string? FindGame() => null;
    public string? GetGameFolder(string? executablePath) => null;
    public string GetUserFolder(string? executablePath) => throw new InvalidOperationException(Message);
    public Task<string?> GetGameVersionAsync(string executablePath) => throw new InvalidOperationException(Message);
    public bool NeedsWindowsVersion(string? executablePath) => false;
    public Task SwitchToWindowsVersionAsync(string executablePath, IProgress<InstallProgress> progress) => throw new InvalidOperationException(Message);

    public Task StartGameAsync(string executablePath) => throw new InvalidOperationException(Message);
    public bool IsGameRunning(string? executablePath) => false;
    public Task StopGameAsync(string? executablePath) => Task.CompletedTask;

    public Task<IReadOnlyList<PolyModVersion>> GetCompatibleVersionsAsync(string executablePath) => throw new InvalidOperationException(Message);
    public bool IsPolyModInstalled(string? executablePath) => false;
    public string? GetInstalledPolyModVersion(string? executablePath) => null;
    public Task InstallPolyModAsync(string executablePath, IProgress<InstallProgress> progress) => throw new InvalidOperationException(Message);
    public Task UninstallPolyModAsync(string executablePath) => throw new InvalidOperationException(Message);
    public Task InstallPluginOnlyAsync(string executablePath, IProgress<InstallProgress> progress) => throw new InvalidOperationException(Message);
    public Task UninstallPluginOnlyAsync(string executablePath) => throw new InvalidOperationException(Message);
    public bool IsLoaderEnabled(string? executablePath) => false;
    public void SetLoaderEnabled(string? executablePath, bool enabled) { }

    public Task<string?> FindLauncherUpdateAsync() => Task.FromResult<string?>(null);
    public Task InstallLauncherUpdateAsync() => Task.CompletedTask;
}
