using Microsoft.AspNetCore.Mvc;

namespace Diplom.API.Controllers;

/// <summary>
/// Эндпоинты только для роли Admin. Доступ проверяется middleware по префиксу /api/admin.
/// </summary>
[ApiController]
[Route("api/admin/[controller]")]
public class AdminController : ControllerBase
{
    [HttpGet("info")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetInfo()
    {
        return Ok(new
        {
            message = "Admin area. Access granted.",
            user = User.Identity?.Name ?? User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value
        });
    }
}
