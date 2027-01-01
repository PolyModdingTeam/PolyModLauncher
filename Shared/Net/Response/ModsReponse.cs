using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class ModTag
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("color")]
    public string? Color { get; set; }

    [JsonPropertyName("icon")]
    public string? Icon { get; set; }
}

public sealed class ModAuthor
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";
}

public sealed class ModDependency
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("min")]
    public string? Min { get; set; }

    [JsonPropertyName("max")]
    public string? Max { get; set; }

    [JsonPropertyName("required")]
    public bool Required { get; set; } = true;

    [JsonPropertyName("mod")]
    public ModDependencyPreview? Preview { get; set; }
}

public sealed class ModDependencyPreview
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("preview_url")]
    public string? PreviewUrl { get; set; }
}

public sealed class ModReview
{
    [JsonPropertyName("user_id")]
    public string UserId { get; set; } = "";

    [JsonPropertyName("user_icon")]
    public string? UserIcon { get; set; }

    [JsonPropertyName("rating")]
    public int Rating { get; set; }

    [JsonPropertyName("comment")]
    public string? Comment { get; set; }
}

public sealed class ModFileVersion
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = "";

    [JsonPropertyName("changelog")]
    public string? Changelog { get; set; }

    [JsonPropertyName("dependencies")]
    public List<ModDependency> Dependencies { get; set; } = new();

    [JsonPropertyName("is_verified")]
    public bool IsVerified { get; set; }

    [JsonPropertyName("file_size")]
    public long? FileSize { get; set; }

    [JsonPropertyName("downloads_count")]
    public int DownloadsCount { get; set; }

    [JsonPropertyName("created_at")]
    public DateTime? CreatedAt { get; set; }
}

public sealed class Mod
{
    private const string DiscordGuildId = "1186596661150089297";

    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("downloads_count")]
    public int DownloadsCount { get; set; }

    [JsonPropertyName("tags")]
    public List<ModTag> Tags { get; set; } = new();

    [JsonPropertyName("preview_url")]
    public string? PreviewUrl { get; set; }

    [JsonPropertyName("owner_icon")]
    public string? OwnerIcon { get; set; }

    [JsonPropertyName("owner_id")]
    public string? OwnerId { get; set; }

    [JsonPropertyName("source_code_url")]
    public string? SourceCodeUrl { get; set; }

    [JsonPropertyName("discord_thread_id")]
    public string? DiscordThreadId { get; set; }

    [JsonPropertyName("created_at")]
    public DateTime? CreatedAt { get; set; }

    [JsonPropertyName("updated_at")]
    public DateTime? UpdatedAt { get; set; }

    [JsonPropertyName("authors")]
    public List<ModAuthor> Authors { get; set; } = new();

    [JsonPropertyName("reviews")]
    public List<ModReview> Reviews { get; set; } = new();

    [JsonPropertyName("versions")]
    public List<ModFileVersion> Versions { get; set; } = new();

    [JsonIgnore]
    public ModFileVersion? LatestVerifiedVersion
    {
        get { return Versions.FirstOrDefault(version => version.IsVerified); }
    }

    [JsonIgnore]
    public double AverageRating
    {
        get { return Reviews.Count == 0 ? 0 : Math.Round(Reviews.Average(review => review.Rating), 1); }
    }

    [JsonIgnore]
    public string? DiscordLink
    {
        get
        {
            return string.IsNullOrWhiteSpace(DiscordThreadId)
                ? null
                : $"https://discord.com/channels/{DiscordGuildId}/{DiscordThreadId}";
        }
    }

    [JsonIgnore]
    public bool IsInstalled { get; set; }
    [JsonIgnore]
    public string Checksum { get; set; } = "";
}

public sealed class ModsReponse
{
    [JsonPropertyName("mods")]
    public List<Mod> Mods { get; set; } = new();

    [JsonPropertyName("total")]
    public int Total { get; set; }

    [JsonPropertyName("page")]
    public int Page { get; set; }

    [JsonPropertyName("page_size")]
    public int PageSize { get; set; }
}
