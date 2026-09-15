using System.Net.Http.Headers;
using System.Net.Http.Json;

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
        using var response = await _http.GetAsync(path, ct);
        await ThrowIfFailed(response, ct);
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct);
    }

    public async Task<byte[]> GetBytesAsync(string path, CancellationToken ct = default)
    {
        Console.WriteLine($"[BackendClient] GetBytesAsync: {path}");
        using var response = await _http.GetAsync(path, ct);
        await ThrowIfFailed(response, ct);
        return await response.Content.ReadAsByteArrayAsync(ct);
    }

    public async Task<TResponse?> PostAsync<TRequest, TResponse>(
        string path, TRequest body, CancellationToken ct = default)
    {
        Console.WriteLine($"[BackendClient] PostAsync: {path}, {body}");
        using var response = await _http.PostAsJsonAsync(path, body, ct);
        await ThrowIfFailed(response, ct);
        return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: ct);
    }

    public async Task<TResponse?> SendAsync<TRequest, TResponse>(
        HttpMethod method, string path, TRequest body, CancellationToken ct = default)
    {
        Console.WriteLine($"[BackendClient] SendAsync: {path}, {body}");
        using var request = new HttpRequestMessage(method, path)
        {
            Content = JsonContent.Create(body),
        };
        using var response = await _http.SendAsync(request, ct);
        await ThrowIfFailed(response, ct);
        return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: ct);
    }

    public async Task<TResponse?> SendAsync<TResponse>(
        HttpMethod method, string path, HttpContent? content = null, CancellationToken ct = default)
    {
        Console.WriteLine($"[BackendClient] SendAsync: {path}, {content}");
        using var request = new HttpRequestMessage(method, path) { Content = content };
        using var response = await _http.SendAsync(request, ct);
        await ThrowIfFailed(response, ct);
        return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: ct);
    }

    public async Task<byte[]> SendBytesAsync(
        HttpMethod method, string path, HttpContent? content = null, CancellationToken ct = default)
    {
        Console.WriteLine($"[BackendClient] SendBytesAsync: {path}, {content}");
        using var request = new HttpRequestMessage(method, path) { Content = content };
        using var response = await _http.SendAsync(request, ct);
        await ThrowIfFailed(response, ct);
        return await response.Content.ReadAsByteArrayAsync(ct);
    }

    private static async Task ThrowIfFailed(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return;

        string message = $"{(int)response.StatusCode} {response.ReasonPhrase}";
        try
        {
            var body = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(cancellationToken: ct);
            if (!string.IsNullOrWhiteSpace(body?.Detail))
                message = body!.Detail!;
        }
        catch
        {}

        throw new BackendException((int)response.StatusCode, message);
    }

    public void Dispose() => _http.Dispose();
}
