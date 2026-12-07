using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace EventManagement.Web.Services;

public sealed record Unit;

public sealed record ApiResult<T>(T? Value, string? Error)
{
    public bool Ok => Error is null;
}

/// <summary>Thin typed wrapper over HttpClient: adds the bearer token and turns problem responses into messages.</summary>
public class ApiClient(HttpClient http, TokenStorage tokens, JwtAuthStateProvider auth)
{
    public Task<ApiResult<T>> GetAsync<T>(string url) => SendAsync<T>(HttpMethod.Get, url, null);
    public Task<ApiResult<T>> PostAsync<T>(string url, object? body = null) => SendAsync<T>(HttpMethod.Post, url, body);
    public Task<ApiResult<T>> PutAsync<T>(string url, object? body) => SendAsync<T>(HttpMethod.Put, url, body);
    public Task<ApiResult<Unit>> DeleteAsync(string url) => SendAsync<Unit>(HttpMethod.Delete, url, null);

    public async Task<ApiResult<string>> GetTextAsync(string url)
    {
        using var request = await CreateRequestAsync(HttpMethod.Get, url, null);
        try
        {
            using var response = await http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return new(null, await ReadErrorAsync(response));
            return new(await response.Content.ReadAsStringAsync(), null);
        }
        catch (HttpRequestException) { return new(null, "Cannot reach the server. Please try again."); }
    }

    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string url, object? body)
    {
        using var request = await CreateRequestAsync(method, url, body);
        try
        {
            using var response = await http.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                // Expired/invalid token: sign the user out so the UI redirects to login.
                if (response.StatusCode == HttpStatusCode.Unauthorized && request.Headers.Authorization is not null)
                    await auth.LogoutAsync();
                return new(default, await ReadErrorAsync(response));
            }

            if (typeof(T) == typeof(Unit) || response.StatusCode == HttpStatusCode.NoContent)
                return new(default, null);

            return new(await response.Content.ReadFromJsonAsync<T>(), null);
        }
        catch (HttpRequestException) { return new(default, "Cannot reach the server. Please try again."); }
        catch (JsonException) { return new(default, "The server returned an unexpected response."); }
    }

    private async Task<HttpRequestMessage> CreateRequestAsync(HttpMethod method, string url, object? body)
    {
        var request = new HttpRequestMessage(method, url);
        var token = await tokens.GetAsync();
        if (!string.IsNullOrEmpty(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return request;
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            var text = await response.Content.ReadAsStringAsync();
            if (!string.IsNullOrWhiteSpace(text))
            {
                using var doc = JsonDocument.Parse(text);
                var root = doc.RootElement;
                if (root.ValueKind == JsonValueKind.Object)
                {
                    if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                    {
                        var messages = errors.EnumerateObject()
                            .SelectMany(p => p.Value.EnumerateArray().Select(e => e.GetString()))
                            .Where(m => !string.IsNullOrWhiteSpace(m));
                        var joined = string.Join(" ", messages);
                        if (joined.Length > 0) return joined;
                    }
                    if (root.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
                        return detail.GetString()!;
                    if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                        return title.GetString()!;
                }
            }
        }
        catch { /* fall through to generic message */ }

        return response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Please sign in to continue.",
            HttpStatusCode.Forbidden => "You do not have permission to do that.",
            HttpStatusCode.NotFound => "Not found.",
            HttpStatusCode.TooManyRequests => "Too many requests. Please wait a moment.",
            _ => $"Request failed ({(int)response.StatusCode})."
        };
    }
}
