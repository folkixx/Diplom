using Diplom.DTO;
using Diplom.Entities;
using Diplom.Repositories;

namespace Diplom.Services;

public class ProjectChatService : IProjectChatService
{
    private readonly IProjectChatMessageRepository _messageRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly ICurrentUserService _currentUser;

    public ProjectChatService(
        IProjectChatMessageRepository messageRepository,
        IProjectRepository projectRepository,
        ICurrentUserService currentUser)
    {
        _messageRepository = messageRepository;
        _projectRepository = projectRepository;
        _currentUser = currentUser;
    }

    private async Task<ProjectAccessStatus> CheckAccessAsync(int projectId, CancellationToken ct)
    {
        var userId = _currentUser.GetCurrentUserId();
        if (userId == null) return ProjectAccessStatus.Forbidden;
        var project = await _projectRepository.GetByIdAsync(projectId, ct);
        if (project == null) return ProjectAccessStatus.NotFound;
        return await _projectRepository.IsMemberAsync(projectId, userId.Value, ct)
            ? ProjectAccessStatus.Ok
            : ProjectAccessStatus.Forbidden;
    }

    private static ProjectChatMessageDto ToDto(ProjectChatMessage m) =>
        new(m.Id, m.ProjectId, m.UserId, m.User?.Email ?? "", m.Content, m.CreatedAt);

    public async Task<ProjectResult<IReadOnlyList<ProjectChatMessageDto>>> GetByProjectIdAsync(int projectId, int limit = 100, CancellationToken ct = default)
    {
        var status = await CheckAccessAsync(projectId, ct);
        if (status != ProjectAccessStatus.Ok)
            return new ProjectResult<IReadOnlyList<ProjectChatMessageDto>>(null, status);
        var list = await _messageRepository.GetByProjectIdAsync(projectId, limit, ct);
        var ordered = list.OrderBy(m => m.CreatedAt).ToList();
        return new ProjectResult<IReadOnlyList<ProjectChatMessageDto>>(ordered.Select(ToDto).ToList(), ProjectAccessStatus.Ok);
    }

    public async Task<ProjectResult<ProjectChatMessageDto>> SendAsync(int projectId, CreateProjectChatMessageDto dto, CancellationToken ct = default)
    {
        var status = await CheckAccessAsync(projectId, ct);
        if (status != ProjectAccessStatus.Ok)
            return new ProjectResult<ProjectChatMessageDto>(null, status);
        var userId = _currentUser.GetCurrentUserId();
        if (userId == null) return new ProjectResult<ProjectChatMessageDto>(null, ProjectAccessStatus.Forbidden);
        var content = (dto.Content ?? "").Trim();
        if (content.Length == 0) return new ProjectResult<ProjectChatMessageDto>(null, ProjectAccessStatus.Forbidden);
        if (content.Length > 2000) content = content[..2000];
        var msg = new ProjectChatMessage
        {
            ProjectId = projectId,
            UserId = userId.Value,
            Content = content,
        };
        var added = await _messageRepository.AddAsync(msg, ct);
        return new ProjectResult<ProjectChatMessageDto>(ToDto(added), ProjectAccessStatus.Ok);
    }
}
