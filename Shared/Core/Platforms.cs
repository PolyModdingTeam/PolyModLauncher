namespace PolyModLauncher.Core;

public static class Platforms
{
    public static IPlatform Current { get; private set; } = UnconfiguredPlatform.Instance;

    public static void Configure(IPlatform platform)
    {
        ArgumentNullException.ThrowIfNull(platform);
        Current = platform;
    }

    private sealed class UnconfiguredPlatform : IPlatform
    {
        public static readonly UnconfiguredPlatform Instance = new();

        private const string Message = "The host platform has not been configured.";

        public string ExecutableFilterName => throw new InvalidOperationException(Message);
        public PlatformSubtype Subtype => throw new InvalidOperationException(Message);
        public IReadOnlyList<string> ExecutableExtensions => throw new InvalidOperationException(Message);
        public bool IsMobile => false;
        public bool CanPickGame => false;
        public bool HasStoreLaunch => false;
        public bool CanUpdateItself => false;

        public IReadOnlyList<InstalledGame> FindGames() => Array.Empty<InstalledGame>();
        public string? FindGame() => null;
        public string? GetGameFolder(string? executablePath) => null;
        public string GetUserFolder(string? executablePath) => throw new InvalidOperationException(Message);
        public bool NeedsWindowsVersion(string? executablePath) => false;
        public Task SwitchToWindowsVersionAsync(string executablePath, IProgress<InstallProgress> progress) => throw new InvalidOperationException(Message);
        public bool IsGameRunning(string? executablePath) => false;
        public Task StopGameAsync(string? executablePath) => Task.CompletedTask;
        public void OpenUrl(string url) => throw new InvalidOperationException(Message);

        public bool IsInstalled(string? executablePath) => false;
        public bool IsLoaderEnabled(string? executablePath) => false;
        public void SetLoaderEnabled(string? executablePath, bool enabled) { }
        public Task PlayAsync(string executablePath) => throw new InvalidOperationException(Message);
        public Task InstallAsync(string executablePath, IProgress<InstallProgress> progress) => throw new InvalidOperationException(Message);
        public Task UninstallAsync(string executablePath) => throw new InvalidOperationException(Message);
        public Task InstallPluginOnlyAsync(string executablePath, IProgress<InstallProgress> progress) => throw new InvalidOperationException(Message);
        public Task UninstallPluginOnlyAsync(string executablePath) => throw new InvalidOperationException(Message);
        public Task<IReadOnlyList<PolyModVersion>> GetCompatibleVersionsAsync(string executablePath) => throw new InvalidOperationException(Message);
        public Task<string?> GetInstalledGameVersionAsync(string executablePath) => throw new InvalidOperationException(Message);
        public string? GetInstalledPolyModVersion(string? executablePath) => null;
        public Task<string?> FindNewVersionAsync() => Task.FromResult<string?>(null);
        public Task ApplyUpdateAndRestartAsync() => Task.CompletedTask;
    }
}
