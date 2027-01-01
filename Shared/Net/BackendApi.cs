using System.Net.Http.Headers;

namespace PolyModLauncher.Net;

public static class BackendApi
{
    public static Task<Dictionary<string, string>?> HealthAsync(
        BackendClient backend, CancellationToken ct = default) =>
        backend.GetAsync<Dictionary<string, string>>("health", ct);

    public static async Task<TokenResponse?> LoginAsync(
        BackendClient backend, string username, string password, bool rememberMe = true, CancellationToken ct = default)
    {
        var token = await backend.PostAsync<LoginRequest, TokenResponse>(
            "login",
            new LoginRequest { Username = username, Password = password, RememberMe = rememberMe },
            ct);

        return token;
    }

    public static Task<TokenResponse?> RegisterAsync(
        BackendClient backend, string username, string password, string hCaptchaResponse,
        CancellationToken ct = default) =>
        backend.PostAsync<RegisterRequest, TokenResponse>(
            "register",
            new RegisterRequest
            {
                Username = username,
                Password = password,
                HCaptchaResponse = hCaptchaResponse,
            },
            ct);

    public static Task<TokenResponse?> RefreshAsync(
        BackendClient backend, string refreshToken, CancellationToken ct = default) =>
        backend.PostAsync<RefreshTokenRequest, TokenResponse>(
            "refresh", new RefreshTokenRequest { RefreshToken = refreshToken }, ct);

    public static Task<ModsResponse?> GetModsAsync(
        BackendClient backend, string? search = null, int page = 1,
        string? sort = null, string? tag = null, CancellationToken ct = default)
    {
        var path = $"mods?page={page}";
        if (!string.IsNullOrWhiteSpace(search))
            path += $"&search={Uri.EscapeDataString(search)}";
        if (!string.IsNullOrWhiteSpace(sort))
            path += $"&sort={Uri.EscapeDataString(sort)}";
        if (!string.IsNullOrWhiteSpace(tag))
            path += $"&tags={Uri.EscapeDataString(tag)}";
        return backend.GetAsync<ModsResponse>(path, ct);
    }

    public static Task<MeResponse?> GetAccountAsync(
        BackendClient backend, CancellationToken ct = default) =>
        backend.GetAsync<MeResponse>("me", ct);

    public static Task<List<Mod>?> GetMyModsAsync(
        BackendClient backend, CancellationToken ct = default) =>
        backend.GetAsync<List<Mod>>("me/mods", ct);

    public static Task<List<ModTag>?> GetTagsAsync(
        BackendClient backend, CancellationToken ct = default) =>
        backend.GetAsync<List<ModTag>>("tags", ct);

    public static async Task<UploadModResponse?> UploadModAsync(
        BackendClient backend,
        byte[] modFile,
        string modFileName,
        byte[] previewFile,
        string previewFileName,
        string? tags = null,
        string? sourceCodeUrl = null,
        string? discordThreadId = null,
        CancellationToken ct = default)
    {
        using MultipartFormDataContent form = new();
        using ByteArrayContent modContent = new(modFile);
        using ByteArrayContent previewContent = new(previewFile);
        modContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        previewContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(modContent, "file", modFileName);
        form.Add(previewContent, "preview", previewFileName);
        AddFormValue(form, "tags", tags);
        AddFormValue(form, "source_code_url", sourceCodeUrl);
        AddFormValue(form, "discord_thread_id", discordThreadId);

        return await backend.SendAsync<UploadModResponse>(HttpMethod.Post, "upload", form, ct);
    }

    private static void AddFormValue(MultipartFormDataContent form, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            form.Add(new StringContent(value), name);
    }

    public static Task<Mod?> GetModAsync(
        BackendClient backend, string modId, CancellationToken ct = default) =>
        backend.GetAsync<Mod>($"mods/{Uri.EscapeDataString(modId)}", ct);

    public static Task<ModVersionsResponse?> GetModVersionsAsync(
        BackendClient backend, string modId, CancellationToken ct = default) =>
        backend.GetAsync<ModVersionsResponse>(
            $"mods/{Uri.EscapeDataString(modId)}/versions", ct);

    public static Task<ReviewResponse?> ReviewModAsync(
        BackendClient backend, string modId, int rating, string? comment = null,
        CancellationToken ct = default) =>
        backend.PostAsync<ReviewRequest, ReviewResponse>(
            $"mods/{Uri.EscapeDataString(modId)}/reviews",
            new ReviewRequest { Rating = rating, Comment = comment },
            ct);

    public static Task<MessageResponse?> DeleteReviewAsync(
        BackendClient backend, string modId, CancellationToken ct = default) =>
        backend.SendAsync<MessageResponse>(
            HttpMethod.Delete,
            $"mods/{Uri.EscapeDataString(modId)}/reviews",
            null,
            ct);

    public static Task<ModOwnersResponse?> GetModOwnersAsync(
        BackendClient backend, string modId, CancellationToken ct = default) =>
        backend.GetAsync<ModOwnersResponse>(
            $"mods/{Uri.EscapeDataString(modId)}/owners", ct);

    public static Task<MessageResponse?> AddCoOwnerAsync(
        BackendClient backend, string modId, string username, CancellationToken ct = default) =>
        backend.PostAsync<AddCoOwnerRequest, MessageResponse>(
            $"mods/{Uri.EscapeDataString(modId)}/owners",
            new AddCoOwnerRequest { Username = username },
            ct);

    public static Task<MessageResponse?> LeaveModAsync(
        BackendClient backend, string modId, CancellationToken ct = default) =>
        backend.SendAsync<MessageResponse>(
            HttpMethod.Post,
            $"mods/{Uri.EscapeDataString(modId)}/leave",
            null,
            ct);

    public static Task<CurrentJamResponse?> GetCurrentJamAsync(
        BackendClient backend, CancellationToken ct = default) =>
        backend.GetAsync<CurrentJamResponse>("jams/current", ct);

    public static Task<JamEntriesResponse?> GetJamEntriesAsync(
        BackendClient backend, int jamId, CancellationToken ct = default) =>
        backend.GetAsync<JamEntriesResponse>($"jams/{jamId}/entries", ct);

    public static Task<MessageResponse?> VoteAsync(
        BackendClient backend, int jamId, int entryId, CancellationToken ct = default) =>
        backend.PostAsync<JamVoteRequest, MessageResponse>(
            $"jams/{jamId}/vote", new JamVoteRequest { EntryId = entryId }, ct);

    public static Task<MyJamVoteResponse?> GetMyVoteAsync(
        BackendClient backend, int jamId, CancellationToken ct = default) =>
        backend.GetAsync<MyJamVoteResponse>($"jams/{jamId}/vote/me", ct);

    public static Task<byte[]> DownloadModAsync(
        BackendClient backend, string modId, string? version = null, CancellationToken ct = default)
    {
        var path = $"mods/{Uri.EscapeDataString(modId)}/download";
        if (!string.IsNullOrWhiteSpace(version))
            path += $"?version={Uri.EscapeDataString(version)}";
        return backend.GetBytesAsync(path, ct);
    }

    public static async Task<JamSubmissionResponse?> SubmitJamEntryAsync(
        BackendClient backend, int jamId, byte[] polymod, string polymodFileName,
        byte[] preview, string previewFileName, CancellationToken ct = default)
    {
        using var form = new MultipartFormDataContent();
        using var modContent = new ByteArrayContent(polymod);
        using var previewContent = new ByteArrayContent(preview);
        modContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        previewContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(modContent, "file", polymodFileName);
        form.Add(previewContent, "preview", previewFileName);

        return await backend.SendAsync<JamSubmissionResponse>(
            HttpMethod.Post, $"jams/{jamId}/entries", form, ct);
    }

    public static Task<MessageResponse?> LogoutAsync(
        BackendClient backend, CancellationToken ct = default) =>
        backend.SendAsync<MessageResponse>(HttpMethod.Post, "logout", null, ct);
}
