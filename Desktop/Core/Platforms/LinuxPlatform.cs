using System.Diagnostics;

namespace PolyModLauncher.Core;

public sealed class LinuxPlatform : DesktopPlatform
{
    protected override string ManifestPlatformKey => "linux";
    protected override string LoaderFileName => "libdoorstop.so";

    public override string ExecutableFilterName => "Executable";
    public override IReadOnlyList<string> ExecutableExtensions => new[] { "AppImage", "sh", "" };
    public override PlatformSubtype Subtype => PlatformSubtype.None;

    public override Task PlayAsync(string executablePath)
    {
        string? gameFolder = ResolveGameFolder(executablePath);
        string scriptPath = gameFolder is null ? "" : Path.Combine(gameFolder, "run_bepinex.sh");

        if (gameFolder is not null && File.Exists(scriptPath) && IsLoaderEnabled(executablePath))
        {
            ProcessStartInfo scriptStartInfo = new("/bin/sh")
            {
                WorkingDirectory = gameFolder,
                UseShellExecute = false,
            };
            scriptStartInfo.ArgumentList.Add(scriptPath);
            scriptStartInfo.ArgumentList.Add(executablePath);

            Process.Start(scriptStartInfo);
            return Task.CompletedTask;
        }

        Process.Start(new ProcessStartInfo(executablePath) { UseShellExecute = true });
        return Task.CompletedTask;
    }
}
