using Diplom.Entities;

namespace Diplom.Repositories;

public interface ITaskActivityLogRepository
{
    Task<IReadOnlyList<TaskActivityLog>> GetByTaskIdAsync(int taskId, CancellationToken ct = default);
    Task<TaskActivityLog> AddAsync(TaskActivityLog log, CancellationToken ct = default);
}
