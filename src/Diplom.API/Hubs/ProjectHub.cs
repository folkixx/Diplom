using System.Security.Claims;
using Diplom.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Diplom.API.Hubs;

[Authorize]
public class ProjectHub : Hub
{
    public const string GroupPrefix = "Project_";
    public const string UserGroupPrefix = "User_";
    private readonly IProjectRepository _projectRepository;

    public ProjectHub(IProjectRepository projectRepository)
    {
        _projectRepository = projectRepository;
    }

    public override async Task OnConnectedAsync()
    {
        var userId = GetCurrentUserId();
        if (userId.HasValue)
            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroupPrefix + userId.Value, Context.ConnectionAborted);
        await base.OnConnectedAsync();
    }

    /// <summary>Подписка на события проекта. Вызывать после подключения к хабу. Доступ только для участников проекта.</summary>
    public async Task JoinProject(int projectId)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            throw new HubException("Unauthorized");
        }
        var isMember = await _projectRepository.IsMemberAsync(projectId, userId.Value, Context.ConnectionAborted);
        if (!isMember)
        {
            throw new HubException("Forbidden: not a project member");
        }
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupPrefix + projectId, Context.ConnectionAborted);
    }

    /// <summary>Отписаться от событий проекта.</summary>
    public async Task LeaveProject(int projectId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupPrefix + projectId, Context.ConnectionAborted);
    }

    private int? GetCurrentUserId()
    {
        var sub = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(sub, out var id) ? id : null;
    }
}
