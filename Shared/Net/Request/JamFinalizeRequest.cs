using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class JamFinalizeRequest
{
    [JsonPropertyName("entry_ids")] public List<int>? EntryIds { get; init; }
}
