using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class ModVersionsResponse
{
    [JsonPropertyName("mod_id")] public string ModId { get; set; } = "";
    [JsonPropertyName("current_version")] public string? CurrentVersion { get; set; }
    [JsonPropertyName("versions")] public List<string> Versions { get; set; } = new();
}
public sealed class ModVersion
{
    [JsonPropertyName("version")] public string Version { get; set; } = "";
    [JsonPropertyName("is_verified")] public bool IsVerified { get; set; }
    [JsonPropertyName("file_size")] public long? FileSize { get; set; }
    [JsonPropertyName("downloads_count")] public int DownloadsCount { get; set; }
    [JsonPropertyName("created_at")] public DateTime? CreatedAt { get; set; }
}
