using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class ModTag
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("color")]
    public string? Color { get; set; }

    [JsonPropertyName("icon")]
    public string? Icon { get; set; }
}
