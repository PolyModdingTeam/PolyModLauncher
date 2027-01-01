using System.Text.Json.Serialization;

namespace PolyModLauncher.PolyMod;

public sealed class VersionManifestEntry
{
    [JsonPropertyName("polytopiaVersion")]
    public string PolytopiaVersion { get; set; } = "";

    [JsonPropertyName("platforms")]
    public List<VersionManifestPlatform> Platforms { get; set; } = new();
}
