using System.Diagnostics;

namespace PolyModLauncher.Core;

public sealed class MacPlatform : IPlatform
{
    public string ExecutableFilterName => "Application";
    public PlatformSubtype Subtype => PlatformSubtype.None;
    public IReadOnlyList<string> ExecutableExtensions => new[] { "app" };

    public bool IsInstalled(string? executablePath) =>
        !string.IsNullOrWhiteSpace(executablePath) && Directory.Exists(executablePath);

    public Task PlayAsync(string executablePath) =>
        RunAsync("open", $"\"{executablePath}\"");

    public Task InstallAsync(string executablePath) =>
        RunAsync("open", $"\"{executablePath}\"");

    public Task UninstallAsync(string executablePath) => Task.CompletedTask;

    private static Task RunAsync(string cmd, string args)
    {
        Process.Start(new ProcessStartInfo(cmd, args) { UseShellExecute = false });
        return Task.CompletedTask;
    }
}