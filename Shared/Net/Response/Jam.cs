using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class Jam
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("theme")] public string? Theme { get; set; }
    [JsonPropertyName("description")] public string? Description { get; set; }
    [JsonPropertyName("submissions_open_at")] public DateTime? SubmissionsOpenAt { get; set; }
    [JsonPropertyName("submissions_close_at")] public DateTime? SubmissionsCloseAt { get; set; }
    [JsonPropertyName("voting_close_at")] public DateTime? VotingCloseAt { get; set; }
    [JsonPropertyName("is_finalized")] public bool IsFinalized { get; set; }
    [JsonPropertyName("phase")] public string? Phase { get; set; }
    [JsonPropertyName("winners")] public List<JamWinner>? Winners { get; set; }
    [JsonPropertyName("created_at")] public DateTime? CreatedAt { get; set; }
}
