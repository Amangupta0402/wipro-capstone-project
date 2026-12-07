using Microsoft.JSInterop;

namespace EventManagement.Web.Services;

/// <summary>Persists the JWT in the browser's localStorage.</summary>
public class TokenStorage(IJSRuntime js)
{
    private const string Key = "em_token";

    public async ValueTask<string?> GetAsync()
    {
        try { return await js.InvokeAsync<string?>("localStorage.getItem", Key); }
        catch { return null; }
    }

    public async ValueTask SetAsync(string token) => await js.InvokeVoidAsync("localStorage.setItem", Key, token);

    public async ValueTask ClearAsync() => await js.InvokeVoidAsync("localStorage.removeItem", Key);
}
