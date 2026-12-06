using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class AddCoOwnerRequest
{
    [JsonPropertyName("username")] public required string Username { get; init; }
}
