namespace PolyModLauncher.Core;

public sealed class AndroidPlatform : IPlatform
{
    public string ExecutableFilterName => "Package";
    public PlatformSubtype Subtype => PlatformSubtype.None;
    public IReadOnlyList<string> ExecutableExtensions => new[] { "apk" };

    public bool IsInstalled(string? executablePath) =>
        throw new NotImplementedException();

    public Task PlayAsync(string executablePath) =>
        throw new NotImplementedException();

    public Task InstallAsync(string executablePath) =>
        throw new NotImplementedException();

    public Task UninstallAsync(string executablePath) =>
        throw new NotImplementedException();
}