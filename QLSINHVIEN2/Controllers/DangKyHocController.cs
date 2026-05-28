using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLSINHVIEN2.Data;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SinhVien")]
public class DangKyHocController : ControllerBase
{
    private readonly AppDbContext _db;
    public DangKyHocController(AppDbContext db) => _db = db;

    public record CreateDangKyRequest(string MaLHP);

    [HttpPost]
    [Authorize(Roles = "SinhVien")]
    public async Task<IActionResult> Create([FromBody] CreateDangKyRequest req,
                                        [FromQuery] string hocKy,
                                        [FromQuery] int namHoc)
    {
        var maSV = User.FindFirstValue(ClaimTypes.NameIdentifier)// láy MaSV từ claim NameIdentifier
               ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (string.IsNullOrWhiteSpace(maSV))
            return Unauthorized(new { code = "NO_ID", message = "Thiếu claim định danh." });

        var now = DateTime.UtcNow.AddHours(7);
        // validate input
        // LHP tồn tại?
        var lhp = await _db.LopHocPhan
            .Include(l => l.MonHoc)
            .FirstOrDefaultAsync(l => l.MaLHP == req.MaLHP && l.HocKy == hocKy && l.NamHoc == namHoc);
        if (lhp is null)
            return NotFound(new { code = "NOT_FOUND", message = "Không tìm thấy lớp học phần." });

        // Trong tg đăng ký?
        var cfg = await _db.CauHinhDangKy.FindAsync(hocKy, namHoc);
        if (cfg is null || now < cfg.NgayBatDau || now > cfg.NgayKetThuc)
            return StatusCode(403, new { code = "REG_WINDOW_CLOSED", message = "Ngoài thời gian đăng ký." });

        // Đã có bản ghi cho LHP này?
        var existed = await _db.DangKyHoc.FirstOrDefaultAsync(x => x.MaSV == maSV && x.MaLHP == req.MaLHP);
        if (existed is { TrangThai: "DangHoc" })
            return Conflict(new { code = "DUPLICATE_REG", message = "Bạn đã đăng ký lớp này." });

        // Tiên quyết (an toàn với null MonHoc)
        var maTienQuyet = lhp.MonHoc?.MaMH_TienQuyet;
        if (!string.IsNullOrWhiteSpace(maTienQuyet))
        {
            bool datPrereq = await _db.DangKyHoc
                .Include(d => d.LopHocPhan)
                .AnyAsync(d => d.MaSV == maSV
                               && d.TrangThai == "DaHoanThanh"
                               && d.LopHocPhan.MaMH == maTienQuyet);
            if (!datPrereq)
                return Conflict(new { code = "PREREQ_MISSING", message = $"Chưa đạt môn tiên quyết: {maTienQuyet}" });
        }

        // Trùng lịch trong kỳ?
        var trungLich = await _db.DangKyHoc
            .Where(d => d.MaSV == maSV && d.TrangThai == "DangHoc")
            .Where(d => d.LopHocPhan.HocKy == hocKy && d.LopHocPhan.NamHoc == namHoc)
            .AnyAsync(d => d.LopHocPhan.Thu == lhp.Thu &&
                           !(d.LopHocPhan.TietKetThuc < lhp.TietBatDau ||
                             lhp.TietKetThuc < d.LopHocPhan.TietBatDau));
        if (trungLich)
            return Conflict(new { code = "SCHEDULE_CONFLICT", message = "Trùng lịch học." });

        // Sĩ số
        var current = await _db.DangKyHoc.CountAsync(d => d.MaLHP == req.MaLHP && d.TrangThai == "DangHoc");
        if (current >= lhp.SoLuongToiDa)
            return Conflict(new { code = "CLASS_FULL", message = "Lớp đã đủ số lượng." });

        try
        {
            if (existed is not null)
            {
                // Có bản ghi cũ (ví dụ 'DaHuy'): kích hoạt lại
                existed.TrangThai = "DangHoc";
                existed.NgayDangKy = now;
            }
            else
            {
                // Bản ghi mới
                _db.DangKyHoc.Add(new DangKyHoc
                {
                    MaSV = maSV,
                    MaLHP = req.MaLHP,
                    NgayDangKy = now,
                    TrangThai = "DangHoc"
                });
            }

            await _db.SaveChangesAsync();
            return Ok(new { message = "Đăng ký thành công." });
        }
        catch (DbUpdateException ex)
        {
            // Trượt do UNIQUE/khác
            return StatusCode(409, new { code = "DB_CONSTRAINT", message = ex.InnerException?.Message ?? ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { code = "UNEXPECTED", message = ex.Message });
        }
    }

    //Huỷ đăng ký môn học
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancel(int id, [FromQuery] string hocKy, [FromQuery] int namHoc)
    {
        var maSV = User.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (string.IsNullOrEmpty(maSV)) return Unauthorized();

        var now = DateTime.UtcNow.AddHours(7);
        var cfg = await _db.CauHinhDangKy.FindAsync(hocKy, namHoc);
        if (cfg is null || now > cfg.NgayKetThuc)// CÒn trong tg đăng ký
            return StatusCode(403, new { code = "REG_WINDOW_CLOSED", message = "Đã quá hạn hủy" });

        var dk = await _db.DangKyHoc.FirstOrDefaultAsync(x => x.Id == id && x.MaSV == maSV && x.TrangThai == "DangHoc");
        if (dk is null) return NotFound();
        dk.TrangThai = "DaHuy";
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
