using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class MessageResponse
{
    [JsonPropertyName("message")] public string Message { get; set; } = "";
}
