using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Blazored.LocalStorage;

namespace QLSinhVien.Web.Services;

public sealed class AdminApi(HttpClient http, ILocalStorageService storage)
{
    // ===== JWT =====
    // Gắn JWT vào header cho mỗi reques
    async Task AttachJwt()
    {
        var token = await storage.GetItemAsStringAsync("token");// lấy token đã lưu
        http.DefaultRequestHeaders.Authorization = string.IsNullOrWhiteSpace(token)
            ? null
            : new AuthenticationHeaderValue("Bearer", token);
    }

    // Đọc lỗi dạng { code, message } nếu có
    static async Task<string> ReadErrorAsync(HttpResponseMessage res)
    {
        try
        {
            var txt = await res.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(txt);
            var root = doc.RootElement;
            var code = root.TryGetProperty("code", out var c) ? c.GetString() : res.StatusCode.ToString();
            var msg = root.TryGetProperty("message", out var m) ? m.GetString() : txt;
            return $"[{code}] {msg}";
        }
        catch { return $"{(int)res.StatusCode} {res.ReasonPhrase}"; }
    }

    // ===== Profile Admin (nếu cần) =====
    public sealed record AdminProfile(string? MaAdmin, string? HoTen, string? Khoa, string? Email, string? Role);
    public async Task<AdminProfile?> GetMeAsync()
    {
        await AttachJwt();
        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var res = await http.GetAsync("api/admin/me");
        if (!res.IsSuccessStatusCode) return null;
        return await res.Content.ReadFromJsonAsync<AdminProfile>(opts);
    }

    // ===== Models =====
    // Môn học
    public sealed record MonHocRow(string MaMH, string TenMH, int SoTC, string? MaMH_TienQuyet);
    public sealed record CreateMonHocRequest(string MaMH, string TenMH, int SoTC, string? MaMH_TienQuyet);
    public sealed record UpdateMonHocRequest(string TenMH, int SoTC, string? MaMH_TienQuyet);
    public sealed record SetTienQuyetRequest(IEnumerable<string> MaMHTienQuyet);

    // Giảng viên
    public sealed record GiangVienRow(string MaGV, string HoTen, string Khoa, string Email);

    // Lớp học phần
    public sealed record LopHocPhanRow(
        string MaLHP, string MaMH, string TenMH,
        string MaGV, string? TenGV,
        int Thu, byte TietBatDau, byte TietKetThuc, string? Phong,
        int SoLuongToiDa, int CurrentQuantity,
        string TrangThai, string HocKy, int NamHoc);

    public sealed record CreateLhpRequest(
        string MaLHP, string MaMH, string MaGV,
        byte Thu, byte TietBatDau, byte TietKetThuc,
        string? Phong, int SoLuongToiDa,
        string HocKy, int NamHoc);

    public sealed record UpdateLhpRequest(
        byte Thu, byte TietBatDau, byte TietKetThuc,
        string? Phong, string MaGV, int SoLuongToiDa, string? TrangThai);

    // Đăng ký theo lớp
    public sealed record DangKyByLopRow(
        int Id, string MaSV, string HoTen, string Lop, string Email,
        DateTime NgayDangKy, string TrangThai);

    // Cấu hình đăng ký
    public sealed record CauHinhModel(string HocKy, int NamHoc, DateTime NgayBatDau, DateTime NgayKetThuc);

    // ===== MON HOC =====
    public async Task<IEnumerable<MonHocRow>?> GetMonHocAsync(string? search = null)
    {
        await AttachJwt();
        var url = string.IsNullOrWhiteSpace(search) ? "api/monhoc" : $"api/monhoc?search={Uri.EscapeDataString(search)}";
        return await http.GetFromJsonAsync<IEnumerable<MonHocRow>>(url);
    }

    public async Task<(bool ok, string? msg)> CreateMonHocAsync(CreateMonHocRequest req)
    {
        await AttachJwt();
        var res = await http.PostAsJsonAsync("api/monhoc", req);
        if (res.IsSuccessStatusCode) return (true, null);
        return (false, await ReadErrorAsync(res));
    }

    public async Task<(bool ok, string? msg)> UpdateMonHocAsync(string maMH, UpdateMonHocRequest req)
    {
        await AttachJwt();

        // BE đang bind vào MonHoc => body cần có MaMH
        var body = new
        {
            MaMH = maMH,
            TenMH = req.TenMH,
            SoTC = req.SoTC,
            MaMH_TienQuyet = req.MaMH_TienQuyet
        };

        var res = await http.PutAsJsonAsync($"api/monhoc/{maMH}", body);
        if (res.IsSuccessStatusCode) return (true, null);
        return (false, await ReadErrorAsync(res));
    }

    public async Task<(bool ok, string? msg)> DeleteMonHocAsync(string maMH)
    {
        await AttachJwt();
        var res = await http.DeleteAsync($"api/monhoc/{Uri.EscapeDataString(maMH)}");
        if (res.IsSuccessStatusCode) return (true, null);
        return (false, await ReadErrorAsync(res));
    }

    // Đặt danh sách môn tiên quyết (BE lấy phần tử đầu tiên)
    public async Task<(bool ok, string? msg)> SetTienQuyetAsync(string maMH, IEnumerable<string> maMHTienQuyet)
    {
        await AttachJwt();
        var res = await http.PostAsJsonAsync(
            $"api/monhoc/{Uri.EscapeDataString(maMH)}/tienquyet",
            new SetTienQuyetRequest(maMHTienQuyet)
        );
        if (res.IsSuccessStatusCode) return (true, null);
        return (false, await ReadErrorAsync(res));
    }

    // ===== GIẢNG VIÊN =====
    public async Task<IEnumerable<GiangVienRow>?> GetGiangViensAsync()
    {
        await AttachJwt();
        return await http.GetFromJsonAsync<IEnumerable<GiangVienRow>>("api/admin/giangvien");
    }
    public Task<IEnumerable<GiangVienRow>?> GetGiangVienAsync() => GetGiangViensAsync();

    // ===== LỚP HỌC PHẦN =====
    public async Task<IEnumerable<LopHocPhanRow>?> GetLopHocPhanAsync(string hocKy, int namHoc, string? maMH = null, string? maGV = null)
    {
        await AttachJwt();
        var q = new List<string> { $"hocKy={Uri.EscapeDataString(hocKy)}", $"namHoc={namHoc}" };
        if (!string.IsNullOrWhiteSpace(maMH)) q.Add($"maMH={Uri.EscapeDataString(maMH)}");
        if (!string.IsNullOrWhiteSpace(maGV)) q.Add($"maGV={Uri.EscapeDataString(maGV)}"); // nếu BE hỗ trợ
        var url = $"api/lophocphan?{string.Join("&", q)}";
        return await http.GetFromJsonAsync<IEnumerable<LopHocPhanRow>>(url);
    }

    public async Task<(bool ok, string? msg)> CreateLopHocPhanAsync(CreateLhpRequest req)
    {
        await AttachJwt();
        var res = await http.PostAsJsonAsync("api/lophocphan", req);
        if (res.IsSuccessStatusCode) return (true, null);
        return (false, await ReadErrorAsync(res));
    }

    public async Task<(bool ok, string? msg)> UpdateLopHocPhanAsync(string maLHP, UpdateLhpRequest req)
    {
        await AttachJwt();
        var res = await http.PutAsJsonAsync($"api/lophocphan/{Uri.EscapeDataString(maLHP)}", req);
        if (res.IsSuccessStatusCode) return (true, null);
        return (false, await ReadErrorAsync(res));
    }
    public async Task<(bool ok, string? msg)> DeleteLopHocPhanAsync(string maLHP)
    {
        await AttachJwt();
        var res = await http.DeleteAsync($"api/lophocphan/{Uri.EscapeDataString(maLHP)}");
        if (res.IsSuccessStatusCode) return (true, null);
        return (false, await ReadErrorAsync(res));
    }

    // Đổi trạng thái lớp (ưu tiên PATCH /status nếu có)
    public async Task<(bool ok, string? msg)> PatchTrangThaiLopAsync(string maLHP, string trangThai)
    {
        await AttachJwt();
        var req = new HttpRequestMessage(new HttpMethod("PATCH"), $"api/lophocphan/{Uri.EscapeDataString(maLHP)}/status")
        {
            Content = JsonContent.Create(new { TrangThai = trangThai })
        };
        var res = await http.SendAsync(req);
        if (res.IsSuccessStatusCode) return (true, null);
        return (false, await ReadErrorAsync(res));
    }

    // Fallback nếu BE dùng PUT /trangthai
    public async Task<(bool ok, string? msg)> UpdateTrangThaiLopAsync(string maLHP, string trangThai)
    {
        await AttachJwt();
        var res = await http.PutAsJsonAsync($"api/lophocphan/{Uri.EscapeDataString(maLHP)}/trangthai", new { TrangThai = trangThai });
        if (res.IsSuccessStatusCode) return (true, null);
        return (false, await ReadErrorAsync(res));
    }

    public async Task<IEnumerable<DangKyByLopRow>?> GetDangKyTheoLopAsync(string maLHP)
    {
        await AttachJwt();
        return await http.GetFromJsonAsync<IEnumerable<DangKyByLopRow>>($"api/lophocphan/{Uri.EscapeDataString(maLHP)}/dangky");
    }

    // ===== CẤU HÌNH ĐĂNG KÝ =====
    public async Task<CauHinhModel?> GetCauHinhAsync(string hocKy, int namHoc)
    {
        await AttachJwt();
        var res = await http.GetAsync($"api/cauhinhdangky?hocKy={Uri.EscapeDataString(hocKy)}&namHoc={namHoc}");
        if (!res.IsSuccessStatusCode) return null; // 404 -> null để FE hiển thị “chưa có cấu hình”
        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return await res.Content.ReadFromJsonAsync<CauHinhModel>(opts);
    }


    public async Task<(bool ok, string? msg)> UpsertCauHinhAsync(CauHinhModel model)
    {
        await AttachJwt();
        var res = await http.PutAsJsonAsync("api/cauhinhdangky", model);
        if (res.IsSuccessStatusCode) return (true, null);
        return (false, await ReadErrorAsync(res));
    }
}
