using Diplom.Entities;

namespace Diplom.Repositories;

public interface ITaskCommentRepository
{
    Task<IReadOnlyList<TaskComment>> GetByTaskIdAsync(int taskId, CancellationToken ct = default);
    Task<TaskComment> AddAsync(TaskComment comment, CancellationToken ct = default);
}
