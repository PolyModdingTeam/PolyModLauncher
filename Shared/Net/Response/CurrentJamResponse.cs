using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class CurrentJamResponse
{
    [JsonPropertyName("jam")] public Jam? Jam { get; set; }
}
