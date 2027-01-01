using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class ModVersionsResponse
{
    [JsonPropertyName("mod_id")] public string ModId { get; set; } = "";
    [JsonPropertyName("current_version")] public string? CurrentVersion { get; set; }
    [JsonPropertyName("versions")] public List<string> Versions { get; set; } = new();
}
