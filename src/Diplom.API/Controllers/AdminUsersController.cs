using Diplom.DTO;
using Diplom.Entities;
using Diplom.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diplom.API.Controllers;

/// <summary>
/// Управление пользователями (только для роли Admin).
/// Middleware RoleCheckingMiddleware блокирует доступ к /api/admin/* для не-Admin.
/// </summary>
[ApiController]
[Route("api/admin/users")]
[Authorize]
public class AdminUsersController : ControllerBase
{
    private readonly IUserRepository _userRepository;

    public AdminUsersController(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<UserDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> GetAll(CancellationToken ct)
    {
        var users = await _userRepository.GetAllAsync(ct);
        var dtos = users.Select(u => new UserDto(u.Id, u.Username, u.Email, u.Role, u.CreatedAt)).ToList();
        return Ok(dtos);
    }

    [HttpPost]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UserDto>> Create([FromBody] CreateUserRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest("Username and password are required.");

        if (!RoleConstants.All.Contains(request.Role))
            return BadRequest($"Invalid role. Allowed: {string.Join(", ", RoleConstants.All)}");

        var existing = await _userRepository.GetByUsernameAsync(request.Username.Trim(), ct);
        if (existing != null)
            return BadRequest("Username already exists.");

        var user = new User
        {
            Username = request.Username.Trim(),
            Email = $"{request.Username.Trim().ToLowerInvariant()}@system.local",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, BCrypt.Net.BCrypt.GenerateSalt(12)),
            Role = request.Role,
            CreatedAt = DateTime.UtcNow
        };

        user = await _userRepository.AddAsync(user, ct);
        return CreatedAtAction(nameof(GetAll), new UserDto(user.Id, user.Username, user.Email, user.Role, user.CreatedAt));
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var deleted = await _userRepository.DeleteAsync(id, ct);
        if (!deleted) return NotFound();
        return NoContent();
    }
}
