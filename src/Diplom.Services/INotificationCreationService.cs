namespace Diplom.Services;

/// <summary>Создание уведомлений и отправка через realtime. Реализация в API (SignalR).</summary>
public interface INotificationCreationService
{
    Task CreateAndPushAssigneeAssignedAsync(int assigneeUserId, int taskId, int projectId, int? actorUserId, CancellationToken ct = default);
    Task CreateAndPushStatusChangedAsync(IReadOnlyList<int> recipientUserIds, int taskId, int projectId, string taskTitle, string newColumnTitle, CancellationToken ct = default);
}
