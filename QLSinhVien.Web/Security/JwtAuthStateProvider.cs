using System.Security.Claims;
using System.Text.Json;
using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components.Authorization;

namespace QLSinhVien.Web.Security;

public sealed class JwtAuthStateProvider(ILocalStorageService storage)
  : AuthenticationStateProvider
{
    const string TOKEN_KEY = "token";

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = await storage.GetItemAsStringAsync(TOKEN_KEY);
        if (string.IsNullOrWhiteSpace(token))
            return new(new ClaimsPrincipal(new ClaimsIdentity()));

        var identity = new ClaimsIdentity(ParseClaims(token), "jwt");
        return new(new ClaimsPrincipal(identity));
    }

    public async Task SetTokenAsync(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            await storage.RemoveItemAsync(TOKEN_KEY);
            NotifyAuthenticationStateChanged(Task.FromResult(
                new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()))));
            return;
        }
        await storage.SetItemAsStringAsync(TOKEN_KEY, token);
        var identity = new ClaimsIdentity(ParseClaims(token), "jwt");
        NotifyAuthenticationStateChanged(Task.FromResult(
            new AuthenticationState(new ClaimsPrincipal(identity))));
    }

    static IEnumerable<Claim> ParseClaims(string jwt)
    {
        var payload = jwt.Split('.')[1].Replace('-', '+').Replace('_', '/');
        var pad = 4 - payload.Length % 4; if (pad < 4) payload = payload.PadRight(payload.Length + pad, '=');
        var dict = JsonSerializer.Deserialize<Dictionary<string, object>>(Convert.FromBase64String(payload))!;
        var claims = new List<Claim>();
        foreach (var kv in dict)
        {
            if (kv.Key.Equals("role", StringComparison.OrdinalIgnoreCase))
            {
                if (kv.Value is JsonElement je && je.ValueKind == JsonValueKind.Array)
                    foreach (var r in je.EnumerateArray()) claims.Add(new Claim(ClaimTypes.Role, r.GetString()!));
                else claims.Add(new Claim(ClaimTypes.Role, kv.Value.ToString()!));
            }
            else claims.Add(new Claim(kv.Key, kv.Value?.ToString() ?? ""));
        }
        return claims;
    }
}

