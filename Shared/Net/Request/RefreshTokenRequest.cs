using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class RefreshTokenRequest
{
    [JsonPropertyName("refresh_token")] public required string RefreshToken { get; init; }
}
