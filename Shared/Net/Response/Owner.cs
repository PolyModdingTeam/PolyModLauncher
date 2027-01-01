using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class Owner
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("icon")] public string? Icon { get; set; }
}
