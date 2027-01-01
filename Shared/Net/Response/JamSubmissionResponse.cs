using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class JamSubmissionResponse
{
    [JsonPropertyName("message")] public string Message { get; set; } = "";
    [JsonPropertyName("entry")] public JamEntry? Entry { get; set; }
}
