using System;
using System.Text.Json.Serialization;

namespace PolyModLauncher.Models;

public class Review
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("user_id")]
    public string UserId { get; set; } = default!;

    [JsonPropertyName("mod_id")]
    public string ModId { get; set; } = default!;

    [JsonPropertyName("rating")]
    public int Rating { get; set; }

    [JsonPropertyName("comment")]
    public string Comment { get; set; } = default!;

    [JsonPropertyName("updated_at")]
    public DateTime UpdatedAt { get; set; }
}
