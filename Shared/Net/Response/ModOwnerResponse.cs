using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class ModOwnersResponse
{
    [JsonPropertyName("mod_id")] public string ModId { get; set; } = "";
    [JsonPropertyName("primary_owner_id")] public string PrimaryOwnerId { get; set; } = "";
    [JsonPropertyName("co_owners")] public List<Owner> CoOwners { get; set; } = new();
}

public sealed class Owner
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("icon")] public string? Icon { get; set; }
}
