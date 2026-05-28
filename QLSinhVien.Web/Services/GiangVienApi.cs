//using System.Net.Http.Headers;
//using System.Net.Http.Json;
//using Blazored.LocalStorage;

//namespace QLSinhVien.Web.Services;

//public sealed class GiangVienApi(HttpClient http, ILocalStorageService storage)
//{
//    async Task Attach()
//    {
//        var t = await storage.GetItemAsStringAsync("token");
//        http.DefaultRequestHeaders.Authorization = string.IsNullOrWhiteSpace(t) ? null
//            : new AuthenticationHeaderValue("Bearer", t);
//    }

//    public async Task<IEnumerable<object>?> GetAssignedAsync(string hk, int nh)
//    {
//        await Attach();
//        // Sử dụng API đã viết (ví dụ /api/LopHocPhan?hocKy=&namHoc=)
//        return await http.GetFromJsonAsync<IEnumerable<object>>($"api/LopHocPhan?hocKy={hk}&namHoc={nh}");
//    }
//    public sealed record TeacherProfile(string MaGV, string HoTen, string Khoa, string Email, string Role);

//    public async Task<TeacherProfile?> GetMeAsync()
//    {
//        await AttachJwt();
//        var res = await http.GetAsync("api/giangvien/me");
//        if (!res.IsSuccessStatusCode) return null;
//        return await res.Content.ReadFromJsonAsync<TeacherProfile>();
//    }
//}

using System.Net.Http.Headers;
using System.Net.Http.Json;
using Blazored.LocalStorage;

namespace QLSinhVien.Web.Services;

public sealed class GiangVienApi(HttpClient http, ILocalStorageService storage)
{
    // Gắn JWT vào header trước khi gọi API
    async Task AttachJwt()
    {
        var t = await storage.GetItemAsStringAsync("token");
        http.DefaultRequestHeaders.Authorization =
            string.IsNullOrWhiteSpace(t) ? null : new AuthenticationHeaderValue("Bearer", t);
    }

    // Model trả về cho trang giảng viên
    public sealed record TeacherProfile(string MaGV, string HoTen, string Khoa, string Email, string Role);

    // Lấy profile gv hiện tại
    public async Task<TeacherProfile?> GetMeAsync()
    {
        await AttachJwt();
        var res = await http.GetAsync("api/giangvien/me");
        if (!res.IsSuccessStatusCode) return null;
        return await res.Content.ReadFromJsonAsync<TeacherProfile>();
    }

    //Lấy danh sách lớp được phân công theo kỳ/năm học
    public async Task<IEnumerable<object>?> GetAssignedAsync(string hocKy, int namHoc)
    {
        await AttachJwt();
        // đổi route theo API bạn có, ví dụ /api/giangvien/assigned
        return await http.GetFromJsonAsync<IEnumerable<object>>(
            $"api/giangvien/assigned?hocKy={hocKy}&namHoc={namHoc}");
    }

    // Lớp giảng dạy
    public sealed record LopRow(
        string MaLHP, string MaMH, string TenMH,
        int Thu, int TietBatDau, int TietKetThuc, string? Phong,
        int SoLuongToiDa, int CurrentQuantity);

    // TKB
    public sealed record TkbItem(
        string MaLHP, string MaMH, string TenMH,
        int Thu, int TietBatDau, int TietKetThuc, string? Phong);

    public sealed record TkbResponse(string hocKy, int namHoc, IEnumerable<TkbItem> items);

    public async Task<IEnumerable<LopRow>?> GetLopGiangDayAsync(string hk, int nh)
    {
        await AttachJwt();
        return await http.GetFromJsonAsync<IEnumerable<LopRow>>($"api/giangvien/lophocphan?hocKy={hk}&namHoc={nh}");
    }

    public async Task<TkbResponse?> GetTkbAsync(string hk, int nh)
    {
        await AttachJwt();
        return await http.GetFromJsonAsync<TkbResponse>($"api/giangvien/tkb?hocKy={hk}&namHoc={nh}");
    }

}
