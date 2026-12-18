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
    public string? RefreshToken { get; private set; }
    public MeResponse? Me { get; private set; }
    public bool IsLoggedIn
    {
        get
        {
            return AccessToken is not null;
        }
    }

    public async Task SetSessionAsync(BackendClient backend, TokenResponse token, bool persist)
    {
        AccessToken = token.AccessToken;
        RefreshToken = token.RefreshToken;
        backend.SetBearerToken(AccessToken);
        Me = await backend.GetAsync<MeResponse>("me");
        if (persist)
            Save();
    }

    public void Clear(BackendClient backend)
    {
        AccessToken = null;
        RefreshToken = null;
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
            string json = await File.ReadAllTextAsync(StorePath);
            SavedSession? saved = JsonSerializer.Deserialize<SavedSession>(json);
            if (saved is null || string.IsNullOrWhiteSpace(saved.AccessToken))
                return false;

            AccessToken = saved.AccessToken;
            RefreshToken = saved.RefreshToken;
            backend.SetBearerToken(saved.AccessToken);

            MeResponse? me = await backend.GetAsync<MeResponse>("me");
            if (me is null)
            {
                AccessToken = null;
                RefreshToken = null;
                backend.SetBearerToken(null);
                return false;
            }

            Me = me;
            return true;
        }
        catch
        {
            AccessToken = null;
            RefreshToken = null;
            Me = null;
            backend.SetBearerToken(null);
            return false;
        }
    }

    public async Task<bool> TryRefreshAsync(BackendClient backend, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(RefreshToken))
            return false;

        try
        {
            TokenResponse? token = await BackendApi.RefreshAsync(backend, RefreshToken, ct);
            if (token is null || string.IsNullOrWhiteSpace(token.AccessToken))
                return false;

            AccessToken = token.AccessToken;
            RefreshToken = token.RefreshToken ?? RefreshToken;
            backend.SetBearerToken(AccessToken);
            Save();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void Save()
    {
        try
        {
            string dir = Path.GetDirectoryName(StorePath)!;
            Directory.CreateDirectory(dir);
            string json = JsonSerializer.Serialize(new SavedSession(AccessToken, RefreshToken));
            File.WriteAllText(StorePath, json);
        }
        catch (IOException)
        { }
    }

    private sealed record SavedSession(string? AccessToken, string? RefreshToken);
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
