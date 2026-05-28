using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLSINHVIEN2.Data;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using System.Net.NetworkInformation;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "GiangVien")]
public class GiangVienController : ControllerBase
{
    private readonly AppDbContext _db;
    public GiangVienController(AppDbContext db) => _db = db;
    string? GetUserId()
    {
        // Token của bạn đã set sub = MaGV
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
    }
    //Lấy thông tin cá nhân của giảng viên đang đăng nhập.
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var maGV = User.FindFirstValue(ClaimTypes.NameIdentifier)// Lấy MaGV từ claim NameIdentifier
                  ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        // Kiểm tra xem mã giảng viên có tồn tại không.
        if (string.IsNullOrWhiteSpace(maGV)) return Unauthorized();
        // Truy vấn database để lấy thông tin giảng viên
        var gv = await _db.GiangVien
            .Where(x => x.MaGV == maGV)
            .Select(x => new {
                x.MaGV,
                x.HoTen,
                x.Khoa,
                x.Email,
                Role = x.Role
            })
            .FirstOrDefaultAsync();

        if (gv is null) return NotFound();//404
        return Ok(gv);// 200 + JSON thông tin GV
    }

    //Lấy danh sách các lớp học phần được phân công cho giảng viên theo học kỳ và năm học.
    // (tuỳ chọn) /api/giangvien/assigned?hocKy=...&namHoc=...
    // GET /api/giangvien/lophocphan?hocKy=&namHoc=
    [HttpGet("lophocphan")]
    public async Task<IActionResult> LopGiangDay([FromQuery] string hocKy, [FromQuery] int namHoc)
    {
        var maGV = GetUserId();// Lấy mã GV từ token
        if (string.IsNullOrWhiteSpace(maGV)) return Unauthorized();

        var rows = await _db.LopHocPhan
            .Include(l => l.MonHoc)// Include để lấy tên môn (MonHoc.TenMH)
            .Where(l => l.MaGV == maGV && l.HocKy == hocKy && l.NamHoc == namHoc)//lọc theo hk và nh
            .Select(l => new
            {
                l.MaLHP,
                l.MaMH,
                TenMH = l.MonHoc.TenMH,
                l.Thu,
                l.TietBatDau,
                l.TietKetThuc,
                l.Phong,
                l.SoLuongToiDa,
                CurrentQuantity = _db.DangKyHoc.Count(d => d.MaLHP == l.MaLHP && d.TrangThai == "DangHoc")// Đếm sĩ số hiện tại đang học
            })
            .OrderBy(x => x.Thu).ThenBy(x => x.TietBatDau)// sắp xếp theo thu và tiết
            .ToListAsync();

        return Ok(rows);
    }
    // GET /api/giangvien/tkb?hocKy=&namHoc=
    [HttpGet("tkb")]
    public async Task<IActionResult> TkbGiangDay([FromQuery] string hocKy, [FromQuery] int namHoc)
    {
        var maGV = GetUserId();
        if (string.IsNullOrWhiteSpace(maGV)) return Unauthorized();// Lấy mã GV

        var items = await _db.LopHocPhan
            .Include(l => l.MonHoc)
            .Where(l => l.MaGV == maGV && l.HocKy == hocKy && l.NamHoc == namHoc)
            .OrderBy(l => l.Thu).ThenBy(l => l.TietBatDau)
            .Select(l => new
            {
                l.MaLHP,
                l.MaMH,
                TenMH = l.MonHoc.TenMH,
                l.Thu,
                l.TietBatDau,
                l.TietKetThuc,
                l.Phong
            })
            .ToListAsync();

        return Ok(new { hocKy, namHoc, items });
    }
}
