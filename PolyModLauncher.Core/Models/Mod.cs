using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace PolyModLauncher.Models;

public class Mod
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = default!;

    [JsonPropertyName("name")]
    public string Name { get; set; } = default!;

    [JsonPropertyName("description")]
    public string Description { get; set; } = default!;

    [JsonPropertyName("source_code_url")]
    public string? SourceCodeUrl { get; set; }

    [JsonPropertyName("discord_thread_id")]
    public long? DiscordThreadId { get; set; }

    [JsonPropertyName("downloads_count")]
    public int DownloadsCount { get; set; }

    [JsonPropertyName("authors")]
    public List<Author> Authors { get; set; } = new();

    [JsonPropertyName("owner_id")]
    public string OwnerId { get; set; } = default!;

    [JsonPropertyName("co_owners")]
    public List<string> CoOwners { get; set; } = new();

    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("updated_at")]
    public DateTime UpdatedAt { get; set; }

    [JsonPropertyName("tags")]
    public List<Tag> Tags { get; set; } = new();

    [JsonPropertyName("reviews")]
    public List<Review> Reviews { get; set; } = new();

    [JsonPropertyName("versions")]
    public List<ModVersion> Versions { get; set; } = new();

    [JsonPropertyName("owner_icon")]
    public string? OwnerIcon { get; set; }

    [JsonPropertyName("preview_url")]
    public string? PreviewUrl { get; set; }
}
