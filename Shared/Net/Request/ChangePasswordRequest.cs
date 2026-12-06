using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class ChangePasswordRequest
{
    [JsonPropertyName("current_password")] public required string CurrentPassword { get; init; }
    [JsonPropertyName("new_password")] public required string NewPassword { get; init; }
}
