using Diplom.Entities;
using Microsoft.EntityFrameworkCore;

namespace Diplom.Repositories;

public class NotificationRepository : INotificationRepository
{
    private readonly AppDbContext _db;

    public NotificationRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Notification> AddAsync(Notification notification, CancellationToken ct = default)
    {
        _db.Notifications.Add(notification);
        await _db.SaveChangesAsync(ct);
        return notification;
    }

    public async Task<IReadOnlyList<Notification>> GetByUserIdAsync(int userId, bool unreadFirst = true, CancellationToken ct = default)
    {
        var q = _db.Notifications.Where(n => n.UserId == userId);
        q = unreadFirst ? q.OrderByDescending(n => n.IsRead).ThenByDescending(n => n.CreatedAt) : q.OrderByDescending(n => n.CreatedAt);
        return await q.ToListAsync(ct);
    }

    public async Task<Notification?> GetByIdAndUserIdAsync(int id, int userId, CancellationToken ct = default)
    {
        return await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId, ct);
    }

    public async Task<bool> MarkAsReadAsync(int id, int userId, CancellationToken ct = default)
    {
        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);
        if (n == null) return false;
        n.IsRead = true;
        await _db.SaveChangesAsync(ct);
        return true;
    }
}
