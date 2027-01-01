using System.Text.Json.Serialization;

namespace PolyModLauncher.PolyMod;

public sealed class VersionManifestPlatform
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("subtype")]
    public string Subtype { get; set; } = "";

    [JsonPropertyName("bepinexZip")]
    public string BepinexZip { get; set; } = "";

    [JsonPropertyName("polymodDll")]
    public string PolymodDll { get; set; } = "";

    [JsonPropertyName("additionalZip")]
    public string AdditionalZip { get; set; } = "";
}
