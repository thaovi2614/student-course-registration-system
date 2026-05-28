using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLSINHVIEN2.Data;

namespace QLSINHVIEN2.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class MonHocController : ControllerBase
{
    private readonly AppDbContext _db;
    public MonHocController(AppDbContext db) => _db = db;

    // Ai cũng xem được danh sách môn
    [HttpGet]
    [AllowAnonymous]//Bất kỳ ai cũng có thể gọi API này mà không cần đăng nhập.
    public async Task<IActionResult> GetAll([FromQuery] string? search = null)
    {
        var q = _db.MonHoc.AsQueryable();
        // Thêm điều kiện tìm kiếm MaMH nếu có
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(m => m.MaMH.Contains(search) || m.TenMH.Contains(search));

        var list = await q
            .Select(m => new { m.MaMH, m.TenMH, m.SoTC, m.MaMH_TienQuyet })
            .ToListAsync();
        return Ok(list);  // 200 OK + JSON danh sách
    }

    // POST /api/monhoc (Admin)
    //Tạo một môn học mới.
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] MonHoc req)
    {
        // Kiểm tra trùng mã môn
        if (await _db.MonHoc.AnyAsync(x => x.MaMH == req.MaMH))
            return Conflict(new { code = "DUPLICATE", message = "Mã môn đã tồn tại" });
        // kiểm tra hợp lệ môn tiên quyết (nếu client gửi)
        if (!string.IsNullOrWhiteSpace(req.MaMH_TienQuyet))
        {
            if (req.MaMH_TienQuyet == req.MaMH)
                return BadRequest(new { code = "SELF_PREREQ", message = "Môn tiên quyết không được trùng chính nó" });

            var exists = await _db.MonHoc.AnyAsync(x => x.MaMH == req.MaMH_TienQuyet);
            if (!exists) return BadRequest(new { code = "PREREQ_NOT_FOUND", message = "Môn tiên quyết không tồn tại" });
        }
         // Tạo bản ghi mới
        _db.MonHoc.Add(new MonHoc
        {
            MaMH = req.MaMH,
            TenMH = req.TenMH,
            SoTC = req.SoTC,
            MaMH_TienQuyet = string.IsNullOrWhiteSpace(req.MaMH_TienQuyet) ? null : req.MaMH_TienQuyet
        });

        await _db.SaveChangesAsync();// Lưu thay đổi
        return CreatedAtAction(nameof(GetAll), null);  // 201 Created (trỏ về GET danh sách)
    }

    // PUT /api/monhoc/{maMH} (Admin)
    //Cập nhật thông tin của một môn học đã tồn tại.
    [HttpPut("{maMH}")] // PUT /api/monhoc/maMH
    [Authorize(Roles = "Admin")]// chỉ admin được cập nhật
    public async Task<IActionResult> Update(string maMH, [FromBody] MonHoc req)
    {
        var m = await _db.MonHoc.FindAsync(maMH);// Tìm theo khóa chính
        if (m is null) return NotFound();  // 404 nếu không có
         // Validate môn tiên quyết (nếu có)
        if (!string.IsNullOrWhiteSpace(req.MaMH_TienQuyet))
        {
            if (req.MaMH_TienQuyet == maMH)
                return BadRequest(new { code = "SELF_PREREQ", message = "Môn tiên quyết không được trùng chính nó" });

            var exists = await _db.MonHoc.AnyAsync(x => x.MaMH == req.MaMH_TienQuyet);
            if (!exists) return BadRequest(new { code = "PREREQ_NOT_FOUND", message = "Môn tiên quyết không tồn tại" });
        }
        // Cập nhật field cho entity đã truy vấn
        m.TenMH = req.TenMH;
        m.SoTC = req.SoTC;
        m.MaMH_TienQuyet = string.IsNullOrWhiteSpace(req.MaMH_TienQuyet) ? null : req.MaMH_TienQuyet;
        await _db.SaveChangesAsync();//luu
        return NoContent();// trả về 204
    }
    // DELETE /api/monhoc/{maMH} (Admin)
    //Xóa một môn học.
    [HttpDelete("{maMH}")]
    [Authorize(Roles = "Admin")]// Admin mới được phép sử dụng
    public async Task<IActionResult> Delete(string maMH)
    {
        var m = await _db.MonHoc.FindAsync(maMH);
        if (m is null) return NotFound();
        _db.MonHoc.Remove(m);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // POST /api/monhoc/{maMH}/tienquyet (Admin)
    // Vì DB  CHỈ có 1 cột MaMH_TienQuyet, nên nếu client gửi "bulk list",
    // lấy phần tử đầu tiên (hoặc null nếu mảng rỗng).
    //Cập nhật môn học tiên quyết cho một môn học cụ thể
    public sealed record PrereqBulkRequest(IEnumerable<string>? MaMHTienQuyet);
    [HttpPost("{maMH}/tienquyet")]
    [Authorize(Roles = "Admin")]// Admin mới được phép sử dụng
    public async Task<IActionResult> SetPrereq(string maMH, [FromBody] PrereqBulkRequest body)
    {
        var m = await _db.MonHoc.FindAsync(maMH);
        if (m is null) return NotFound();
        var first = body.MaMHTienQuyet?.FirstOrDefault();
        m.MaMH_TienQuyet = string.IsNullOrWhiteSpace(first) ? null : first;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
