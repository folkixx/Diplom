using Diplom.Entities;
using Microsoft.EntityFrameworkCore;

namespace Diplom.Repositories;

public class ProjectChatMessageRepository : IProjectChatMessageRepository
{
    private readonly AppDbContext _db;

    public ProjectChatMessageRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ProjectChatMessage>> GetByProjectIdAsync(int projectId, int limit = 100, CancellationToken ct = default)
    {
        return await _db.ProjectChatMessages
            .Include(m => m.User)
            .Where(m => m.ProjectId == projectId)
            .OrderByDescending(m => m.CreatedAt)
            .Take(limit)
            .ToListAsync(ct);
    }

    public async Task<ProjectChatMessage> AddAsync(ProjectChatMessage message, CancellationToken ct = default)
    {
        _db.ProjectChatMessages.Add(message);
        await _db.SaveChangesAsync(ct);
        await _db.Entry(message).Reference(m => m.User).LoadAsync(ct);
        return message;
    }
}
