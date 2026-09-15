using System.Text.Json;
using System.Text.Json.Serialization;
using PolyModLauncher.Net;

namespace PolyModLauncher.Core;

public sealed class AuthSession
{
    private static readonly string StorePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "PolyModLauncher", "session.json");

    public string? AccessToken { get; private set; }
    public MeResponse? Me { get; private set; }
    public bool IsLoggedIn => AccessToken is not null;

    public async Task SetSessionAsync(BackendClient backend, string accessToken, bool persist)
    {
        AccessToken = accessToken;
        backend.SetBearerToken(accessToken);
        Me = await backend.GetAsync<MeResponse>("me");
        if (persist)
            Save();
    }

    public void Clear(BackendClient backend)
    {
        AccessToken = null;
        Me = null;
        backend.SetBearerToken(null);

        try { File.Delete(StorePath); } catch (IOException) { }
    }

    public async Task<bool> TryRestoreAsync(BackendClient backend)
    {
        if (!File.Exists(StorePath))
            return false;

        try
        {
            var json = await File.ReadAllTextAsync(StorePath);
            var saved = JsonSerializer.Deserialize<SavedSession>(json);
            if (saved is null || string.IsNullOrWhiteSpace(saved.AccessToken))
                return false;

            backend.SetBearerToken(saved.AccessToken);

            var me = await backend.GetAsync<MeResponse>("me");
            if (me is null)
                return false;

            AccessToken = saved.AccessToken;
            Me = me;
            return true;
        }
        catch
        {
            backend.SetBearerToken(null);
            return false;
        }
    }

    private void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(StorePath)!;
            Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(new SavedSession(AccessToken));
            File.WriteAllText(StorePath, json);
        }
        catch (IOException)
        {}
    }

    private sealed record SavedSession(string? AccessToken);
    public sealed class MeResponse
    {
        [JsonPropertyName("username")]
        public string Username { get; set; } = "";

        [JsonPropertyName("icon")]
        public string IconUrl { get; set; } = "";

        [JsonPropertyName("role")]
        public string Role { get; set; } = "";

        [JsonPropertyName("is_admin")]
        public bool IsAdmin { get; set; } = false;

        [JsonPropertyName("plan")]
        public string Plan { get; set; } = "";

        [JsonPropertyName("plan_interval")]
        public string PlanInterval { get; set; } = "";

        [JsonPropertyName("plan_status")]
        public string PlanStatus { get; set; } = "";
    }
}
