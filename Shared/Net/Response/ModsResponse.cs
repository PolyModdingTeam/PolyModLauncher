using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class ModsResponse
{
    [JsonPropertyName("mods")]
    public List<Mod> Mods { get; set; } = new();

    [JsonPropertyName("total")]
    public int Total { get; set; }

    [JsonPropertyName("page")]
    public int Page { get; set; }

    [JsonPropertyName("page_size")]
    public int PageSize { get; set; }
}
