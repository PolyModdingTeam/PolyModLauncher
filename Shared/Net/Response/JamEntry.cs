using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class JamEntry
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("description")] public string? Description { get; set; }
    [JsonPropertyName("author")] public string Author { get; set; } = "";
    [JsonPropertyName("author_icon")] public string? AuthorIcon { get; set; }
    [JsonPropertyName("preview_url")] public string? PreviewUrl { get; set; }
    [JsonPropertyName("votes")] public int Votes { get; set; }
    [JsonPropertyName("file_size")] public long? FileSize { get; set; }
    [JsonPropertyName("pending_file_size")] public long? PendingFileSize { get; set; }
    [JsonPropertyName("is_verified")] public bool IsVerified { get; set; }
    [JsonPropertyName("has_pending")] public bool HasPending { get; set; }
    [JsonPropertyName("created_at")] public DateTime? CreatedAt { get; set; }
}
