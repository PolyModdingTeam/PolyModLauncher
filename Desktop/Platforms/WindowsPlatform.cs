using System.Diagnostics;
using PolyModLauncher.Core;

namespace PolyModLauncher.Platforms;

public sealed class WindowsPlatform : DesktopPlatform
{
    private const string EpicAppId = "c28a4972ae574f27af0304e6ac625009%3A8325b3ee3dfa48feb553fbe3175d3971%3A3ce838d7a25c49368a22918b56e88f2a";
    private const string EpicLaunchUri = "com.epicgames.launcher://apps/" + EpicAppId + "?action=launch&silent=true";

    public override IReadOnlyList<string> ExecutableExtensions => new[] { "exe" };

    public override Task StartGameAsync(string executablePath)
    {
        if (Settings.UseStoreLaunch)
        {
            string launchUri = Store == GameStore.Epic ? EpicLaunchUri : SteamLaunchUri;
            Process.Start(new ProcessStartInfo(launchUri) { UseShellExecute = true });
            return Task.CompletedTask;
        }

        Process.Start(new ProcessStartInfo(executablePath) { UseShellExecute = true });
        return Task.CompletedTask;
    }
}
