using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class DenyVersionRequest
{
    [JsonPropertyName("reason")] public string? Reason { get; init; }
}
