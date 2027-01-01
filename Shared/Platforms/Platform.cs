namespace PolyModLauncher.Platforms;

public static class Platform
{
    public static IPlatform Current { get; private set; } = new UnconfiguredPlatform();

    public static void Configure(IPlatform platform)
    {
        ArgumentNullException.ThrowIfNull(platform);
        Current = platform;
    }
}
