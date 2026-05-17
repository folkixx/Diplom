using Diplom.DTO;
using Diplom.Entities;
using Diplom.Repositories;

namespace Diplom.Services;

public class ProjectService : IProjectService
{
    private readonly IProjectRepository _projectRepository;
    private readonly ICurrentUserService _currentUser;

    public ProjectService(IProjectRepository projectRepository, ICurrentUserService currentUser)
    {
        _projectRepository = projectRepository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<ProjectDto>> GetMyProjectsAsync(CancellationToken ct = default)
    {
        var userId = _currentUser.GetCurrentUserId();
        if (userId == null) return Array.Empty<ProjectDto>();

        var role = _currentUser.GetCurrentUserRole();
        // Boss sees all projects
        if (role == RoleConstants.Boss)
        {
            var all = await _projectRepository.GetAllAsync(ct);
            return all.Select(ToDto).ToList();
        }

        var list = await _projectRepository.GetByUserMemberAsync(userId.Value, ct);
        return list.Select(ToDto).ToList();
    }

    public async Task<ProjectResult<ProjectDto>> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var userId = _currentUser.GetCurrentUserId();
        if (userId == null)
            return new ProjectResult<ProjectDto>(null, ProjectAccessStatus.Forbidden);

        var role = _currentUser.GetCurrentUserRole();
        // Boss can view any project
        if (role != RoleConstants.Boss)
        {
            if (!await _projectRepository.IsMemberAsync(id, userId.Value, ct))
                return new ProjectResult<ProjectDto>(null, ProjectAccessStatus.Forbidden);
        }

        var project = await _projectRepository.GetByIdAsync(id, ct);
        if (project == null)
            return new ProjectResult<ProjectDto>(null, ProjectAccessStatus.NotFound);
        return new ProjectResult<ProjectDto>(ToDto(project), ProjectAccessStatus.Ok);
    }

    public async Task<ProjectDto?> CreateAsync(CreateProjectDto dto, CancellationToken ct = default)
    {
        var userId = _currentUser.GetCurrentUserId();
        if (userId == null) return null;

        // Only HeadDep can create projects
        var role = _currentUser.GetCurrentUserRole();
        if (role != RoleConstants.HeadDep) return null;

        var project = new Project
        {
            Name = dto.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim()
        };
        project = await _projectRepository.AddAsync(project, ct);
        await _projectRepository.AddMemberAsync(project.Id, userId.Value, ProjectMemberRoleConstants.Owner, ct);
        return ToDto(project);
    }

    public async Task<ProjectResult<ProjectDto>> UpdateAsync(int id, UpdateProjectDto dto, CancellationToken ct = default)
    {
        var userId = _currentUser.GetCurrentUserId();
        if (userId == null)
            return new ProjectResult<ProjectDto>(null, ProjectAccessStatus.Forbidden);

        // Only HeadDep can update projects
        var role = _currentUser.GetCurrentUserRole();
        if (role != RoleConstants.HeadDep)
            return new ProjectResult<ProjectDto>(null, ProjectAccessStatus.Forbidden);

        var member = await _projectRepository.GetMemberAsync(id, userId.Value, ct);
        if (member == null)
            return new ProjectResult<ProjectDto>(null, ProjectAccessStatus.Forbidden);
        if (member.Role != ProjectMemberRoleConstants.Owner)
            return new ProjectResult<ProjectDto>(null, ProjectAccessStatus.Forbidden);
        var project = await _projectRepository.UpdateAsync(id, p =>
        {
            if (dto.Name != null) p.Name = dto.Name.Trim();
            if (dto.Description != null) p.Description = dto.Description.Trim();
            if (dto.IsCompleted.HasValue) p.IsCompleted = dto.IsCompleted.Value;
        }, ct);
        if (project == null)
            return new ProjectResult<ProjectDto>(null, ProjectAccessStatus.NotFound);
        return new ProjectResult<ProjectDto>(ToDto(project), ProjectAccessStatus.Ok);
    }

    public async Task<ProjectOperationResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        var userId = _currentUser.GetCurrentUserId();
        if (userId == null)
            return new ProjectOperationResult(ProjectAccessStatus.Forbidden);

        // Only HeadDep can delete projects
        var role = _currentUser.GetCurrentUserRole();
        if (role != RoleConstants.HeadDep)
            return new ProjectOperationResult(ProjectAccessStatus.Forbidden);

        var member = await _projectRepository.GetMemberAsync(id, userId.Value, ct);
        if (member == null)
            return new ProjectOperationResult(ProjectAccessStatus.Forbidden);
        if (member.Role != ProjectMemberRoleConstants.Owner)
            return new ProjectOperationResult(ProjectAccessStatus.Forbidden);
        var deleted = await _projectRepository.DeleteAsync(id, ct);
        return deleted ? new ProjectOperationResult(ProjectAccessStatus.Ok) : new ProjectOperationResult(ProjectAccessStatus.NotFound);
    }

    public async Task<ProjectResult<IReadOnlyList<ProjectMemberDto>>> GetMembersAsync(int projectId, CancellationToken ct = default)
    {
        var userId = _currentUser.GetCurrentUserId();
        if (userId == null)
            return new ProjectResult<IReadOnlyList<ProjectMemberDto>>(null, ProjectAccessStatus.Forbidden);

        var role = _currentUser.GetCurrentUserRole();
        if (role != RoleConstants.Boss)
        {
            if (!await _projectRepository.IsMemberAsync(projectId, userId.Value, ct))
                return new ProjectResult<IReadOnlyList<ProjectMemberDto>>(null, ProjectAccessStatus.Forbidden);
        }

        var project = await _projectRepository.GetByIdWithMembersAsync(projectId, ct);
        if (project == null)
            return new ProjectResult<IReadOnlyList<ProjectMemberDto>>(null, ProjectAccessStatus.NotFound);
        var members = project.Members.Select(m => new ProjectMemberDto(m.UserId, m.User.Email, m.Role, m.JoinedAt)).ToList();
        return new ProjectResult<IReadOnlyList<ProjectMemberDto>>(members, ProjectAccessStatus.Ok);
    }

    public async Task<ProjectOperationResult> AddMemberAsync(int projectId, AddProjectMemberDto dto, CancellationToken ct = default)
    {
        var userId = _currentUser.GetCurrentUserId();
        if (userId == null)
            return new ProjectOperationResult(ProjectAccessStatus.Forbidden);

        // Only HeadDep can add members
        var role = _currentUser.GetCurrentUserRole();
        if (role != RoleConstants.HeadDep)
            return new ProjectOperationResult(ProjectAccessStatus.Forbidden);

        var member = await _projectRepository.GetMemberAsync(projectId, userId.Value, ct);
        if (member == null)
            return new ProjectOperationResult(ProjectAccessStatus.Forbidden);
        if (member.Role != ProjectMemberRoleConstants.Owner)
            return new ProjectOperationResult(ProjectAccessStatus.Forbidden);
        var memberRole = (dto.Role ?? "").Trim();
        if (memberRole != ProjectMemberRoleConstants.Owner && memberRole != ProjectMemberRoleConstants.Member)
            memberRole = ProjectMemberRoleConstants.Member;
        var ok = await _projectRepository.AddMemberAsync(projectId, dto.UserId, memberRole, ct);
        return ok ? new ProjectOperationResult(ProjectAccessStatus.Ok) : new ProjectOperationResult(ProjectAccessStatus.NotFound);
    }

    public async Task<ProjectOperationResult> RemoveMemberAsync(int projectId, int targetUserId, CancellationToken ct = default)
    {
        var userId = _currentUser.GetCurrentUserId();
        if (userId == null)
            return new ProjectOperationResult(ProjectAccessStatus.Forbidden);

        // Only HeadDep can remove members
        var role = _currentUser.GetCurrentUserRole();
        if (role != RoleConstants.HeadDep)
            return new ProjectOperationResult(ProjectAccessStatus.Forbidden);

        var member = await _projectRepository.GetMemberAsync(projectId, userId.Value, ct);
        if (member == null)
            return new ProjectOperationResult(ProjectAccessStatus.Forbidden);
        if (member.Role != ProjectMemberRoleConstants.Owner && userId.Value != targetUserId)
            return new ProjectOperationResult(ProjectAccessStatus.Forbidden);
        var ok = await _projectRepository.RemoveMemberAsync(projectId, targetUserId, ct);
        return ok ? new ProjectOperationResult(ProjectAccessStatus.Ok) : new ProjectOperationResult(ProjectAccessStatus.NotFound);
    }

    private static ProjectDto ToDto(Project p) =>
        new(p.Id, p.Name, p.Description, p.IsCompleted, p.CreatedAt);
}
