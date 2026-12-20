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

    public bool IsLoaderEnabled(string? executablePath)
    {
        return false;
    }

    public void SetLoaderEnabled(string? executablePath, bool enabled)
    {
    }

    public Task PlayAsync(string executablePath)
    {
        throw new NotImplementedException();
    }

    public Task InstallAsync(string executablePath, IProgress<InstallProgress> progress)
    {
        throw new NotImplementedException();
    }

    public Task UninstallAsync(string executablePath)
    {
        throw new NotImplementedException();
    }

    public Task InstallPluginOnlyAsync(string executablePath, IProgress<InstallProgress> progress)
    {
        throw new NotImplementedException();
    }

    public Task UninstallPluginOnlyAsync(string executablePath)
    {
        throw new NotImplementedException();
    }

    public Task<IReadOnlyList<PolyModVersion>> GetCompatibleVersionsAsync(string executablePath)
    {
        throw new NotImplementedException();
    }

    public Task<string?> GetInstalledGameVersionAsync(string executablePath)
    {
        throw new NotImplementedException();
    }

    public string? GetInstalledPolyModVersion(string? executablePath)
    {
        throw new NotImplementedException();
    }

    public Task<string?> FindNewVersionAsync()
    {
        return Task.FromResult<string?>(null);
    }

    public Task ApplyUpdateAndRestartAsync()
    {
        return Task.CompletedTask;
    }
}
