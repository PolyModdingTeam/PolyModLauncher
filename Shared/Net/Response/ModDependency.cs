using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class ModDependency
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("min")]
    public string? Min { get; set; }

    [JsonPropertyName("max")]
    public string? Max { get; set; }

    [JsonPropertyName("required")]
    public bool Required { get; set; } = true;

    [JsonPropertyName("mod")]
    public ModDependencyPreview? Preview { get; set; }
}
