using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class CurrentJamResponse
{
    [JsonPropertyName("jam")] public Jam? Jam { get; set; }
}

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

public sealed class JamWinner
{
    [JsonPropertyName("place")] public int Place { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("author")] public string Author { get; set; } = "";
    [JsonPropertyName("votes")] public int Votes { get; set; }
}

public sealed class JamEntriesResponse
{
    [JsonPropertyName("entries")] public List<JamEntry> Entries { get; set; } = new();
    [JsonPropertyName("phase")] public string? Phase { get; set; }
}

public sealed class JamSubmissionResponse
{
    [JsonPropertyName("message")] public string Message { get; set; } = "";
    [JsonPropertyName("entry")] public JamEntry? Entry { get; set; }
}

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

public sealed class MyJamVoteResponse
{
    [JsonPropertyName("entry_id")] public int? EntryId { get; set; }
}
