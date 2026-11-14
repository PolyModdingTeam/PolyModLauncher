namespace PolyModLauncher.Net;

public sealed class BackendOptions
{
    public required string BaseUrl { get; init; }
    public string? ApiKey { get; init; }
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(15);
}
