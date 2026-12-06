using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class TransferOwnershipRequest
{
    [JsonPropertyName("new_owner_username")] public required string NewOwnerUsername { get; init; }
}
