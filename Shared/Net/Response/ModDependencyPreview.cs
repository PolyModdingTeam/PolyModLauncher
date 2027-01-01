using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class ModDependencyPreview
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("preview_url")]
    public string? PreviewUrl { get; set; }
}
