using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class ModTag
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("color")]
    public string? Color { get; set; }

    [JsonPropertyName("icon")]
    public string? Icon { get; set; }
}

public sealed class Mod
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("downloads_count")]
    public int DownloadsCount { get; set; }

    [JsonPropertyName("tags")]
    public List<ModTag> Tags { get; set; } = new();

    [JsonPropertyName("preview_url")]
    public string? PreviewUrl { get; set; }

    [JsonPropertyName("owner_icon")]
    public string? OwnerIcon { get; set; }

    [JsonIgnore]
    public bool IsInstalled { get; set; }
    [JsonIgnore]
    public string Checksum { get; set; } = "";
}

public sealed class ModsReponse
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
