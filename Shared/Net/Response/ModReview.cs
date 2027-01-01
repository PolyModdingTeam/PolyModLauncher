using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class ModReview
{
    [JsonPropertyName("user_id")]
    public string UserId { get; set; } = "";

    [JsonPropertyName("user_icon")]
    public string? UserIcon { get; set; }

    [JsonPropertyName("rating")]
    public int Rating { get; set; }

    [JsonPropertyName("comment")]
    public string? Comment { get; set; }
}
