using PolyModLauncher.Core;

namespace PolyModLauncher;

public static class DesktopPlatformConfiguration
{
    public static void Configure()
    {
        if (OperatingSystem.IsWindows())
        {
            Platforms.Configure(new WindowsPlatform());
            ModFileType.Register();
            return;
        }

        if (OperatingSystem.IsLinux())
        {
            Platforms.Configure(new LinuxPlatform());
            return;
        }

        throw new PlatformNotSupportedException("Only Windows and Linux desktop hosts are supported.");
    }
}
