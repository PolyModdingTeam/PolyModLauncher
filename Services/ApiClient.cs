using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace PolyModLauncher.Services;

public class ApiClient
{
    private readonly HttpClient _httpClient;
    private const string BASE_URL = "https://polymod.dev/api";

    public ApiClient()
    {
        _httpClient = new HttpClient();
        _httpClient.Timeout = TimeSpan.FromSeconds(10);
    }

    public async Task<string> GetModsAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync($"{BASE_URL}/mods");
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            return content;
        }
        catch (Exception ex)
        {
            return $"Error fetching mods: {ex.Message}";
        }
    }

    public async Task<string> GetFromEndpointAsync(string endpoint)
    {
        try
        {
            var response = await _httpClient.GetAsync($"{BASE_URL}/{endpoint}");
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            return content;
        }
        catch (Exception ex)
        {
            return $"Error fetching data: {ex.Message}";
        }
    }
}