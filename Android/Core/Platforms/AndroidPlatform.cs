namespace PolyModLauncher.Core;

public sealed class AndroidPlatform : IPlatform
{
    public string ExecutableFilterName
    {
        get { return "Package"; }
    }

    public PlatformSubtype Subtype
    {
        get { return PlatformSubtype.None; }
    }

    public IReadOnlyList<string> ExecutableExtensions
    {
        get { return new[] { "apk" }; }
    }

    public bool IsInstalled(string? executablePath)
    {
        throw new NotImplementedException();
    }

    public Task PlayAsync(string executablePath)
    {
        throw new NotImplementedException();
    }

    public Task InstallAsync(string executablePath)
    {
        throw new NotImplementedException();
    }

    public Task UninstallAsync(string executablePath)
    {
        throw new NotImplementedException();
    }
}