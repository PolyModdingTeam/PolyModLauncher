using System.Text.Json.Serialization;

namespace PolyModLauncher.Net;

public sealed class JamWinner
{
    [JsonPropertyName("place")] public int Place { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("author")] public string Author { get; set; } = "";
    [JsonPropertyName("votes")] public int Votes { get; set; }
}
