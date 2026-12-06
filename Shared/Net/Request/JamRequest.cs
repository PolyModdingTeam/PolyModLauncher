using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class JamVoteRequest
{
    [JsonPropertyName("entry_id")] public int EntryId { get; init; }
}

public sealed class JamCreateRequest
{
    [JsonPropertyName("theme")] public required string Theme { get; init; }
    [JsonPropertyName("description")] public string? Description { get; init; }
    [JsonPropertyName("submissions_open_at")] public DateTime SubmissionsOpenAt { get; init; }
    [JsonPropertyName("submissions_close_at")] public DateTime SubmissionsCloseAt { get; init; }
    [JsonPropertyName("voting_close_at")] public DateTime VotingCloseAt { get; init; }
}

public sealed class JamUpdateRequest
{
    [JsonPropertyName("theme")] public string? Theme { get; init; }
    [JsonPropertyName("description")] public string? Description { get; init; }
    [JsonPropertyName("submissions_open_at")] public DateTime? SubmissionsOpenAt { get; init; }
    [JsonPropertyName("submissions_close_at")] public DateTime? SubmissionsCloseAt { get; init; }
    [JsonPropertyName("voting_close_at")] public DateTime? VotingCloseAt { get; init; }
}

public sealed class JamFinalizeRequest
{
    [JsonPropertyName("entry_ids")] public List<int>? EntryIds { get; init; }
}
