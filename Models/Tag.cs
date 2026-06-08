using System.Text.Json.Serialization;

namespace PolyModLauncher.Models;

public class Tag
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = default!;

    [JsonPropertyName("icon")]
    public string Icon { get; set; } = default!;

    [JsonPropertyName("color")]
    public string Color { get; set; } = default!;
}
