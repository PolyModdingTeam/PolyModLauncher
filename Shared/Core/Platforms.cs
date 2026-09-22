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

        public string ExecutableFilterName => throw new InvalidOperationException("The host platform has not been configured.");
        public PlatformSubtype Subtype => throw new InvalidOperationException("The host platform has not been configured.");
        public IReadOnlyList<string> ExecutableExtensions => throw new InvalidOperationException("The host platform has not been configured.");

        public bool IsInstalled(string? executablePath) => throw new InvalidOperationException("The host platform has not been configured.");
        public Task PlayAsync(string executablePath) => throw new InvalidOperationException("The host platform has not been configured.");
        public Task InstallAsync(string executablePath) => throw new InvalidOperationException("The host platform has not been configured.");
        public Task UninstallAsync(string executablePath) => throw new InvalidOperationException("The host platform has not been configured.");
    }
}