using System.Diagnostics;

namespace PolyModLauncher.Core;

public sealed class LinuxPlatform : IPlatform
{
    public string ExecutableFilterName => "Executable";
    public PlatformSubtype Subtype => PlatformSubtype.None;
    public IReadOnlyList<string> ExecutableExtensions => new[] { "AppImage", "sh", "" };

    public bool IsInstalled(string? executablePath) =>
        !string.IsNullOrWhiteSpace(executablePath) && File.Exists(executablePath);

    public Task PlayAsync(string executablePath)
    {
        Process.Start(new ProcessStartInfo(executablePath) { UseShellExecute = true });
        return Task.CompletedTask;
    }

    public Task InstallAsync(string executablePath) => PlayAsync(executablePath);

    public Task UninstallAsync(string executablePath) => Task.CompletedTask;
}