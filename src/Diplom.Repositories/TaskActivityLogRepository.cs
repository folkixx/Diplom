using Diplom.Entities;
using Microsoft.EntityFrameworkCore;

namespace Diplom.Repositories;

public class TaskActivityLogRepository : ITaskActivityLogRepository
{
    private readonly AppDbContext _db;

    public TaskActivityLogRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<TaskActivityLog>> GetByTaskIdAsync(int taskId, CancellationToken ct = default)
    {
        return await _db.TaskActivityLogs
            .Include(l => l.User)
            .Where(l => l.TaskId == taskId)
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<TaskActivityLog> AddAsync(TaskActivityLog log, CancellationToken ct = default)
    {
        _db.TaskActivityLogs.Add(log);
        await _db.SaveChangesAsync(ct);
        return log;
    }
}
