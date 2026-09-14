namespace PolyModLauncher.Core;

public sealed class AndroidPlatform : IPlatform
{
    public string ExecutableFilterName => "Package";
    public IReadOnlyList<string> ExecutableExtensions => new[] { "apk" };

    public bool IsInstalled(string? executablePath) =>
        throw new NotSupportedException();

    public Task PlayAsync(string executablePath) =>
        throw new NotSupportedException();

    public Task InstallAsync(string executablePath) =>
        throw new NotSupportedException();
}