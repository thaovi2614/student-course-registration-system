using Blazored.LocalStorage;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;


namespace QLSinhVien.Web.Services;

public sealed class SinhVienApi(HttpClient http, ILocalStorageService storage)
{
    async Task AttachJwt()
    {
        var token = await storage.GetItemAsStringAsync("token");
        http.DefaultRequestHeaders.Authorization = string.IsNullOrWhiteSpace(token)
            ? null
            : new AuthenticationHeaderValue("Bearer", token);
    }

    // ====== Models ======

    public sealed record TkbItem(
        string MaLHP, string MaMH, string TenMH,
        int Thu, int TietBatDau, int TietKetThuc, string? Phong, string GiangVien);

    public sealed record TkbResponse(string hocKy, int namHoc, IEnumerable<TkbItem> items);

    public sealed record CreateDangKyRequest(string MaLHP);

    // Cấu hình đăng ký (nếu bạn cần kiểm tra còn trong cửa sổ đăng ký hay không)
    public sealed record CfgResponse(string HocKy, int NamHoc, DateTime NgayBatDau, DateTime NgayKetThuc);

    // Thông tin sinh viên (dùng cho trang /sv)
    public sealed record StudentProfile(string MaSV, string HoTen, string Lop, string Email, string TrangThai, string Role);

    // ====== Calls ======

    // TKB
    public async Task<TkbResponse?> GetTkbAsync(string hk, int nh)
    {
        await AttachJwt();
        return await http.GetFromJsonAsync<TkbResponse>($"api/sinhvien/tkb?hocKy={hk}&namHoc={nh}");
    }
    private static async Task<string> ReadErrorAsync(HttpResponseMessage res)
    {
        try
        {
            var txt = await res.Content.ReadAsStringAsync();
            using var doc = System.Text.Json.JsonDocument.Parse(txt);
            var root = doc.RootElement;
            var code = root.TryGetProperty("code", out var c) ? c.GetString() : res.StatusCode.ToString();
            var msg = root.TryGetProperty("message", out var m) ? m.GetString() : txt;
            return $"{code}: {msg}";
        }
        catch { return $"{(int)res.StatusCode} {res.ReasonPhrase}"; }
    }

    // Đăng ký lớp
    public async Task<(bool ok, string message)> DangKyAsync(string maLHP, string hk, int nh)
    {
        await AttachJwt();
        var res = await http.PostAsJsonAsync($"api/dangkyhoc?hocKy={hk}&namHoc={nh}", new CreateDangKyRequest(maLHP));
        if (res.IsSuccessStatusCode) return (true, "OK");
        var err = await ReadErrorAsync(res);
        return (false, err);
    }

    // Lấy cấu hình đăng ký của học kỳ/năm học
    public async Task<CfgResponse?> GetCauHinhAsync(string hocKy, int namHoc)
    {
        await AttachJwt();
        // Đúng route BE của bạn thì để: api/CauHinhDangKy?hocKy=..&namHoc=..
        // Nếu bạn đặt route khác, chỉ cần sửa chuỗi URL này cho khớp.
        var res = await http.GetAsync($"api/CauHinhDangKy?hocKy={hocKy}&namHoc={namHoc}");
        if (!res.IsSuccessStatusCode) return null;
        return await res.Content.ReadFromJsonAsync<CfgResponse>();
    }

    public async Task<StudentProfile?> GetMeAsync()
    {
        await AttachJwt();

        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        // Ưu tiên gọi API
        var res = await http.GetAsync("api/sinhvien/me");
        if (res.IsSuccessStatusCode)
            return await res.Content.ReadFromJsonAsync<StudentProfile>(opts);

        // Fallback: đọc profile đã lưu khi login
        var json = await storage.GetItemAsStringAsync("profile");
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            return JsonSerializer.Deserialize<StudentProfile>(json, opts);
        }
        catch
        {
            return null;
        }
    }

    //
    public async Task<(bool ok, string? msg)> UploadAvatarAsync(Stream file, string fileName, string contentType)
    {
        await AttachJwt();
        using var form = new MultipartFormDataContent();
        var sc = new StreamContent(file);
        sc.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(sc, "file", fileName);

        var res = await http.PostAsync("api/sinhvien/avatar", form);
        if (res.IsSuccessStatusCode) return (true, null);
        return (false, await res.Content.ReadAsStringAsync());
    }

    // Tiện dụng: trả src ảnh (kèm cache-buster)
    public string GetMyAvatarUrl() => $"api/sinhvien/avatar?ts={DateTimeOffset.Now.ToUnixTimeSeconds()}";

    
    // Danh sách lớp đang mở (để SV xem và đăng ký)
    public sealed record LopRow(
        string MaLHP, string MaMH, string TenMH,
        int Thu, int TietBatDau, int TietKetThuc, string? Phong,
        int SoLuongToiDa, int CurrentQuantity, string HocKy, int NamHoc);

    public async Task<IEnumerable<LopRow>?> GetLopHocPhanAsync(string hk, int nh, string? maMH = null)
    {
        var url = $"api/lophocphan?hocKy={hk}&namHoc={nh}";
        if (!string.IsNullOrWhiteSpace(maMH)) url += $"&maMH={maMH}";
        return await http.GetFromJsonAsync<IEnumerable<LopRow>>(url);
    }

    // ---- Danh sách đã đăng ký ----
    public sealed record DangKyRow(
        int Id, string MaLHP, string MaMH, string TenMH,
        int Thu, int TietBatDau, int TietKetThuc, string? Phong,
        DateTime NgayDangKy, string TrangThai);

    public async Task<IEnumerable<DangKyRow>?> GetDaDangKyAsync(string hk, int nh)
    {
        await AttachJwt();
        return await http.GetFromJsonAsync<IEnumerable<DangKyRow>>(
            $"api/sinhvien/dangky?hocKy={hk}&namHoc={nh}");
    }
    

    public async Task<(bool ok, string message)> HuyDangKyAsync(int id, string hk, int nh)
    {
        await AttachJwt();
        var res = await http.DeleteAsync($"api/dangkyhoc/{id}?hocKy={hk}&namHoc={nh}");
        if (res.IsSuccessStatusCode) return (true, "OK");
        var txt = await res.Content.ReadAsStringAsync();
        return (false, txt);
    }

}