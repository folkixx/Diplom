using Diplom.Entities;

namespace Diplom.Repositories;

public interface INotificationRepository
{
    Task<Notification> AddAsync(Notification notification, CancellationToken ct = default);
    Task<IReadOnlyList<Notification>> GetByUserIdAsync(int userId, bool unreadFirst = true, CancellationToken ct = default);
    Task<Notification?> GetByIdAndUserIdAsync(int id, int userId, CancellationToken ct = default);
    Task<bool> MarkAsReadAsync(int id, int userId, CancellationToken ct = default);
}
