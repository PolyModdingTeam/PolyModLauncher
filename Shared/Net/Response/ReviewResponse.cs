using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class ReviewResponse
{
    [JsonPropertyName("message")] public string Message { get; set; } = "";
    [JsonPropertyName("review")] public ReviewRead? Review { get; set; }
}

public sealed class ReviewRead
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("mod_id")] public string ModId { get; set; } = "";
    [JsonPropertyName("user_id")] public string UserId { get; set; } = "";
    [JsonPropertyName("rating")] public int Rating { get; set; }
    [JsonPropertyName("comment")] public string? Comment { get; set; }
    [JsonPropertyName("created_at")] public DateTime? CreatedAt { get; set; }
    [JsonPropertyName("updated_at")] public DateTime? UpdatedAt { get; set; }
}
