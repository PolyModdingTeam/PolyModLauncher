using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class ReviewResponse
{
    [JsonPropertyName("message")] public string Message { get; set; } = "";
    [JsonPropertyName("review")] public ReviewRead? Review { get; set; }
}
