using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLSINHVIEN2.Data;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;

[ApiController]
[Route("api/[controller]")]// route cơ sở là api/sinhvien
[Authorize(Roles = "SinhVien")]

public class SinhVienController : ControllerBase
{
    //Lấy AppDbContext qua DI để truy vấn EF Core.
    private readonly AppDbContext _db;
    public SinhVienController(AppDbContext db) => _db = db;

    [HttpGet("tkb")]
    [Authorize(Roles = "SinhVien")]
    // THOI KHOA BIEU cả sinh viên theo hk và nh
    public async Task<IActionResult> GetTkb([FromQuery] string hocKy, [FromQuery] int namHoc)// nhận hk và nh
    {
        //xác định mã sv
        var maSV =
            User.FindFirstValue(ClaimTypes.NameIdentifier) ??
            User.FindFirst("sub")?.Value ??
            User.FindFirst("unique_name")?.Value ??
            User.Identity?.Name;

        if (string.IsNullOrWhiteSpace(maSV))
            return Unauthorized(new { message = "Token thiếu claim định danh (sub/nameidentifier)." });

        var items = await _db.DangKyHoc
            .Include(d => d.LopHocPhan).ThenInclude(l => l.MonHoc)//nạp Lớp học phần → Môn học  
            .Include(d => d.LopHocPhan).ThenInclude(l => l.GiangVien)//Lớp học phần → Giảng viên để lấy tên môn, tên GV.
            .Where(d => d.MaSV == maSV
                        // tuỳ DB, tránh lệch dấu/chuẩn hoá trạng thái lọc trạng thái phải là DangHoc và đúng hk và nh:
                        && (d.TrangThai == "DangHoc" || d.TrangThai == "Đang học" || d.TrangThai == "Đã duyệt")
                        && d.LopHocPhan.HocKy == hocKy
                        && d.LopHocPhan.NamHoc == namHoc)
            // lấy các trường cần dùng
            .Select(d => new
            {
                d.LopHocPhan.MaLHP,
                d.LopHocPhan.MaMH,
                TenMH = d.LopHocPhan.MonHoc.TenMH,
                d.LopHocPhan.Thu,
                d.LopHocPhan.TietBatDau,
                d.LopHocPhan.TietKetThuc,
                d.LopHocPhan.Phong,
                GiangVien = d.LopHocPhan.GiangVien.HoTen
            })
            .ToListAsync();

        return Ok(new { hocKy, namHoc, items });// Trả JSON: {hocKy, namHoc, items}
    }


    // thong tin sunh vien
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var maSV = User.FindFirstValue(JwtRegisteredClaimNames.Sub)// Lấy MaSV từ token
                  ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(maSV)) return Unauthorized();

        var sv = await _db.SinhVien
            .Where(x => x.MaSV == maSV)
            .Select(x => new {
                x.MaSV,
                x.HoTen,
                x.Lop,
                x.Email,
                x.TrangThai,
                Role = x.Role
            }
            )
            .FirstOrDefaultAsync();

        if (sv is null) return NotFound(); // Không tìm thấy -> 404
        return Ok(sv);// 200 + thông tin SV
    }
    // GET /api/sinhvien/dangky?hocKy=&namHoc=
    [HttpGet("dangky")]
    [Authorize(Roles = "SinhVien")]
    public async Task<IActionResult> MyRegistrations([FromQuery] string hocKy, [FromQuery] int namHoc)
    {
        var maSV = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(maSV)) return Unauthorized();// Thiếu -> 401

        var rows = await _db.DangKyHoc // Truy vấn đăng ký của SV
            .Include(d => d.LopHocPhan)
            .ThenInclude(l => l.MonHoc)
            .Where(d => d.MaSV == maSV// Đúng mã sinh viên
                     && d.TrangThai != "DaHuy" // chỉ hiện đang học / đã hoàn thành
                     && d.LopHocPhan.HocKy == hocKy
                     && d.LopHocPhan.NamHoc == namHoc)
            .OrderBy(d => d.LopHocPhan.Thu).ThenBy(d => d.LopHocPhan.TietBatDau)
            .Select(d => new {
                d.Id,
                d.MaLHP,
                d.NgayDangKy,
                d.TrangThai,
                d.LopHocPhan.Thu,
                d.LopHocPhan.TietBatDau,
                d.LopHocPhan.TietKetThuc,
                d.LopHocPhan.Phong,
                d.LopHocPhan.MaMH,
                TenMH = d.LopHocPhan.MonHoc.TenMH
            })
            .ToListAsync();

        return Ok(rows);  // 200 + danh sách đăng ký
    }

}

