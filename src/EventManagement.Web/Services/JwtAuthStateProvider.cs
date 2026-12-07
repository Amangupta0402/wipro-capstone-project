using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;

namespace EventManagement.Web.Services;

public class JwtAuthStateProvider(TokenStorage storage) : AuthenticationStateProvider
{
    private static AuthenticationState Anonymous => new(new ClaimsPrincipal(new ClaimsIdentity()));

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = await storage.GetAsync();
        if (string.IsNullOrWhiteSpace(token)) return Anonymous;

        var claims = ParseClaims(token);
        if (claims is null)
        {
            await storage.ClearAsync();
            return Anonymous;
        }

        var identity = new ClaimsIdentity(claims, authenticationType: "jwt", nameType: ClaimTypes.Name, roleType: ClaimTypes.Role);
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    public async Task SetTokenAsync(string token)
    {
        await storage.SetAsync(token);
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public async Task LogoutAsync()
    {
        await storage.ClearAsync();
        NotifyAuthenticationStateChanged(Task.FromResult(Anonymous));
    }

    /// <summary>Returns the claims of a JWT or null when it is malformed or expired.</summary>
    private static List<Claim>? ParseClaims(string jwt)
    {
        try
        {
            var parts = jwt.Split('.');
            if (parts.Length != 3) return null;

            var payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = (payload.Length % 4) switch { 2 => payload + "==", 3 => payload + "=", _ => payload };
            var json = Convert.FromBase64String(payload);
            var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json);
            if (data is null) return null;

            if (data.TryGetValue("exp", out var exp) &&
                DateTimeOffset.FromUnixTimeSeconds(exp.GetInt64()) <= DateTimeOffset.UtcNow)
                return null;

            var claims = new List<Claim>();
            foreach (var (key, value) in data)
            {
                var type = key switch { "role" => ClaimTypes.Role, "name" => ClaimTypes.Name, "sub" => ClaimTypes.NameIdentifier, _ => key };
                if (value.ValueKind == JsonValueKind.Array)
                    claims.AddRange(value.EnumerateArray().Select(v => new Claim(type, v.ToString())));
                else
                    claims.Add(new Claim(type, value.ToString()));
            }
            return claims;
        }
        catch
        {
            return null;
        }
    }
}
