using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class MessageResponse
{
    [JsonPropertyName("message")] public string Message { get; set; } = "";
}

public sealed class UploadModResponse
{
    [JsonPropertyName("message")] public string Message { get; set; } = "";
    [JsonPropertyName("mod_id")] public string ModId { get; set; } = "";
    [JsonPropertyName("mod_name")] public string ModName { get; set; } = "";
    [JsonPropertyName("version")] public string? Version { get; set; }
    [JsonPropertyName("filename")] public string? Filename { get; set; }
    [JsonPropertyName("file_size")] public long? FileSize { get; set; }
}
