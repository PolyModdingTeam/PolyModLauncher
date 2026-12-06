using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class RegisterRequest
{
    [JsonPropertyName("username")]
    public required string Username { get; init; }

    [JsonPropertyName("password")]
    public required string Password { get; init; }

    [JsonPropertyName("h_captcha_response")]
    public required string HCaptchaResponse { get; init; }
}
