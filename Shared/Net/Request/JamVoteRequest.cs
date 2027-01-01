using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class JamVoteRequest
{
    [JsonPropertyName("entry_id")] public int EntryId { get; init; }
}
