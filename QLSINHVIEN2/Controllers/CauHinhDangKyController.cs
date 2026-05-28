using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLSINHVIEN2.Data;

namespace QLSINHVIEN2.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class CauHinhDangKyController : ControllerBase
{
    private readonly AppDbContext _db;
    public CauHinhDangKyController(AppDbContext db) => _db = db;


    // GET /api/cauhinhdangky?hocKy=&namHoc= 
    [HttpGet]
    [AllowAnonymous]//ai cũng có thể đọc
                    //Lấy thông tin cấu hình đăng ký học phần cho một học kỳ và năm học cụ thể.

    public async Task<IActionResult> Get([FromQuery] string hocKy, [FromQuery] int namHoc)
    {
        var cfg = await _db.CauHinhDangKy
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.HocKy == hocKy && x.NamHoc == namHoc);

        if (cfg is null) return NotFound();
        return Ok(new { cfg.HocKy, cfg.NamHoc, cfg.NgayBatDau, cfg.NgayKetThuc });
    }

    public sealed record UpsertCfg(string HocKy, int NamHoc, DateTime NgayBatDau, DateTime NgayKetThuc);

    [HttpPut]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Upsert([FromBody] UpsertCfg req)
    {
        var cfg = await _db.CauHinhDangKy
            .FirstOrDefaultAsync(x => x.HocKy == req.HocKy && x.NamHoc == req.NamHoc);

        if (cfg is null)
        {
            cfg = new CauHinhDangKy
            {
                HocKy = req.HocKy,
                NamHoc = req.NamHoc,
                NgayBatDau = req.NgayBatDau,
                NgayKetThuc = req.NgayKetThuc
            };
            _db.CauHinhDangKy.Add(cfg);
        }
        else
        {
            cfg.NgayBatDau = req.NgayBatDau;
            cfg.NgayKetThuc = req.NgayKetThuc;
            // _db.Entry(cfg).State = EntityState.Modified; // không cần, EF đã track
        }

        await _db.SaveChangesAsync();
        return NoContent();
    }


}
