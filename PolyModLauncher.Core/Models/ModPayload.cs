using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace PolyModLauncher.Models;

public class ModPayload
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
