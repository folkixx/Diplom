using Diplom.Entities;
using Microsoft.EntityFrameworkCore;

namespace Diplom.Repositories;

public class ProjectRepository : IProjectRepository
{
    private readonly AppDbContext _db;

    public ProjectRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Project?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.Projects.FindAsync([id], ct);
    }

    public async Task<Project?> GetByIdWithMembersAsync(int id, CancellationToken ct = default)
    {
        return await _db.Projects
            .Include(p => p.Members)
            .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken ct = default)
    {
        return await _db.Projects.OrderBy(p => p.Name).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Project>> GetByUserMemberAsync(int userId, CancellationToken ct = default)
    {
        return await _db.Projects
            .Where(p => p.Members.Any(m => m.UserId == userId))
            .OrderBy(p => p.Name)
            .ToListAsync(ct);
    }

    public async Task<ProjectMember?> GetMemberAsync(int projectId, int userId, CancellationToken ct = default)
    {
        return await _db.ProjectMembers
            .Include(m => m.User)
            .FirstOrDefaultAsync(m => m.ProjectId == projectId && m.UserId == userId, ct);
    }

    public async Task<bool> IsMemberAsync(int projectId, int userId, CancellationToken ct = default)
    {
        return await _db.ProjectMembers
            .AnyAsync(m => m.ProjectId == projectId && m.UserId == userId, ct);
    }

    public async Task<Project> AddAsync(Project project, CancellationToken ct = default)
    {
        _db.Projects.Add(project);
        await _db.SaveChangesAsync(ct);
        return project;
    }

    public async Task<Project?> UpdateAsync(int id, Action<Project> update, CancellationToken ct = default)
    {
        var entity = await _db.Projects.FindAsync([id], ct);
        if (entity == null) return null;
        update(entity);
        await _db.SaveChangesAsync(ct);
        return entity;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Projects.FindAsync([id], ct);
        if (entity == null) return false;
        _db.Projects.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> AddMemberAsync(int projectId, int userId, string role, CancellationToken ct = default)
    {
        if (await _db.ProjectMembers.AnyAsync(m => m.ProjectId == projectId && m.UserId == userId, ct))
            return false;
        var project = await _db.Projects.FindAsync([projectId], ct);
        var user = await _db.Users.FindAsync([userId], ct);
        if (project == null || user == null) return false;
        _db.ProjectMembers.Add(new ProjectMember { ProjectId = projectId, UserId = userId, Role = role });
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> RemoveMemberAsync(int projectId, int userId, CancellationToken ct = default)
    {
        var member = await _db.ProjectMembers.FirstOrDefaultAsync(m => m.ProjectId == projectId && m.UserId == userId, ct);
        if (member == null) return false;
        _db.ProjectMembers.Remove(member);
        await _db.SaveChangesAsync(ct);
        return true;
    }
}
