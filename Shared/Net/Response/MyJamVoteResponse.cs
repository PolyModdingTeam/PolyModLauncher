using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class MyJamVoteResponse
{
    [JsonPropertyName("entry_id")] public int? EntryId { get; set; }
}
