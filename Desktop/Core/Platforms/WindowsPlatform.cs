using System.Diagnostics;

namespace PolyModLauncher.Core;

public sealed class WindowsPlatform : DesktopPlatform
{
    private const int SteamAppId = 874390;
    private const string EpicAppId = "c28a4972ae574f27af0304e6ac625009%3A8325b3ee3dfa48feb553fbe3175d3971%3A3ce838d7a25c49368a22918b56e88f2a";
    private const string SteamLaunchUri = "steam://rungameid/874390";
    private const string EpicLaunchUri = "com.epicgames.launcher://apps/" + EpicAppId + "?action=launch&silent=true";

    protected override string ManifestPlatformKey => "win";
    protected override string LoaderFileName => "winhttp.dll";

    public override string ExecutableFilterName => "Executable";
    public override IReadOnlyList<string> ExecutableExtensions => new[] { "exe" };
    public override PlatformSubtype Subtype => DetectSubtype(Settings.ExecutablePath);

    public override Task PlayAsync(string executablePath)
    {
        if (Settings.UseStoreLaunch)
        {
            string launchUri = Subtype == PlatformSubtype.Epic ? EpicLaunchUri : SteamLaunchUri;
            Process.Start(new ProcessStartInfo(launchUri) { UseShellExecute = true });
            return Task.CompletedTask;
        }

        Process.Start(new ProcessStartInfo(executablePath) { UseShellExecute = true });
        return Task.CompletedTask;
    }

    private static PlatformSubtype DetectSubtype(string? executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath))
            return PlatformSubtype.Steam;

        string? gameFolder = Path.GetDirectoryName(executablePath);
        return gameFolder is not null && File.Exists(Path.Combine(gameFolder, "EOSBootstrapper.exe"))
            ? PlatformSubtype.Epic
            : PlatformSubtype.Steam;
    }
}
