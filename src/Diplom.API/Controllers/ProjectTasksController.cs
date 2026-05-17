using System.Security.Claims;
using Diplom.API.Services;
using Diplom.DTO;
using Diplom.Entities;
using Diplom.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Diplom.API.Controllers;

[ApiController]
[Route("api/projects/{projectId:int}/tasks")]
[Authorize]
public class ProjectTasksController : ControllerBase
{
    private readonly IProjectTaskService _taskService;
    private readonly IProjectRealtimeNotifier _realtime;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationCreationService _notificationCreation;
    private readonly ITaskAttachmentService _attachmentService;

    public ProjectTasksController(
        IProjectTaskService taskService,
        IProjectRealtimeNotifier realtime,
        ICurrentUserService currentUser,
        INotificationCreationService notificationCreation,
        ITaskAttachmentService attachmentService)
    {
        _taskService = taskService;
        _realtime = realtime;
        _currentUser = currentUser;
        _notificationCreation = notificationCreation;
        _attachmentService = attachmentService;
    }

    private string? GetRole() => User.FindFirstValue(ClaimTypes.Role);

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<TaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<TaskDto>>> GetAll(int projectId, CancellationToken ct)
    {
        var result = await _taskService.GetByProjectIdAsync(projectId, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return Ok(result.Value);
    }

    [HttpGet("{taskId:int}")]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskDto>> Get(int projectId, int taskId, CancellationToken ct)
    {
        var result = await _taskService.GetByIdAsync(projectId, taskId, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return Ok(result.Value);
    }

    [HttpPost]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskDto>> Create(int projectId, [FromBody] CreateTaskDto dto, CancellationToken ct)
    {
        // Only Boss and HeadDep can create tasks
        var role = GetRole();
        if (role != RoleConstants.Boss && role != RoleConstants.HeadDep)
            return StatusCode(StatusCodes.Status403Forbidden);

        var result = await _taskService.CreateAsync(projectId, dto, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        if (result.Value != null)
            await _realtime.NotifyTaskCreatedAsync(projectId, result.Value, ct);
        return CreatedAtAction(nameof(Get), new { projectId, taskId = result.Value!.Id }, result.Value);
    }

    [HttpPut("{taskId:int}")]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskDto>> Update(int projectId, int taskId, [FromBody] UpdateTaskDto dto, CancellationToken ct)
    {
        // All roles can update isCompleted; only HeadDep can update other fields
        var role = GetRole();
        if (role != RoleConstants.HeadDep && role != RoleConstants.Boss)
        {
            // Worker / Admin can only toggle isCompleted
            if (dto.Title != null || dto.Description != null || dto.Priority != null ||
                dto.Deadline.HasValue || dto.ColumnId.HasValue)
                return StatusCode(StatusCodes.Status403Forbidden);
        }

        var result = await _taskService.UpdateAsync(projectId, taskId, dto, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return Ok(result.Value);
    }

    [HttpDelete("{taskId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int projectId, int taskId, CancellationToken ct)
    {
        var role = GetRole();
        if (role != RoleConstants.HeadDep) return StatusCode(StatusCodes.Status403Forbidden);

        var result = await _taskService.DeleteAsync(projectId, taskId, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return NoContent();
    }

    [HttpPost("{taskId:int}/assignees/{userId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AssignAssignee(int projectId, int taskId, int userId, CancellationToken ct)
    {
        // Only Boss and HeadDep can assign
        var role = GetRole();
        if (role != RoleConstants.Boss && role != RoleConstants.HeadDep)
            return StatusCode(StatusCodes.Status403Forbidden);

        var result = await _taskService.AssignAssigneeAsync(projectId, taskId, userId, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        var actorId = _currentUser.GetCurrentUserId();
        await _notificationCreation.CreateAndPushAssigneeAssignedAsync(userId, taskId, projectId, actorId, ct);
        return NoContent();
    }

    [HttpDelete("{taskId:int}/assignees/{userId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveAssignee(int projectId, int taskId, int userId, CancellationToken ct)
    {
        var role = GetRole();
        if (role != RoleConstants.Boss && role != RoleConstants.HeadDep)
            return StatusCode(StatusCodes.Status403Forbidden);

        var result = await _taskService.RemoveAssigneeAsync(projectId, taskId, userId, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return NoContent();
    }

    [HttpPut("{taskId:int}/move")]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskDto>> Move(int projectId, int taskId, [FromBody] MoveTaskDto dto, CancellationToken ct)
    {
        // Only HeadDep can move tasks
        if (GetRole() != RoleConstants.HeadDep) return StatusCode(StatusCodes.Status403Forbidden);

        var result = await _taskService.MoveAsync(projectId, taskId, dto, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        if (result.Value != null)
            await _realtime.NotifyTaskMovedAsync(projectId, result.Value, ct);
        return Ok(result.Value);
    }

    [HttpGet("{taskId:int}/comments")]
    [ProducesResponseType(typeof(IReadOnlyList<TaskCommentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<TaskCommentDto>>> GetComments(int projectId, int taskId, CancellationToken ct)
    {
        var result = await _taskService.GetCommentsAsync(projectId, taskId, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return Ok(result.Value);
    }

    [HttpPost("{taskId:int}/comments")]
    [ProducesResponseType(typeof(TaskCommentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskCommentDto>> AddComment(int projectId, int taskId, [FromBody] CreateTaskCommentDto dto, CancellationToken ct)
    {
        var result = await _taskService.AddCommentAsync(projectId, taskId, dto, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        if (result.Value != null)
            await _realtime.NotifyCommentAddedAsync(projectId, taskId, result.Value, ct);
        return CreatedAtAction(nameof(GetComments), new { projectId, taskId }, result.Value);
    }

    [HttpGet("{taskId:int}/activity")]
    [ProducesResponseType(typeof(IReadOnlyList<TaskActivityLogDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<TaskActivityLogDto>>> GetActivityLog(int projectId, int taskId, CancellationToken ct)
    {
        var result = await _taskService.GetActivityLogAsync(projectId, taskId, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return Ok(result.Value);
    }

    [HttpGet("{taskId:int}/attachments")]
    [ProducesResponseType(typeof(IReadOnlyList<TaskAttachmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<TaskAttachmentDto>>> GetAttachments(int projectId, int taskId, CancellationToken ct)
    {
        var result = await _attachmentService.GetByTaskIdAsync(projectId, taskId, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return Ok(result.Value);
    }

    [HttpPost("{taskId:int}/attachments")]
    [ProducesResponseType(typeof(TaskAttachmentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [RequestSizeLimit(20 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 20 * 1024 * 1024)]
    public async Task<ActionResult<TaskAttachmentDto>> UploadAttachment(int projectId, int taskId, IFormFile file, CancellationToken ct)
    {
        if (file == null || file.Length == 0)
            return BadRequest("No file or empty file.");
        var result = await _attachmentService.UploadAsync(projectId, taskId, file.FileName, file.ContentType ?? "application/octet-stream", file.Length, file.OpenReadStream(), ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return CreatedAtAction(nameof(GetAttachments), new { projectId, taskId }, result.Value);
    }

    [HttpGet("{taskId:int}/attachments/{attachmentId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadAttachment(int projectId, int taskId, int attachmentId, CancellationToken ct)
    {
        var download = await _attachmentService.GetDownloadAsync(projectId, taskId, attachmentId, ct);
        if (download == null) return NotFound();
        var (stream, dto) = download.Value;
        if (stream == null || dto == null) return NotFound();
        Response.RegisterForDispose(stream);
        return File(stream, dto.ContentType, dto.FileName);
    }

    [HttpDelete("{taskId:int}/attachments/{attachmentId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAttachment(int projectId, int taskId, int attachmentId, CancellationToken ct)
    {
        var result = await _attachmentService.DeleteAsync(projectId, taskId, attachmentId, ct);
        if (result.Status == ProjectAccessStatus.Forbidden) return StatusCode(StatusCodes.Status403Forbidden);
        if (result.Status == ProjectAccessStatus.NotFound) return NotFound();
        return NoContent();
    }
}
