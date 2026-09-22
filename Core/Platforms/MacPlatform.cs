using System.Diagnostics;

namespace PolyModLauncher.Core;

public sealed class MacPlatform : IPlatform
{
    public string ExecutableFilterName
    {
        get { return "Application"; }
    }

    public PlatformSubtype Subtype
    {
        get { return PlatformSubtype.None; }
    }

    public IReadOnlyList<string> ExecutableExtensions
    {
        get { return new[] { "app" }; }
    }

    public bool IsInstalled(string? executablePath)
    {
        return !string.IsNullOrWhiteSpace(executablePath) && Directory.Exists(executablePath);
    }

    public Task PlayAsync(string executablePath)
    {
        return RunAsync("open", $"\"{executablePath}\"");
    }

    public Task InstallAsync(string executablePath)
    {
        return RunAsync("open", $"\"{executablePath}\"");
    }

    public Task UninstallAsync(string executablePath)
    {
        return Task.CompletedTask;
    }

    private static Task RunAsync(string cmd, string args)
    {
        Process.Start(new ProcessStartInfo(cmd, args) { UseShellExecute = false });
        return Task.CompletedTask;
    }
}