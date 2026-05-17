using Diplom.DTO;

namespace Diplom.Services;

public interface IProjectTaskService
{
    Task<ProjectResult<TaskDto>> GetByIdAsync(int projectId, int taskId, CancellationToken ct = default);
    Task<ProjectResult<IReadOnlyList<TaskDto>>> GetByProjectIdAsync(int projectId, CancellationToken ct = default);
    Task<ProjectResult<TaskDto>> CreateAsync(int projectId, CreateTaskDto dto, CancellationToken ct = default);
    Task<ProjectResult<TaskDto>> UpdateAsync(int projectId, int taskId, UpdateTaskDto dto, CancellationToken ct = default);
    Task<ProjectOperationResult> DeleteAsync(int projectId, int taskId, CancellationToken ct = default);
    Task<ProjectOperationResult> AssignAssigneeAsync(int projectId, int taskId, int userId, CancellationToken ct = default);
    Task<ProjectOperationResult> RemoveAssigneeAsync(int projectId, int taskId, int userId, CancellationToken ct = default);
    Task<ProjectResult<TaskDto>> MoveAsync(int projectId, int taskId, MoveTaskDto dto, CancellationToken ct = default);
    Task<ProjectResult<IReadOnlyList<TaskCommentDto>>> GetCommentsAsync(int projectId, int taskId, CancellationToken ct = default);
    Task<ProjectResult<TaskCommentDto>> AddCommentAsync(int projectId, int taskId, CreateTaskCommentDto dto, CancellationToken ct = default);
    Task<ProjectResult<IReadOnlyList<TaskActivityLogDto>>> GetActivityLogAsync(int projectId, int taskId, CancellationToken ct = default);
}
