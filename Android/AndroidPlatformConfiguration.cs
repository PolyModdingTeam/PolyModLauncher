using PolyModLauncher.Core;

namespace PolyModLauncher;

public static class AndroidPlatformConfiguration
{
    public static void Configure()
    {
        Platforms.Configure(new AndroidPlatform());
    }
}