using Diplom.DTO;
using Diplom.Entities;
using Diplom.Repositories;

namespace Diplom.Services;

public class ProjectTaskService : IProjectTaskService
{
    private const string ActivityColumnChanged = "ColumnChanged";
    private const string ActivityAssigneeAdded = "AssigneeAdded";
    private const string ActivityAssigneeRemoved = "AssigneeRemoved";

    private readonly IProjectTaskRepository _taskRepository;
    private readonly IBoardColumnRepository _columnRepository;
    private readonly IBoardRepository _boardRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IUserRepository _userRepository;
    private readonly ITaskCommentRepository _commentRepository;
    private readonly ITaskActivityLogRepository _activityLogRepository;
    private readonly ITaskAttachmentService _attachmentService;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationCreationService _notificationCreation;

    public ProjectTaskService(
        IProjectTaskRepository taskRepository,
        IBoardColumnRepository columnRepository,
        IBoardRepository boardRepository,
        IProjectRepository projectRepository,
        IUserRepository userRepository,
        ITaskCommentRepository commentRepository,
        ITaskActivityLogRepository activityLogRepository,
        ITaskAttachmentService attachmentService,
        ICurrentUserService currentUser,
        INotificationCreationService notificationCreation)
    {
        _taskRepository = taskRepository;
        _columnRepository = columnRepository;
        _boardRepository = boardRepository;
        _projectRepository = projectRepository;
        _userRepository = userRepository;
        _commentRepository = commentRepository;
        _activityLogRepository = activityLogRepository;
        _attachmentService = attachmentService;
        _currentUser = currentUser;
        _notificationCreation = notificationCreation;
    }

    private async Task<ProjectAccessStatus> CheckProjectAccessAsync(int projectId, CancellationToken ct)
    {
        var userId = _currentUser.GetCurrentUserId();
        if (userId == null) return ProjectAccessStatus.Forbidden;
        // Boss can view any project
        var role = _currentUser.GetCurrentUserRole();
        if (role == RoleConstants.Boss) return ProjectAccessStatus.Ok;
        return await _projectRepository.IsMemberAsync(projectId, userId.Value, ct)
            ? ProjectAccessStatus.Ok
            : ProjectAccessStatus.Forbidden;
    }

    private static string NormalizePriority(string? p)
    {
        if (string.IsNullOrWhiteSpace(p)) return "Medium";
        var v = p.Trim();
        if (v.Equals("Low", StringComparison.OrdinalIgnoreCase)) return "Low";
        if (v.Equals("High", StringComparison.OrdinalIgnoreCase)) return "High";
        return "Medium";
    }

    public async Task<ProjectResult<TaskDto>> GetByIdAsync(int projectId, int taskId, CancellationToken ct = default)
    {
        var access = await CheckProjectAccessAsync(projectId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectResult<TaskDto>(null, access);
        var task = await _taskRepository.GetByIdWithAssigneesAsync(taskId, ct);
        if (task == null || task.ProjectId != projectId)
            return new ProjectResult<TaskDto>(null, ProjectAccessStatus.NotFound);
        return new ProjectResult<TaskDto>(ToTaskDto(task), ProjectAccessStatus.Ok);
    }

    public async Task<ProjectResult<IReadOnlyList<TaskDto>>> GetByProjectIdAsync(int projectId, CancellationToken ct = default)
    {
        var access = await CheckProjectAccessAsync(projectId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectResult<IReadOnlyList<TaskDto>>(null, access);
        var tasks = await _taskRepository.GetByProjectIdAsync(projectId, ct);
        return new ProjectResult<IReadOnlyList<TaskDto>>(tasks.Select(ToTaskDto).ToList(), ProjectAccessStatus.Ok);
    }

    public async Task<ProjectResult<TaskDto>> CreateAsync(int projectId, CreateTaskDto dto, CancellationToken ct = default)
    {
        var userId = _currentUser.GetCurrentUserId();
        if (userId == null)
            return new ProjectResult<TaskDto>(null, ProjectAccessStatus.Forbidden);
        var access = await CheckProjectAccessAsync(projectId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectResult<TaskDto>(null, access);
        var column = await _columnRepository.GetByIdAsync(dto.ColumnId, ct);
        if (column == null)
            return new ProjectResult<TaskDto>(null, ProjectAccessStatus.NotFound);
        var board = await _boardRepository.GetByIdAsync(column.BoardId, ct);
        if (board == null || board.ProjectId != projectId)
            return new ProjectResult<TaskDto>(null, ProjectAccessStatus.NotFound);
        var orderIndex = await _taskRepository.GetNextOrderIndexInColumnAsync(dto.ColumnId, ct);
        var task = new ProjectTask
        {
            Title = dto.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
            Priority = NormalizePriority(dto.Priority),
            Deadline = dto.Deadline,
            ColumnId = dto.ColumnId,
            OrderIndex = orderIndex,
            ProjectId = projectId,
            CreatedBy = userId.Value,
            CreatedAt = DateTime.UtcNow
        };
        task = await _taskRepository.AddAsync(task, ct);
        var created = await _taskRepository.GetByIdWithAssigneesAsync(task.Id, ct);
        return new ProjectResult<TaskDto>(ToTaskDto(created ?? task), ProjectAccessStatus.Ok);
    }

    public async Task<ProjectResult<TaskDto>> UpdateAsync(int projectId, int taskId, UpdateTaskDto dto, CancellationToken ct = default)
    {
        var access = await CheckProjectAccessAsync(projectId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectResult<TaskDto>(null, access);
        var task = await _taskRepository.GetByIdAsync(taskId, ct);
        if (task == null || task.ProjectId != projectId)
            return new ProjectResult<TaskDto>(null, ProjectAccessStatus.NotFound);
        if (dto.ColumnId.HasValue)
        {
            var column = await _columnRepository.GetByIdAsync(dto.ColumnId.Value, ct);
            if (column == null)
                return new ProjectResult<TaskDto>(null, ProjectAccessStatus.NotFound);
            var board = await _boardRepository.GetByIdAsync(column.BoardId, ct);
            if (board == null || board.ProjectId != projectId)
                return new ProjectResult<TaskDto>(null, ProjectAccessStatus.NotFound);
        }
        await _taskRepository.UpdateAsync(taskId, t =>
        {
            if (dto.Title != null) t.Title = dto.Title.Trim();
            if (dto.Description != null) t.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
            if (dto.Priority != null) t.Priority = NormalizePriority(dto.Priority);
            if (dto.Deadline.HasValue) t.Deadline = dto.Deadline;
            if (dto.ColumnId.HasValue) t.ColumnId = dto.ColumnId.Value;
            if (dto.IsCompleted.HasValue) t.IsCompleted = dto.IsCompleted.Value;
        }, ct);
        task = await _taskRepository.GetByIdWithAssigneesAsync(taskId, ct);
        return new ProjectResult<TaskDto>(ToTaskDto(task!), ProjectAccessStatus.Ok);
    }

    public async Task<ProjectOperationResult> DeleteAsync(int projectId, int taskId, CancellationToken ct = default)
    {
        var access = await CheckProjectAccessAsync(projectId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectOperationResult(access);
        var task = await _taskRepository.GetByIdAsync(taskId, ct);
        if (task == null || task.ProjectId != projectId)
            return new ProjectOperationResult(ProjectAccessStatus.NotFound);
        await _attachmentService.DeleteAllForTaskAsync(projectId, taskId, ct);
        await _taskRepository.DeleteAsync(taskId, ct);
        return new ProjectOperationResult(ProjectAccessStatus.Ok);
    }

    public async Task<ProjectOperationResult> AssignAssigneeAsync(int projectId, int taskId, int userId, CancellationToken ct = default)
    {
        var access = await CheckProjectAccessAsync(projectId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectOperationResult(access);
        var task = await _taskRepository.GetByIdAsync(taskId, ct);
        if (task == null || task.ProjectId != projectId)
            return new ProjectOperationResult(ProjectAccessStatus.NotFound);
        var isMember = await _projectRepository.IsMemberAsync(projectId, userId, ct);
        if (!isMember)
            return new ProjectOperationResult(ProjectAccessStatus.Forbidden);
        await _taskRepository.AddAssigneeAsync(taskId, userId, ct);
        var actorId = _currentUser.GetCurrentUserId();
        if (actorId.HasValue)
        {
            var assignedUser = await _userRepository.GetByIdAsync(userId, ct);
            await _activityLogRepository.AddAsync(new TaskActivityLog
            {
                TaskId = taskId,
                UserId = actorId.Value,
                CreatedAt = DateTime.UtcNow,
                ActivityType = ActivityAssigneeAdded,
                Description = assignedUser != null ? $"Исполнитель добавлен: {assignedUser.Email}" : "Исполнитель добавлен",
                JsonData = $"{{\"AffectedUserId\":{userId}}}"
            }, ct);
        }
        return new ProjectOperationResult(ProjectAccessStatus.Ok);
    }

    public async Task<ProjectOperationResult> RemoveAssigneeAsync(int projectId, int taskId, int userId, CancellationToken ct = default)
    {
        var access = await CheckProjectAccessAsync(projectId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectOperationResult(access);
        var task = await _taskRepository.GetByIdAsync(taskId, ct);
        if (task == null || task.ProjectId != projectId)
            return new ProjectOperationResult(ProjectAccessStatus.NotFound);
        var removed = await _taskRepository.RemoveAssigneeAsync(taskId, userId, ct);
        if (removed)
        {
            var actorId = _currentUser.GetCurrentUserId();
            if (actorId.HasValue)
            {
                var removedUser = await _userRepository.GetByIdAsync(userId, ct);
                await _activityLogRepository.AddAsync(new TaskActivityLog
                {
                    TaskId = taskId,
                    UserId = actorId.Value,
                    CreatedAt = DateTime.UtcNow,
                    ActivityType = ActivityAssigneeRemoved,
                    Description = removedUser != null ? $"Исполнитель снят: {removedUser.Email}" : "Исполнитель снят",
                    JsonData = $"{{\"AffectedUserId\":{userId}}}"
                }, ct);
            }
        }
        return removed ? new ProjectOperationResult(ProjectAccessStatus.Ok) : new ProjectOperationResult(ProjectAccessStatus.NotFound);
    }

    public async Task<ProjectResult<TaskDto>> MoveAsync(int projectId, int taskId, MoveTaskDto dto, CancellationToken ct = default)
    {
        var userId = _currentUser.GetCurrentUserId();
        var access = await CheckProjectAccessAsync(projectId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectResult<TaskDto>(null, access);
        var task = await _taskRepository.GetByIdAsync(taskId, ct);
        if (task == null || task.ProjectId != projectId)
            return new ProjectResult<TaskDto>(null, ProjectAccessStatus.NotFound);
        var column = await _columnRepository.GetByIdAsync(dto.ColumnId, ct);
        if (column == null)
            return new ProjectResult<TaskDto>(null, ProjectAccessStatus.NotFound);
        var board = await _boardRepository.GetByIdAsync(column.BoardId, ct);
        if (board == null || board.ProjectId != projectId)
            return new ProjectResult<TaskDto>(null, ProjectAccessStatus.NotFound);
        var oldColumn = await _columnRepository.GetByIdAsync(task.ColumnId, ct);
        var moved = await _taskRepository.MoveToColumnAsync(taskId, dto.ColumnId, dto.OrderIndex, ct);
        if (moved == null)
            return new ProjectResult<TaskDto>(null, ProjectAccessStatus.NotFound);
        if (userId.HasValue && task.ColumnId != dto.ColumnId)
        {
            var desc = oldColumn != null && column != null
                ? $"Колонка: {oldColumn.Title} → {column.Title}"
                : "Колонка изменена";
            await _activityLogRepository.AddAsync(new TaskActivityLog
            {
                TaskId = taskId,
                UserId = userId.Value,
                CreatedAt = DateTime.UtcNow,
                ActivityType = ActivityColumnChanged,
                Description = desc,
                JsonData = $"{{\"OldColumnId\":{task.ColumnId},\"NewColumnId\":{dto.ColumnId}}}"
            }, ct);
            var withAssignees = await _taskRepository.GetByIdWithAssigneesAsync(moved.Id, ct);
            var recipientIds = withAssignees?.Assignees?.Select(a => a.UserId).ToList() ?? new List<int>();
            if (recipientIds.Count > 0)
                await _notificationCreation.CreateAndPushStatusChangedAsync(recipientIds, taskId, projectId, moved.Title, column!.Title, ct);
        }
        var withAssigneesResult = await _taskRepository.GetByIdWithAssigneesAsync(moved.Id, ct);
        return new ProjectResult<TaskDto>(ToTaskDto(withAssigneesResult ?? moved), ProjectAccessStatus.Ok);
    }

    public async Task<ProjectResult<IReadOnlyList<TaskCommentDto>>> GetCommentsAsync(int projectId, int taskId, CancellationToken ct = default)
    {
        var access = await CheckProjectAccessAsync(projectId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectResult<IReadOnlyList<TaskCommentDto>>(null, access);
        var task = await _taskRepository.GetByIdAsync(taskId, ct);
        if (task == null || task.ProjectId != projectId)
            return new ProjectResult<IReadOnlyList<TaskCommentDto>>(null, ProjectAccessStatus.NotFound);
        var comments = await _commentRepository.GetByTaskIdAsync(taskId, ct);
        var dtos = comments.Select(c => new TaskCommentDto(c.Id, c.TaskId, c.UserId, c.User?.Email ?? "", c.Content, c.CreatedAt)).ToList();
        return new ProjectResult<IReadOnlyList<TaskCommentDto>>(dtos, ProjectAccessStatus.Ok);
    }

    public async Task<ProjectResult<TaskCommentDto>> AddCommentAsync(int projectId, int taskId, CreateTaskCommentDto dto, CancellationToken ct = default)
    {
        var userId = _currentUser.GetCurrentUserId();
        if (userId == null)
            return new ProjectResult<TaskCommentDto>(null, ProjectAccessStatus.Forbidden);
        var access = await CheckProjectAccessAsync(projectId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectResult<TaskCommentDto>(null, access);
        var task = await _taskRepository.GetByIdAsync(taskId, ct);
        if (task == null || task.ProjectId != projectId)
            return new ProjectResult<TaskCommentDto>(null, ProjectAccessStatus.NotFound);
        var content = (dto.Content ?? "").Trim();
        if (content.Length == 0)
            return new ProjectResult<TaskCommentDto>(null, ProjectAccessStatus.NotFound);
        var comment = new TaskComment { TaskId = taskId, UserId = userId.Value, Content = content, CreatedAt = DateTime.UtcNow };
        comment = await _commentRepository.AddAsync(comment, ct);
        var user = await _userRepository.GetByIdAsync(comment.UserId, ct);
        return new ProjectResult<TaskCommentDto>(
            new TaskCommentDto(comment.Id, comment.TaskId, comment.UserId, user?.Email ?? "", comment.Content, comment.CreatedAt),
            ProjectAccessStatus.Ok);
    }

    public async Task<ProjectResult<IReadOnlyList<TaskActivityLogDto>>> GetActivityLogAsync(int projectId, int taskId, CancellationToken ct = default)
    {
        var access = await CheckProjectAccessAsync(projectId, ct);
        if (access != ProjectAccessStatus.Ok)
            return new ProjectResult<IReadOnlyList<TaskActivityLogDto>>(null, access);
        var task = await _taskRepository.GetByIdAsync(taskId, ct);
        if (task == null || task.ProjectId != projectId)
            return new ProjectResult<IReadOnlyList<TaskActivityLogDto>>(null, ProjectAccessStatus.NotFound);
        var logs = await _activityLogRepository.GetByTaskIdAsync(taskId, ct);
        var dtos = logs.Select(l => new TaskActivityLogDto(l.Id, l.TaskId, l.UserId, l.User?.Email ?? "", l.CreatedAt, l.ActivityType, l.Description, l.JsonData)).ToList();
        return new ProjectResult<IReadOnlyList<TaskActivityLogDto>>(dtos, ProjectAccessStatus.Ok);
    }

    private static TaskDto ToTaskDto(ProjectTask t)
    {
        var assignees = t.Assignees?.Select(a => new TaskAssigneeDto(a.UserId, a.User?.Email ?? "")).ToList() ?? new List<TaskAssigneeDto>();
        return new TaskDto(
            t.Id,
            t.Title,
            t.Description,
            t.Priority,
            t.Deadline,
            t.ColumnId,
            t.OrderIndex,
            t.ProjectId,
            t.CreatedBy,
            t.CreatedAt,
            t.IsCompleted,
            assignees);
    }
}
