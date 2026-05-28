using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using QLSINHVIEN2.Data;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _cfg;
    public AuthController(AppDbContext db, IConfiguration cfg) { _db = db; _cfg = cfg; }

    public record LoginRequest(string Username, string Password);

    [HttpPost("login")]
    [ProducesResponseType(typeof(object), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        // Tìm SV
        var sv = await _db.SinhVien.FirstOrDefaultAsync(x =>
            x.MaSV == req.Username || x.Email == req.Username);
        if (sv is not null && sv.MatKhau == req.Password)
            return Ok(GenerateToken(sv.MaSV, sv.Role, new { sv.MaSV, sv.HoTen, sv.Email }));

        // Tìm GV
        var gv = await _db.GiangVien.FirstOrDefaultAsync(x =>
            x.MaGV == req.Username || x.Email == req.Username);
        if (gv is not null && gv.MatKhau == req.Password)
            return Ok(GenerateToken(gv.MaGV, gv.Role, new { gv.MaGV, gv.HoTen, gv.Email }));

        return Unauthorized(new { message = "Sai tài khoản hoặc mật khẩu" });
    }

    private object GenerateToken(string subject, string role, object profile)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_cfg["Jwt:Secret"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expires = DateTime.UtcNow.AddHours(6);

        var claims = new List<Claim> {
            new(JwtRegisteredClaimNames.Sub, subject),
            //
            new(ClaimTypes.NameIdentifier, subject),
            //
            new(ClaimTypes.Role, role)
        };

        var jwt = new JwtSecurityToken(
            issuer: _cfg["Jwt:Issuer"], audience: _cfg["Jwt:Audience"],
            claims: claims, expires: expires, signingCredentials: creds);

        return new
        {
            token = new JwtSecurityTokenHandler().WriteToken(jwt),
            expiresAt = expires,
            role,
            profile
        };
    }
}

