using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class LoginRequest
{
    [JsonPropertyName("username")]
    public required string Username { get; init; }

    [JsonPropertyName("password")]
    public required string Password { get; init; }

    [JsonPropertyName("remember_me")]
    public bool RememberMe { get; init; }
}
