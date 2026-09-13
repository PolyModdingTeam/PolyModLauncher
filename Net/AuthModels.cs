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

public sealed class LoginRequest
{
    [JsonPropertyName("username")]
    public required string Username { get; init; }

    [JsonPropertyName("password")]
    public required string Password { get; init; }

    [JsonPropertyName("remember_me")]
    public bool RememberMe { get; init; }
}

public sealed class TokenResponse
{
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = "";

    [JsonPropertyName("token_type")]
    public string TokenType { get; set; } = "";

    [JsonPropertyName("username")]
    public string Username { get; set; } = "";

    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; set; }
}

public sealed class ApiErrorBody
{
    [JsonPropertyName("detail")]
    public string? Detail { get; set; }
}
