using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class ReviewRequest
{
    [JsonPropertyName("rating")] public int Rating { get; init; }
    [JsonPropertyName("comment")] public string? Comment { get; init; }
}
