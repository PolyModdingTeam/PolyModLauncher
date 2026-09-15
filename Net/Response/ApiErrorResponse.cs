using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class ApiErrorResponse
{
    [JsonPropertyName("detail")]
    public string? Detail { get; set; }
}
