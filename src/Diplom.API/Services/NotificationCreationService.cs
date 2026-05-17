using Diplom.DTO;
using Diplom.Entities;
using Diplom.Repositories;
using Diplom.Services;

namespace Diplom.API.Services;

public class NotificationCreationService : INotificationCreationService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IProjectRealtimeNotifier _realtime;
    private readonly IUserRepository _userRepository;

    public NotificationCreationService(INotificationRepository notificationRepository, IProjectRealtimeNotifier realtime, IUserRepository userRepository)
    {
        _notificationRepository = notificationRepository;
        _realtime = realtime;
        _userRepository = userRepository;
    }

    public async Task CreateAndPushAssigneeAssignedAsync(int assigneeUserId, int taskId, int projectId, int? actorUserId, CancellationToken ct = default)
    {
        var actorEmail = actorUserId.HasValue ? (await _userRepository.GetByIdAsync(actorUserId.Value, ct))?.Email : null;
        var who = string.IsNullOrEmpty(actorEmail) ? "Кто-то" : actorEmail;
        var message = $"{who} назначил(а) вас исполнителем задачи.";
        var notification = new Notification
        {
            UserId = assigneeUserId,
            TaskId = taskId,
            ProjectId = projectId,
            Type = NotificationTypeConstants.AssigneeAssigned,
            Message = message,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };
        notification = await _notificationRepository.AddAsync(notification, ct);
        var dto = new NotificationDto(notification.Id, notification.TaskId, notification.ProjectId, notification.Type, notification.Message, notification.IsRead, notification.CreatedAt);
        await _realtime.NotifyUserNotificationAsync(assigneeUserId, dto, ct);
    }

    public async Task CreateAndPushStatusChangedAsync(IReadOnlyList<int> recipientUserIds, int taskId, int projectId, string taskTitle, string newColumnTitle, CancellationToken ct = default)
    {
        var message = string.IsNullOrEmpty(taskTitle)
            ? $"Статус задачи изменён на «{newColumnTitle}»."
            : $"Статус задачи «{taskTitle}» изменён на «{newColumnTitle}».";
        foreach (var userId in recipientUserIds)
        {
            var notification = new Notification
            {
                UserId = userId,
                TaskId = taskId,
                ProjectId = projectId,
                Type = NotificationTypeConstants.StatusChanged,
                Message = message,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };
            notification = await _notificationRepository.AddAsync(notification, ct);
            var dto = new NotificationDto(notification.Id, notification.TaskId, notification.ProjectId, notification.Type, notification.Message, notification.IsRead, notification.CreatedAt);
            await _realtime.NotifyUserNotificationAsync(userId, dto, ct);
        }
    }
}
