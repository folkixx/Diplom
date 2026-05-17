using Diplom.API.Services;
using Diplom.DTO;
using Diplom.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diplom.API.Controllers;

[ApiController]
[Route("api/projects/{projectId:int}/chat")]
[Authorize]
public class ProjectChatController : ControllerBase
{
    private readonly IProjectChatService _chatService;
    private readonly IProjectRealtimeNotifier _realtime;

    public ProjectChatController(IProjectChatService chatService, IProjectRealtimeNotifier realtime)
    {
        _chatService = chatService;
        _realtime = realtime;
    }

    [HttpGet("messages")]
    [ProducesResponseType(typeof(IReadOnlyList<ProjectChatMessageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ProjectChatMessageDto>>> GetMessages(int projectId, [FromQuery] int limit = 100, CancellationToken ct = default)
    {
        var result = await _chatService.GetByProjectIdAsync(projectId, limit, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return Ok(result.Value);
    }

    [HttpPost("messages")]
    [ProducesResponseType(typeof(ProjectChatMessageDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectChatMessageDto>> SendMessage(int projectId, [FromBody] CreateProjectChatMessageDto dto, CancellationToken ct = default)
    {
        var result = await _chatService.SendAsync(projectId, dto, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        if (result.Value == null) return BadRequest();
        await _realtime.NotifyChatMessageAsync(projectId, result.Value, ct);
        return CreatedAtAction(nameof(GetMessages), new { projectId }, result.Value);
    }
}
