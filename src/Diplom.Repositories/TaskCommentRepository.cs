using Diplom.Entities;
using Microsoft.EntityFrameworkCore;

namespace Diplom.Repositories;

public class TaskCommentRepository : ITaskCommentRepository
{
    private readonly AppDbContext _db;

    public TaskCommentRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<TaskComment>> GetByTaskIdAsync(int taskId, CancellationToken ct = default)
    {
        return await _db.TaskComments
            .Include(c => c.User)
            .Where(c => c.TaskId == taskId)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<TaskComment> AddAsync(TaskComment comment, CancellationToken ct = default)
    {
        _db.TaskComments.Add(comment);
        await _db.SaveChangesAsync(ct);
        return comment;
    }
}
