using Diplom.DTO;

namespace Diplom.Services;

public interface IProjectService
{
    Task<IReadOnlyList<ProjectDto>> GetMyProjectsAsync(CancellationToken ct = default);
    Task<ProjectResult<ProjectDto>> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ProjectDto?> CreateAsync(CreateProjectDto dto, CancellationToken ct = default);
    Task<ProjectResult<ProjectDto>> UpdateAsync(int id, UpdateProjectDto dto, CancellationToken ct = default);
    Task<ProjectOperationResult> DeleteAsync(int id, CancellationToken ct = default);
    Task<ProjectResult<IReadOnlyList<ProjectMemberDto>>> GetMembersAsync(int projectId, CancellationToken ct = default);
    Task<ProjectOperationResult> AddMemberAsync(int projectId, AddProjectMemberDto dto, CancellationToken ct = default);
    Task<ProjectOperationResult> RemoveMemberAsync(int projectId, int userId, CancellationToken ct = default);
}
