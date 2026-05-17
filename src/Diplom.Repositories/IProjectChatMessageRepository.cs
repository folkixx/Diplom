using Diplom.Entities;

namespace Diplom.Repositories;

public interface IProjectChatMessageRepository
{
    Task<IReadOnlyList<ProjectChatMessage>> GetByProjectIdAsync(int projectId, int limit = 100, CancellationToken ct = default);
    Task<ProjectChatMessage> AddAsync(ProjectChatMessage message, CancellationToken ct = default);
}
