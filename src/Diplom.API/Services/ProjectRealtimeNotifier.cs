using Diplom.API.Hubs;
using Diplom.DTO;
using Microsoft.AspNetCore.SignalR;

namespace Diplom.API.Services;

public class ProjectRealtimeNotifier : IProjectRealtimeNotifier
{
    public const string TaskCreated = "TaskCreated";
    public const string TaskMoved = "TaskMoved";
    public const string CommentAdded = "CommentAdded";
    public const string Notification = "Notification";
    public const string ChatMessage = "ChatMessage";
    public const string ColumnCreated = "ColumnCreated";

    private readonly IHubContext<ProjectHub> _hubContext;

    public ProjectRealtimeNotifier(IHubContext<ProjectHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task NotifyTaskCreatedAsync(int projectId, TaskDto task, CancellationToken ct = default)
    {
        await _hubContext.Clients
            .Group(ProjectHub.GroupPrefix + projectId)
            .SendAsync(TaskCreated, task, ct);
    }

    public async Task NotifyTaskMovedAsync(int projectId, TaskDto task, CancellationToken ct = default)
    {
        await _hubContext.Clients
            .Group(ProjectHub.GroupPrefix + projectId)
            .SendAsync(TaskMoved, task, ct);
    }

    public async Task NotifyCommentAddedAsync(int projectId, int taskId, TaskCommentDto comment, CancellationToken ct = default)
    {
        await _hubContext.Clients
            .Group(ProjectHub.GroupPrefix + projectId)
            .SendAsync(CommentAdded, taskId, comment, ct);
    }

    public async Task NotifyUserNotificationAsync(int userId, NotificationDto notification, CancellationToken ct = default)
    {
        await _hubContext.Clients
            .Group(ProjectHub.UserGroupPrefix + userId)
            .SendAsync(Notification, notification, ct);
    }

    public async Task NotifyChatMessageAsync(int projectId, ProjectChatMessageDto message, CancellationToken ct = default)
    {
        await _hubContext.Clients
            .Group(ProjectHub.GroupPrefix + projectId)
            .SendAsync(ChatMessage, message, ct);
    }

    public async Task NotifyColumnCreatedAsync(int projectId, BoardColumnDto column, CancellationToken ct = default)
    {
        await _hubContext.Clients
            .Group(ProjectHub.GroupPrefix + projectId)
            .SendAsync(ColumnCreated, column, ct);
    }
}
