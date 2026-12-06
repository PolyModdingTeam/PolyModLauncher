using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class MeResponse
{
    [JsonPropertyName("username")] public string Username { get; set; } = "";
    [JsonPropertyName("icon")] public string? Icon { get; set; }
    [JsonPropertyName("role")] public string? Role { get; set; }
    [JsonPropertyName("is_admin")] public bool IsAdmin { get; set; }
    [JsonPropertyName("plan")] public string? Plan { get; set; }
    [JsonPropertyName("plan_interval")] public string? PlanInterval { get; set; }
    [JsonPropertyName("plan_status")] public string? PlanStatus { get; set; }
}
