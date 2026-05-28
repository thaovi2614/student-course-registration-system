
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using QLSINHVIEN2.Data;

namespace QLSINHVIEN2.Controllers;

[ApiController]
[Route("api/[controller]")] // Route gốc = "api/lophocphan"
public sealed class LopHocPhanController : ControllerBase
{
    private readonly AppDbContext _db;  // DbContext để thao tác CSDL
    public LopHocPhanController(AppDbContext db) => _db = db;

    // Helper: 2 khoảng [a1,a2] và [b1,b2] giao nhau?
    static bool Overlap(byte a1, byte a2, byte b1, byte b2) => !(a2 < b1 || b2 < a1);

    // GET /api/lophocphan?hocKy=&namHoc=&maMH=&onlyOpen=
    // Cho phép public xem danh sách lớp theo kỳ/năm (lọc optional theo mã môn; chỉ lớp "Mở" nếu onlyOpen=true)
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Get(// Action lấy danh sách lớp
        [FromQuery] string hocKy,
        [FromQuery] int namHoc,
        [FromQuery] string? maMH = null,
        [FromQuery] bool onlyOpen = false)//hien thị lớp Mo
    {
        var q = _db.LopHocPhan
            .Include(l => l.MonHoc) // Include để lấy tên môn
            .Include(l => l.GiangVien) // Include để lấy tên gv
            .Where(l => l.HocKy == hocKy && l.NamHoc == namHoc);//Lọc theo học kỳ & năm học

        if (!string.IsNullOrWhiteSpace(maMH)) q = q.Where(l => l.MaMH == maMH);// Nếu có lọc mã môn
        if (onlyOpen) q = q.Where(l => l.TrangThai == "Mo");//loc trang thái

        var data = await q// Thực thi truy vấn
            .Select(l => new
            {
                l.MaLHP,
                l.MaMH,
                TenMH = l.MonHoc.TenMH,
                l.HocKy,
                l.NamHoc,
                l.Thu,
                l.TietBatDau,
                l.TietKetThuc,
                l.Phong,
                l.MaGV,
                TenGV = l.GiangVien.HoTen,
                l.SoLuongToiDa,
                CurrentQuantity = _db.DangKyHoc.Count(d => d.MaLHP == l.MaLHP && d.TrangThai == "DangHoc"),//sĩ số sv đang học hiện tại
                l.TrangThai
            })
            .ToListAsync();

        return Ok(data);//// 200 OK + danh sách lớp
    }

    // ================== TẠO LỚP (Admin) ==================
    public sealed record CreateLhpRequest(
        string MaLHP, string MaMH, string MaGV,
        byte Thu, byte TietBatDau, byte TietKetThuc,
        string? Phong, int SoLuongToiDa,
        string HocKy, int NamHoc);
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] CreateLhpRequest req)
    {
        // validate cơ bản đang có...
        if (req.TietBatDau < 1 || req.TietKetThuc < req.TietBatDau)
            return BadRequest(new { code = "INVALID_SLOT", message = "Tiết bắt đầu/kết thúc không hợp lệ." });
        if (req.SoLuongToiDa <= 0)
            return BadRequest(new { code = "INVALID_CAP", message = "Số lượng tối đa phải > 0." });
        if (await _db.LopHocPhan.AnyAsync(x => x.MaLHP == req.MaLHP))
            return Conflict(new { code = "DUPLICATE", message = "MaLHP đã tồn tại." });
        if (!await _db.MonHoc.AnyAsync(m => m.MaMH == req.MaMH))
            return NotFound(new { code = "MH_NOT_FOUND", message = "Mã môn không tồn tại." });
        if (!await _db.GiangVien.AnyAsync(g => g.MaGV == req.MaGV))
            return NotFound(new { code = "GV_NOT_FOUND", message = "Mã giảng viên không tồn tại." });

        // chuẩn hoá phòng: tránh null/space/hoa-thường làm vỡ constraint
        var phong = string.IsNullOrWhiteSpace(req.Phong) ? "" : req.Phong.Trim().ToUpper();
 
        // kiểm tra trùng lịch giảng viên cùng ngày/khoảng tiết trong kỳ-năm
        var clashGV = await _db.LopHocPhan.AnyAsync(l =>
            l.MaGV == req.MaGV && l.HocKy == req.HocKy && l.NamHoc == req.NamHoc &&
            l.Thu == req.Thu && !(l.TietKetThuc < req.TietBatDau || req.TietKetThuc < l.TietBatDau));
        if (clashGV) return Conflict(new { code = "GV_CONFLICT", message = "Giảng viên trùng lịch giảng dạy." });

        // nếu có phòng, kiểm tra trùng phòng
        if (!string.IsNullOrEmpty(phong))
        {
            var clashRoom = await _db.LopHocPhan.AnyAsync(l =>
                l.Phong == phong && l.HocKy == req.HocKy && l.NamHoc == req.NamHoc &&
                l.Thu == req.Thu && !(l.TietKetThuc < req.TietBatDau || req.TietKetThuc < l.TietBatDau));
            if (clashRoom) return Conflict(new { code = "ROOM_CONFLICT", message = "Phòng học bị trùng lịch." });
        }

        _db.LopHocPhan.Add(new LopHocPhan// tạo entity mới
        {
            MaLHP = req.MaLHP,
            MaMH = req.MaMH,
            MaGV = req.MaGV,
            Thu = req.Thu,
            TietBatDau = req.TietBatDau,
            TietKetThuc = req.TietKetThuc,
            Phong = phong,
            SoLuongToiDa = req.SoLuongToiDa,
            HocKy = req.HocKy,
            NamHoc = req.NamHoc,
            TrangThai = "Mo"
        });

        try
        {
            await _db.SaveChangesAsync();// Lưu CSDL
            return CreatedAtAction(nameof(Get), new { hocKy = req.HocKy, namHoc = req.NamHoc }, null); // 201 Created
        }
        catch (DbUpdateException ex)// Bắt lỗi DB (FK/Unique/…)
        {
            return StatusCode(500, new { code = "DB_ERROR", message = ex.InnerException?.Message ?? ex.Message });
        }
    }

    // CẬP NHẬT LỚP

    public sealed record UpdateLhpRequest(
    byte Thu, byte TietBatDau, byte TietKetThuc,
    string? Phong, string MaGV, int SoLuongToiDa,
    string? TrangThai);

    [HttpPut("{maLHP}")]
    [Authorize(Roles = "Admin")]//chỉ admin 
    public async Task<IActionResult> Update(string maLHP, [FromBody] UpdateLhpRequest req)
    {
        var l = await _db.LopHocPhan.FindAsync(maLHP);
        if (l is null) return NotFound();
        // kiểm tra hợp lệ
        if (req.TietBatDau < 1 || req.TietKetThuc < req.TietBatDau)
            return BadRequest(new { code = "INVALID_SLOT", message = "Tiết bắt đầu/kết thúc không hợp lệ." });
        if (req.SoLuongToiDa <= 0)
            return BadRequest(new { code = "INVALID_CAP", message = "Số lượng tối đa phải > 0." });
        if (!await _db.GiangVien.AnyAsync(g => g.MaGV == req.MaGV))
            return NotFound(new { code = "GV_NOT_FOUND", message = "Mã giảng viên không tồn tại." });

        var phong = string.IsNullOrWhiteSpace(req.Phong) ? "" : req.Phong.Trim().ToUpper();
          // kiểm tra trùng lịch GV (bỏ qua chính lớp này)
        var clashGV = await _db.LopHocPhan.AnyAsync(x =>
            x.MaLHP != maLHP && x.MaGV == req.MaGV &&
            x.HocKy == l.HocKy && x.NamHoc == l.NamHoc &&
            x.Thu == req.Thu && !(x.TietKetThuc < req.TietBatDau || req.TietKetThuc < x.TietBatDau));
        if (clashGV) return Conflict(new { code = "GV_CONFLICT", message = "Giảng viên trùng lịch giảng dạy." });
        // kiểm tra trùng phòng (bỏ qua chính lớp này)
        if (!string.IsNullOrEmpty(phong))
        {
            var clashRoom = await _db.LopHocPhan.AnyAsync(x =>
                x.MaLHP != maLHP && x.Phong == phong &&
                x.HocKy == l.HocKy && x.NamHoc == l.NamHoc &&
                x.Thu == req.Thu && !(x.TietKetThuc < req.TietBatDau || req.TietKetThuc < x.TietBatDau));
            if (clashRoom) return Conflict(new { code = "ROOM_CONFLICT", message = "Phòng học bị trùng lịch." });
        }
        // cập nhật field
        l.Thu = req.Thu;
        l.TietBatDau = req.TietBatDau;
        l.TietKetThuc = req.TietKetThuc;
        l.Phong = phong;             // luôn chuẩn hoá
        l.MaGV = req.MaGV;
        l.SoLuongToiDa = req.SoLuongToiDa;
        if (!string.IsNullOrWhiteSpace(req.TrangThai))
            l.TrangThai = req.TrangThai;

        try
        {
            await _db.SaveChangesAsync();
            return NoContent();
        }
        catch (DbUpdateException ex)
        {
            return StatusCode(500, new { code = "DB_ERROR", message = ex.InnerException?.Message ?? ex.Message });
        }
    }

    // XOÁ LỚP
    [HttpDelete("{maLHP}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(string maLHP)
    {
        var l = await _db.LopHocPhan.FindAsync(maLHP);  // Tìm lớp
        if (l is null) return NotFound();// trả vêvf 404 nếu không thấy
        // Nếu lớp đang có SV đang học thì không cho xoá
        var hasActive = await _db.DangKyHoc.AnyAsync(d => d.MaLHP == maLHP && d.TrangThai == "DangHoc");
        if (hasActive) return Conflict(new { code = "HAS_STUDENTS", message = "Lớp đang có sinh viên theo học, không thể xoá." });
         // Xoá entity
        _db.LopHocPhan.Remove(l);
        try
        {
            await _db.SaveChangesAsync();//lưu
            return NoContent();//204
        }
        catch (DbUpdateException ex)
        {
            return StatusCode(500, new { code = "DB_ERROR", message = ex.InnerException?.Message ?? ex.Message });
        }
    }


    // ================== DS SINH VIÊN TRONG LỚP ==================
    // GET /api/lophocphan/{maLHP}/dangky   (Admin hoặc chính GV của lớp)
    [HttpGet("{maLHP}/dangky")]
    [Authorize(Roles = "GiangVien,Admin")]// Chỉ GV của lớp hoặc Admin
    public async Task<IActionResult> GetStudents(string maLHP)
    {
        var lhp = await _db.LopHocPhan.Include(l => l.GiangVien) // Lấy lớp + GV
                                      .FirstOrDefaultAsync(l => l.MaLHP == maLHP);
        if (lhp is null) return NotFound(); // Không thấy lớp
         // Kiểm tra role Admin
        var isAdmin = User.IsInRole("Admin");
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        var isOwnerTeacher = User.IsInRole("GiangVien") && userId == lhp.MaGV;// Có phải GV của lớp?
        if (!isAdmin && !isOwnerTeacher) return Forbid();// không đủ quyền
          // Lấy danh sách SV đang học lớp
        var list = await _db.DangKyHoc
            .Include(d => d.SinhVien)
            .Where(d => d.MaLHP == maLHP && d.TrangThai == "DangHoc")
            .OrderByDescending(d => d.NgayDangKy)
            .Select(d => new
            {
                d.Id,
                d.SinhVien.MaSV,
                d.SinhVien.HoTen,
                d.SinhVien.Email,
                d.NgayDangKy
            })
            .ToListAsync();

        return Ok(list);
    }

    #region Đổi trạng thái lớp (Mo/Dong/Hoan)

    private static readonly HashSet<string> AllowedStatuses =
        new(StringComparer.OrdinalIgnoreCase) { "Mo", "Dong", "Hoan" }; // Danh sách trạng thái cho phép (không phân biệt hoa thường)

    public sealed record UpdateStatusRequest(string TrangThai);

    // PATCH /api/lophocphan/{maLHP}/status  (Admin)
    [HttpPatch("{maLHP}/status")]
    [Authorize(Roles = "Admin")]// Chỉ Admin
    public async Task<IActionResult> UpdateStatus(string maLHP, [FromBody] UpdateStatusRequest req)
    {
        if (req is null || string.IsNullOrWhiteSpace(req.TrangThai))// Thiếu body hoặc trạng thái rỗng
            return BadRequest(new { code = "MISSING_STATUS", message = "Thiếu trường TrangThai." });
          // Chuẩn hoá trạng thái
        var newStatus = req.TrangThai.Trim();
        if (!AllowedStatuses.Contains(newStatus))
            return BadRequest(new { code = "INVALID_STATUS", message = "Trạng thái phải là Mo/Dong/Hoan." });

        var l = await _db.LopHocPhan.FindAsync(maLHP);// tìm lhp
        if (l is null) return NotFound();

        l.TrangThai = newStatus;
        await _db.SaveChangesAsync();

        return Ok(new { l.MaLHP, l.TrangThai });
    }

    // PATCH /api/lophocphan/status/bulk  (Admin) — đổi trạng thái nhiều lớp cùng lúc
    public sealed record BulkUpdateStatusRequest(IEnumerable<string> MaLHPs, string TrangThai);

    [HttpPatch("status/bulk")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> BulkUpdateStatus([FromBody] BulkUpdateStatusRequest req)
    {
        if (req is null || req.MaLHPs is null)
            return BadRequest(new { code = "MISSING_BODY", message = "Thiếu danh sách MaLHPs." });

        var newStatus = (req.TrangThai ?? "").Trim();
        if (!AllowedStatuses.Contains(newStatus))
            return BadRequest(new { code = "INVALID_STATUS", message = "Trạng thái phải là Mo/Dong/Hoan." });

        var keys = req.MaLHPs.Where(s => !string.IsNullOrWhiteSpace(s))
                             .Select(s => s.Trim())
                             .Distinct(StringComparer.OrdinalIgnoreCase)
                             .ToList();
        if (keys.Count == 0)
            return BadRequest(new { code = "EMPTY_LIST", message = "Danh sách MaLHPs rỗng." });

        var list = await _db.LopHocPhan.Where(l => keys.Contains(l.MaLHP)).ToListAsync();
        if (list.Count == 0) return NotFound(new { code = "NOT_FOUND", message = "Không khớp lớp nào." });

        foreach (var l in list) l.TrangThai = newStatus;
        await _db.SaveChangesAsync();

        return Ok(new { updated = list.Count, status = newStatus });
    }

    #endregion
    // Fallback cho frontend: PUT /api/lophocphan/{maLHP}/trangthai
    [HttpPut("{maLHP}/trangthai")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateStatusPut(string maLHP, [FromBody] UpdateStatusRequest req)
    {
        // Tái sử dụng logic của PATCH
        return await UpdateStatus(maLHP, req);
    }
}
