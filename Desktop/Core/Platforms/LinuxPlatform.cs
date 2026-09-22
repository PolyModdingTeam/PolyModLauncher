using System.Diagnostics;

namespace PolyModLauncher.Core;

public sealed class LinuxPlatform : IPlatform
{
    public string ExecutableFilterName
    {
        get { return "Executable"; }
    }

    public PlatformSubtype Subtype
    {
        get { return PlatformSubtype.None; }
    }

    public IReadOnlyList<string> ExecutableExtensions
    {
        get { return new[] { "AppImage", "sh", "" }; }
    }

    public bool IsInstalled(string? executablePath)
    {
        return !string.IsNullOrWhiteSpace(executablePath) && File.Exists(executablePath);
    }

    public Task PlayAsync(string executablePath)
    {
        Process.Start(new ProcessStartInfo(executablePath) { UseShellExecute = true });
        return Task.CompletedTask;
    }

    public Task InstallAsync(string executablePath)
    {
        return PlayAsync(executablePath);
    }

    public Task UninstallAsync(string executablePath)
    {
        return Task.CompletedTask;
    }
}