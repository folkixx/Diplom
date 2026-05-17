using Diplom.DTO;

namespace Diplom.API.Services;

public interface IProjectRealtimeNotifier
{
    Task NotifyTaskCreatedAsync(int projectId, TaskDto task, CancellationToken ct = default);
    Task NotifyTaskMovedAsync(int projectId, TaskDto task, CancellationToken ct = default);
    Task NotifyCommentAddedAsync(int projectId, int taskId, TaskCommentDto comment, CancellationToken ct = default);
    Task NotifyUserNotificationAsync(int userId, NotificationDto notification, CancellationToken ct = default);
    Task NotifyChatMessageAsync(int projectId, ProjectChatMessageDto message, CancellationToken ct = default);
    Task NotifyColumnCreatedAsync(int projectId, BoardColumnDto column, CancellationToken ct = default);
}
