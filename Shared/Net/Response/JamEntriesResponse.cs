using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class JamEntriesResponse
{
    [JsonPropertyName("entries")] public List<JamEntry> Entries { get; set; } = new();
    [JsonPropertyName("phase")] public string? Phase { get; set; }
}
