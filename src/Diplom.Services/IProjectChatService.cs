using Diplom.DTO;

namespace Diplom.Services;

public interface IProjectChatService
{
    Task<ProjectResult<IReadOnlyList<ProjectChatMessageDto>>> GetByProjectIdAsync(int projectId, int limit = 100, CancellationToken ct = default);
    Task<ProjectResult<ProjectChatMessageDto>> SendAsync(int projectId, CreateProjectChatMessageDto dto, CancellationToken ct = default);
}
