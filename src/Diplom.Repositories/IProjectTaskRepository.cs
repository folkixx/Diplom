using Diplom.Entities;

namespace Diplom.Repositories;

public interface IProjectTaskRepository
{
    Task<ProjectTask?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ProjectTask?> GetByIdWithAssigneesAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<ProjectTask>> GetByProjectIdAsync(int projectId, CancellationToken ct = default);
    Task<IReadOnlyList<ProjectTask>> GetByColumnIdAsync(int columnId, CancellationToken ct = default);
    Task<ProjectTask> AddAsync(ProjectTask task, CancellationToken ct = default);
    Task<ProjectTask?> UpdateAsync(int id, Action<ProjectTask> update, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
    Task<bool> AddAssigneeAsync(int taskId, int userId, CancellationToken ct = default);
    Task<bool> RemoveAssigneeAsync(int taskId, int userId, CancellationToken ct = default);
    Task<bool> IsAssigneeAsync(int taskId, int userId, CancellationToken ct = default);
    Task<int> GetNextOrderIndexInColumnAsync(int columnId, CancellationToken ct = default);
    Task<ProjectTask?> MoveToColumnAsync(int taskId, int columnId, int? orderIndex, CancellationToken ct = default);
}
