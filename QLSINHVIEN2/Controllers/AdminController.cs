using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLSINHVIEN2.Data;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
namespace QLSINHVIEN2.Controllers;

[ApiController]
[Route("api/admin")]// Route gốc = "api/admin"
[Authorize(Roles = "Admin")]
public sealed class AdminController : ControllerBase
{
    private readonly AppDbContext _db;
    public AdminController(AppDbContext db) => _db = db;
    public sealed class AdminMeDto
    {
        public string? MaAdmin { get; set; }
        public string? HoTen   { get; set; }
        public string? Khoa    { get; set; }
        public string? Email   { get; set; }
        public string? Role    { get; set; }
    }

    [HttpGet("me")]// lấy thông tin
    public async Task<ActionResult<AdminMeDto>> Me()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (string.IsNullOrWhiteSpace(sub)) return Unauthorized();

        var gv = await _db.GiangVien.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.MaGV == sub);
        if (gv == null) return NotFound();

        return new AdminMeDto{
            MaAdmin = gv.MaGV,
            HoTen   = gv.HoTen,
            Khoa    = gv.Khoa,
            Email   = gv.Email,
            Role    = gv.Role ?? "Admin"
        };
    }

    // GET /api/admin/giangvien
    //lấy danh sách giảng viên
    [HttpGet("giangvien")]
    public async Task<IActionResult> GetGiangVien()
    {
        var list = await _db.GiangVien
            .Select(g => new { g.MaGV, g.HoTen, g.Khoa, g.Email })
            .OrderBy(g => g.HoTen)
            .ToListAsync();

        return Ok(list);
    }
}
