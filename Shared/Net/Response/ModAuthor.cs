using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class ModAuthor
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";
}
