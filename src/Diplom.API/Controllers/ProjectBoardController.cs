using System.Security.Claims;
using Diplom.API.Services;
using Diplom.DTO;
using Diplom.Entities;
using Diplom.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diplom.API.Controllers;

/// <summary>Канбан-доска проекта. Доступ только у участников проекта. Колонки сортируются по OrderIndex.</summary>
[ApiController]
[Route("api/projects/{projectId:int}/board")]
[Authorize]
public class ProjectBoardController : ControllerBase
{
    private readonly IBoardService _boardService;
    private readonly IProjectRealtimeNotifier _realtime;

    public ProjectBoardController(IBoardService boardService, IProjectRealtimeNotifier realtime)
    {
        _boardService = boardService;
        _realtime = realtime;
    }

    private string? GetRole() => User.FindFirstValue(ClaimTypes.Role);

    [HttpGet]
    [ProducesResponseType(typeof(BoardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BoardDto>> Get(int projectId, CancellationToken ct)
    {
        var result = await _boardService.GetByProjectIdAsync(projectId, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return Ok(result.Value);
    }

    [HttpPost]
    [ProducesResponseType(typeof(BoardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BoardDto>> Create(int projectId, [FromBody] CreateBoardDto dto, CancellationToken ct)
    {
        // Only HeadDep can create boards
        if (GetRole() != RoleConstants.HeadDep) return StatusCode(StatusCodes.Status403Forbidden);
        var result = await _boardService.CreateAsync(projectId, dto, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return Ok(result.Value);
    }

    [HttpPut]
    [ProducesResponseType(typeof(BoardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BoardDto>> Update(int projectId, [FromBody] UpdateBoardDto dto, CancellationToken ct)
    {
        if (GetRole() != RoleConstants.HeadDep) return StatusCode(StatusCodes.Status403Forbidden);
        var getResult = await _boardService.GetByProjectIdAsync(projectId, ct);
        if (getResult.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (getResult.Status == ProjectAccessStatus.NotFound || getResult.Value == null) return NotFound();
        var result = await _boardService.UpdateAsync(getResult.Value.Id, dto, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return Ok(result.Value);
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int projectId, CancellationToken ct)
    {
        if (GetRole() != RoleConstants.HeadDep) return StatusCode(StatusCodes.Status403Forbidden);
        var getResult = await _boardService.GetByProjectIdAsync(projectId, ct);
        if (getResult.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (getResult.Status == ProjectAccessStatus.NotFound || getResult.Value == null) return NotFound();
        var result = await _boardService.DeleteAsync(getResult.Value.Id, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return NoContent();
    }

    [HttpGet("columns")]
    [ProducesResponseType(typeof(IReadOnlyList<BoardColumnDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<BoardColumnDto>>> GetColumns(int projectId, CancellationToken ct)
    {
        var boardResult = await _boardService.GetByProjectIdAsync(projectId, ct);
        if (boardResult.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (boardResult.Status == ProjectAccessStatus.NotFound || boardResult.Value == null) return NotFound();
        var result = await _boardService.GetColumnsAsync(boardResult.Value.Id, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return Ok(result.Value);
    }

    [HttpGet("columns/{columnId:int}")]
    [ProducesResponseType(typeof(BoardColumnDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BoardColumnDto>> GetColumn(int projectId, int columnId, CancellationToken ct)
    {
        var boardResult = await _boardService.GetByProjectIdAsync(projectId, ct);
        if (boardResult.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (boardResult.Status == ProjectAccessStatus.NotFound || boardResult.Value == null) return NotFound();
        var result = await _boardService.GetColumnByIdAsync(boardResult.Value.Id, columnId, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return Ok(result.Value);
    }

    [HttpPost("columns")]
    [ProducesResponseType(typeof(BoardColumnDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BoardColumnDto>> CreateColumn(int projectId, [FromBody] CreateBoardColumnDto dto, CancellationToken ct)
    {
        // Only HeadDep can create columns
        if (GetRole() != RoleConstants.HeadDep) return StatusCode(StatusCodes.Status403Forbidden);
        var boardResult = await _boardService.GetByProjectIdAsync(projectId, ct);
        if (boardResult.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (boardResult.Status == ProjectAccessStatus.NotFound || boardResult.Value == null) return NotFound();
        var result = await _boardService.CreateColumnAsync(boardResult.Value.Id, dto, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        await _realtime.NotifyColumnCreatedAsync(projectId, result.Value!, ct);
        return CreatedAtAction(nameof(GetColumn), new { projectId, columnId = result.Value!.Id }, result.Value);
    }

    [HttpPut("columns/{columnId:int}")]
    [ProducesResponseType(typeof(BoardColumnDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BoardColumnDto>> UpdateColumn(int projectId, int columnId, [FromBody] UpdateBoardColumnDto dto, CancellationToken ct)
    {
        if (GetRole() != RoleConstants.HeadDep) return StatusCode(StatusCodes.Status403Forbidden);
        var boardResult = await _boardService.GetByProjectIdAsync(projectId, ct);
        if (boardResult.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (boardResult.Status == ProjectAccessStatus.NotFound || boardResult.Value == null) return NotFound();
        var result = await _boardService.UpdateColumnAsync(boardResult.Value.Id, columnId, dto, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return Ok(result.Value);
    }

    [HttpDelete("columns/{columnId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteColumn(int projectId, int columnId, CancellationToken ct)
    {
        if (GetRole() != RoleConstants.HeadDep) return StatusCode(StatusCodes.Status403Forbidden);
        var boardResult = await _boardService.GetByProjectIdAsync(projectId, ct);
        if (boardResult.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (boardResult.Status == ProjectAccessStatus.NotFound || boardResult.Value == null) return NotFound();
        var result = await _boardService.DeleteColumnAsync(boardResult.Value.Id, columnId, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return NoContent();
    }

    [HttpPut("columns/reorder")]
    [ProducesResponseType(typeof(IReadOnlyList<BoardColumnDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<BoardColumnDto>>> ReorderColumns(int projectId, [FromBody] ReorderColumnsDto dto, CancellationToken ct)
    {
        if (GetRole() != RoleConstants.HeadDep) return StatusCode(StatusCodes.Status403Forbidden);
        var boardResult = await _boardService.GetByProjectIdAsync(projectId, ct);
        if (boardResult.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (boardResult.Status == ProjectAccessStatus.NotFound || boardResult.Value == null) return NotFound();
        var result = await _boardService.ReorderColumnsAsync(boardResult.Value.Id, dto, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return Ok(result.Value);
    }
}
