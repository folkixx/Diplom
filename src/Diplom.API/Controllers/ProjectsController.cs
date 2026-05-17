using Diplom.DTO;
using Diplom.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diplom.API.Controllers;

/// <summary>
/// Доступ к проектам только у участников. Чтение/изменение — только свои проекты (где пользователь в участниках).
/// Проверки доступа выполняются в сервисе и отражаются в коде контроллера (403/404 по статусу результата).
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProjectsController : ControllerBase
{
    private readonly IProjectService _projectService;

    public ProjectsController(IProjectService projectService)
    {
        _projectService = projectService;
    }

    /// <summary>Проекты, в которых текущий пользователь является участником.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProjectDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProjectDto>>> GetMyProjects(CancellationToken ct)
    {
        var list = await _projectService.GetMyProjectsAsync(ct);
        return Ok(list);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ProjectDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectDto>> GetById(int id, CancellationToken ct)
    {
        var result = await _projectService.GetByIdAsync(id, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return Ok(result.Value);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ProjectDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ProjectDto>> Create([FromBody] CreateProjectDto dto, CancellationToken ct)
    {
        var project = await _projectService.CreateAsync(dto, ct);
        if (project == null) return Unauthorized();
        return CreatedAtAction(nameof(GetById), new { id = project.Id }, project);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ProjectDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectDto>> Update(int id, [FromBody] UpdateProjectDto dto, CancellationToken ct)
    {
        var result = await _projectService.UpdateAsync(id, dto, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return Ok(result.Value);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await _projectService.DeleteAsync(id, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return NoContent();
    }

    [HttpGet("{id:int}/members")]
    [ProducesResponseType(typeof(IReadOnlyList<ProjectMemberDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ProjectMemberDto>>> GetMembers(int id, CancellationToken ct)
    {
        var result = await _projectService.GetMembersAsync(id, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return Ok(result.Value);
    }

    [HttpPost("{id:int}/members")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddMember(int id, [FromBody] AddProjectMemberDto dto, CancellationToken ct)
    {
        var result = await _projectService.AddMemberAsync(id, dto, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return NoContent();
    }

    [HttpDelete("{id:int}/members/{userId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveMember(int id, int userId, CancellationToken ct)
    {
        var result = await _projectService.RemoveMemberAsync(id, userId, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return NoContent();
    }
}
