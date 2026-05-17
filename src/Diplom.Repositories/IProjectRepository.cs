using Diplom.Entities;

namespace Diplom.Repositories;

public interface IProjectRepository
{
    Task<Project?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Project?> GetByIdWithMembersAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Project>> GetByUserMemberAsync(int userId, CancellationToken ct = default);
    Task<ProjectMember?> GetMemberAsync(int projectId, int userId, CancellationToken ct = default);
    Task<bool> IsMemberAsync(int projectId, int userId, CancellationToken ct = default);
    Task<Project> AddAsync(Project project, CancellationToken ct = default);
    Task<Project?> UpdateAsync(int id, Action<Project> update, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
    Task<bool> AddMemberAsync(int projectId, int userId, string role, CancellationToken ct = default);
    Task<bool> RemoveMemberAsync(int projectId, int userId, CancellationToken ct = default);
}
