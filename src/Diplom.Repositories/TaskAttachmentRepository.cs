using Diplom.Entities;
using Microsoft.EntityFrameworkCore;

namespace Diplom.Repositories;

public class TaskAttachmentRepository : ITaskAttachmentRepository
{
    private readonly AppDbContext _db;

    public TaskAttachmentRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<TaskAttachment?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.TaskAttachments
            .Include(a => a.UploadedByUser)
            .FirstOrDefaultAsync(a => a.Id == id, ct);
    }

    public async Task<IReadOnlyList<TaskAttachment>> GetByTaskIdAsync(int taskId, CancellationToken ct = default)
    {
        return await _db.TaskAttachments
            .Include(a => a.UploadedByUser)
            .Where(a => a.TaskId == taskId)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<TaskAttachment> AddAsync(TaskAttachment attachment, CancellationToken ct = default)
    {
        _db.TaskAttachments.Add(attachment);
        await _db.SaveChangesAsync(ct);
        return attachment;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var a = await _db.TaskAttachments.FindAsync(new object[] { id }, ct);
        if (a == null) return false;
        _db.TaskAttachments.Remove(a);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<int> DeleteByTaskIdAsync(int taskId, CancellationToken ct = default)
    {
        var list = await _db.TaskAttachments.Where(a => a.TaskId == taskId).ToListAsync(ct);
        _db.TaskAttachments.RemoveRange(list);
        await _db.SaveChangesAsync(ct);
        return list.Count;
    }
}
