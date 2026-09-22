using System.Text.Json.Serialization;

namespace PolyModLauncher.Core;

public sealed record PolyModVersion(
    string Version,
    string PolytopiaVersion,
    string BepinexZip,
    string PolymodDll,
    string AdditionalZip)
{
    public override string ToString()
    {
        return Version;
    }
}

internal sealed class VersionManifestEntry
{
    [JsonPropertyName("polytopiaVersion")]
    public string PolytopiaVersion { get; set; } = "";

    [JsonPropertyName("platforms")]
    public List<VersionManifestPlatform> Platforms { get; set; } = new();
}

internal sealed class VersionManifestPlatform
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("bepinexZip")]
    public string BepinexZip { get; set; } = "";

    [JsonPropertyName("polymodDll")]
    public string PolymodDll { get; set; } = "";

    [JsonPropertyName("additionalZip")]
    public string AdditionalZip { get; set; } = "";
}