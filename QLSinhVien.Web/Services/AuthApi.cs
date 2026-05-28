using System.Net.Http.Json;
using System.Text.Json;
using Blazored.LocalStorage;
using QLSinhVien.Web.Security;

namespace QLSinhVien.Web.Services;

public sealed class AuthApi(HttpClient http, JwtAuthStateProvider auth, ILocalStorageService storage)
{
    public sealed record LoginRequest(string Username, string Password);
    public sealed record LoginResponse(string token, DateTime expiresAt, string role, object profile);

    public async Task<(bool ok, string? role, string? msg)> LoginAsync(string username, string password)
    {
        var res = await http.PostAsJsonAsync("api/auth/login", new LoginRequest(username, password));
        if (!res.IsSuccessStatusCode) return (false, null, "Đăng nhập thất bại");

        var data = await res.Content.ReadFromJsonAsync<LoginResponse>();
        if (data is null) return (false, null, "Phản hồi không hợp lệ");

        // set JWT cho HttpClient
        await auth.SetTokenAsync(data.token);

        // lưu profile (chuỗi JSON) để SVApi.GetMeAsync() có thể đọc fallback
        await storage.SetItemAsStringAsync("profile", JsonSerializer.Serialize(data.profile));

        return (true, data.role, null);
    }

    public async Task LogoutAsync()
    {
        await auth.SetTokenAsync(null);
        await storage.RemoveItemAsync("profile");
    }
}
