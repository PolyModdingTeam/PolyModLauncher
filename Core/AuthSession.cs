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
    public string? Username { get; private set; }
    public bool IsLoggedIn => AccessToken is not null;

    public void SetSession(BackendClient backend, string accessToken, string username, bool persist)
    {
        AccessToken = accessToken;
        Username = username;
        backend.SetBearerToken(accessToken);

        if (persist)
            Save();
    }

    public void Clear(BackendClient backend)
    {
        AccessToken = null;
        Username = null;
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
            Username = me.Username;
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
    private sealed class MeResponse
    {
        [JsonPropertyName("username")]
        public string Username { get; set; } = "";
    }
}
