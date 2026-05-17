using Diplom.Entities;
using Microsoft.EntityFrameworkCore;

namespace Diplom.Repositories;

public class ProjectTaskRepository : IProjectTaskRepository
{
    private readonly AppDbContext _db;

    public ProjectTaskRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ProjectTask?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.ProjectTasks.FindAsync([id], ct);
    }

    public async Task<ProjectTask?> GetByIdWithAssigneesAsync(int id, CancellationToken ct = default)
    {
        return await _db.ProjectTasks
            .Include(t => t.Assignees)
            .ThenInclude(a => a.User)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public async Task<IReadOnlyList<ProjectTask>> GetByProjectIdAsync(int projectId, CancellationToken ct = default)
    {
        return await _db.ProjectTasks
            .Include(t => t.Assignees)
            .ThenInclude(a => a.User)
            .Where(t => t.ProjectId == projectId)
            .OrderBy(t => t.ColumnId)
            .ThenBy(t => t.OrderIndex)
            .ThenBy(t => t.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ProjectTask>> GetByColumnIdAsync(int columnId, CancellationToken ct = default)
    {
        return await _db.ProjectTasks
            .Include(t => t.Assignees)
            .ThenInclude(a => a.User)
            .Where(t => t.ColumnId == columnId)
            .OrderBy(t => t.OrderIndex)
            .ThenBy(t => t.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<int> GetNextOrderIndexInColumnAsync(int columnId, CancellationToken ct = default)
    {
        var max = await _db.ProjectTasks
            .Where(t => t.ColumnId == columnId)
            .MaxAsync(t => (int?)t.OrderIndex, ct);
        return (max ?? -1) + 1;
    }

    public async Task<ProjectTask?> MoveToColumnAsync(int taskId, int columnId, int? orderIndex, CancellationToken ct = default)
    {
        var task = await _db.ProjectTasks.FindAsync([taskId], ct);
        if (task == null) return null;

        var targetOrder = orderIndex ?? await GetNextOrderIndexInColumnAsync(columnId, ct);
        if (targetOrder < 0) targetOrder = 0;

        if (task.ColumnId == columnId)
        {
            var inColumn = await _db.ProjectTasks
                .Where(t => t.ColumnId == columnId)
                .OrderBy(t => t.OrderIndex)
                .ThenBy(t => t.Id)
                .ToListAsync(ct);
            var idx = inColumn.FindIndex(t => t.Id == taskId);
            if (idx < 0) return task;
            inColumn.RemoveAt(idx);
            var insertAt = Math.Min(targetOrder, inColumn.Count);
            inColumn.Insert(insertAt, task);
            for (var i = 0; i < inColumn.Count; i++)
                inColumn[i].OrderIndex = i;
            await _db.SaveChangesAsync(ct);
            return task;
        }

        var toShift = await _db.ProjectTasks
            .Where(t => t.ColumnId == columnId && t.OrderIndex >= targetOrder)
            .ToListAsync(ct);
        foreach (var t in toShift)
            t.OrderIndex++;
        task.ColumnId = columnId;
        task.OrderIndex = targetOrder;
        await _db.SaveChangesAsync(ct);
        return task;
    }

    public async Task<ProjectTask> AddAsync(ProjectTask task, CancellationToken ct = default)
    {
        _db.ProjectTasks.Add(task);
        await _db.SaveChangesAsync(ct);
        return task;
    }

    public async Task<ProjectTask?> UpdateAsync(int id, Action<ProjectTask> update, CancellationToken ct = default)
    {
        var entity = await _db.ProjectTasks.FindAsync([id], ct);
        if (entity == null) return null;
        update(entity);
        await _db.SaveChangesAsync(ct);
        return entity;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.ProjectTasks.FindAsync([id], ct);
        if (entity == null) return false;
        _db.ProjectTasks.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> AddAssigneeAsync(int taskId, int userId, CancellationToken ct = default)
    {
        var exists = await _db.TaskAssignees.AnyAsync(a => a.TaskId == taskId && a.UserId == userId, ct);
        if (exists) return true;
        _db.TaskAssignees.Add(new TaskAssignee { TaskId = taskId, UserId = userId });
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> RemoveAssigneeAsync(int taskId, int userId, CancellationToken ct = default)
    {
        var a = await _db.TaskAssignees.FirstOrDefaultAsync(x => x.TaskId == taskId && x.UserId == userId, ct);
        if (a == null) return false;
        _db.TaskAssignees.Remove(a);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> IsAssigneeAsync(int taskId, int userId, CancellationToken ct = default)
    {
        return await _db.TaskAssignees.AnyAsync(a => a.TaskId == taskId && a.UserId == userId, ct);
    }
}
