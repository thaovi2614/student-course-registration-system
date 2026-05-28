//TEST API CHAY CHUA???
using Microsoft.AspNetCore.Mvc;

namespace QLSINHVIEN2.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok("✅ API is working!");
}
