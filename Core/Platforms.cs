namespace PolyModLauncher.Core;

public static class Platforms
{
    public static IPlatform Current { get; } = Create();

    private static IPlatform Create()
    {
        if (OperatingSystem.IsWindows()) return new WindowsPlatform();
        if (OperatingSystem.IsMacOS()) return new MacPlatform();
        if (OperatingSystem.IsLinux()) return new LinuxPlatform();
        if (OperatingSystem.IsAndroid()) return new AndroidPlatform();
        throw new PlatformNotSupportedException();
    }
}