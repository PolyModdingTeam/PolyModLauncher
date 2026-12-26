using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace PolyModLauncher.Net;

public sealed class BackendException : Exception
{
    public int StatusCode { get; }

    public BackendException(int statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }
}

public sealed class BackendClient : IDisposable
{
    private readonly HttpClient _http;
    private bool _refreshInProgress;

    public Func<CancellationToken, Task<bool>>? TokenRefreshHandler { get; set; }

    public BackendClient(BackendOptions options)
    {
        var baseUrl = options.BaseUrl.EndsWith('/') ? options.BaseUrl : options.BaseUrl + "/";

        _http = new HttpClient
        {
            BaseAddress = new Uri(baseUrl),
            Timeout = options.Timeout,
        };

        if (!string.IsNullOrWhiteSpace(options.ApiKey))
            SetBearerToken(options.ApiKey);
    }

    public void SetBearerToken(string? token)
    {
        Console.WriteLine("[BackendClient] SetBearerToken");
        _http.DefaultRequestHeaders.Authorization = string.IsNullOrWhiteSpace(token)
            ? null
            : new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<T?> GetAsync<T>(string path, CancellationToken ct = default)
    {
        Console.WriteLine($"[BackendClient] GetAsync: {path}");
        using var response = await SendWithRefreshAsync(
            () => new HttpRequestMessage(HttpMethod.Get, path), ct);
        await ThrowIfFailed(response, ct);
        return await Task.Run(() => response.Content.ReadFromJsonAsync<T>(cancellationToken: ct), ct);
    }

    public async Task<byte[]> GetBytesAsync(string path, CancellationToken ct = default)
    {
        Console.WriteLine($"[BackendClient] GetBytesAsync: {path}");
        using var response = await SendWithRefreshAsync(
            () => new HttpRequestMessage(HttpMethod.Get, path), ct);
        await ThrowIfFailed(response, ct);
        return await response.Content.ReadAsByteArrayAsync(ct);
    }

    public async Task<TResponse?> PostAsync<TRequest, TResponse>(
        string path, TRequest body, CancellationToken ct = default)
    {
        Console.WriteLine($"[BackendClient] PostAsync: {path}, {body}");
        using var response = await SendWithRefreshAsync(
            () => new HttpRequestMessage(HttpMethod.Post, path)
            {
                Content = JsonContent.Create(body),
            }, ct);
        await ThrowIfFailed(response, ct);
        return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: ct);
    }

    public async Task<TResponse?> SendAsync<TRequest, TResponse>(
        HttpMethod method, string path, TRequest body, CancellationToken ct = default)
    {
        Console.WriteLine($"[BackendClient] SendAsync: {path}, {body}");
        using var response = await SendWithRefreshAsync(
            () => new HttpRequestMessage(method, path)
            {
                Content = JsonContent.Create(body),
            }, ct);
        await ThrowIfFailed(response, ct);
        return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: ct);
    }

    public async Task<TResponse?> SendAsync<TResponse>(
        HttpMethod method, string path, HttpContent? content = null, CancellationToken ct = default)
    {
        Console.WriteLine($"[BackendClient] SendAsync: {path}, {content}");
        byte[]? contentBytes = content is null ? null : await content.ReadAsByteArrayAsync(ct);
        KeyValuePair<string, IEnumerable<string>>[] contentHeaders = content?.Headers
            .Select(header => new KeyValuePair<string, IEnumerable<string>>(header.Key, header.Value))
            .ToArray() ?? Array.Empty<KeyValuePair<string, IEnumerable<string>>>();
        using var response = await SendWithRefreshAsync(
            () => new HttpRequestMessage(method, path)
            {
                Content = CreateContent(contentBytes, contentHeaders),
            }, ct);
        await ThrowIfFailed(response, ct);
        return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: ct);
    }

    public async Task<byte[]> SendBytesAsync(
        HttpMethod method, string path, HttpContent? content = null, CancellationToken ct = default)
    {
        Console.WriteLine($"[BackendClient] SendBytesAsync: {path}, {content}");
        byte[]? contentBytes = content is null ? null : await content.ReadAsByteArrayAsync(ct);
        KeyValuePair<string, IEnumerable<string>>[] contentHeaders = content?.Headers
            .Select(header => new KeyValuePair<string, IEnumerable<string>>(header.Key, header.Value))
            .ToArray() ?? Array.Empty<KeyValuePair<string, IEnumerable<string>>>();
        using var response = await SendWithRefreshAsync(
            () => new HttpRequestMessage(method, path)
            {
                Content = CreateContent(contentBytes, contentHeaders),
            }, ct);
        await ThrowIfFailed(response, ct);
        return await response.Content.ReadAsByteArrayAsync(ct);
    }

    private async Task<HttpResponseMessage> SendWithRefreshAsync(
        Func<HttpRequestMessage> requestFactory, CancellationToken ct)
    {
        HttpResponseMessage response = await _http.SendAsync(requestFactory(), ct);
        if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized ||
            TokenRefreshHandler is null || _refreshInProgress)
            return response;

        response.Dispose();
        _refreshInProgress = true;
        try
        {
            if (!await TokenRefreshHandler(ct))
                return await _http.SendAsync(requestFactory(), ct);

            return await _http.SendAsync(requestFactory(), ct);
        }
        finally
        {
            _refreshInProgress = false;
        }
    }

    private static HttpContent? CreateContent(
        byte[]? bytes, IEnumerable<KeyValuePair<string, IEnumerable<string>>> headers)
    {
        if (bytes is null)
            return null;

        ByteArrayContent content = new(bytes);
        foreach (var header in headers)
            content.Headers.TryAddWithoutValidation(header.Key, header.Value);
        return content;
    }

    private static async Task ThrowIfFailed(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return;

        string message = $"{(int)response.StatusCode} {response.ReasonPhrase}";
        try
        {
            string body = await response.Content.ReadAsStringAsync(ct);
            string? detail = ReadErrorDetail(body);
            if (!string.IsNullOrWhiteSpace(detail))
                message = detail;
        }
        catch
        { }

        throw new BackendException((int)response.StatusCode, message);
    }

    private static string? ReadErrorDetail(string body)
    {
        using JsonDocument document = JsonDocument.Parse(body);
        if (!document.RootElement.TryGetProperty("detail", out JsonElement detail))
            return null;

        if (detail.ValueKind == JsonValueKind.String)
            return detail.GetString();

        if (detail.ValueKind == JsonValueKind.Array && detail.GetArrayLength() > 0
            && detail[0].TryGetProperty("msg", out JsonElement firstMessage))
            return firstMessage.GetString()?.Replace("Value error, ", "");

        return null;
    }

    public void Dispose() => _http.Dispose();
}
