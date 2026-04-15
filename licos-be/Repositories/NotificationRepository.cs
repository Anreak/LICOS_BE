using licos_be.Interfaces.Repositories;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Repositories;

public class NotificationRepository : INotificationRepository
{
    private readonly LicosDbContext _context;

    public NotificationRepository(LicosDbContext context)
    {
        _context = context;
    }

    // =========================
    // QUERY
    // =========================
    public async Task<List<Notification>> GetUserNotificationsAsync(Guid userId, int page, int pageSize)
    {
        return await _context.Notifications
            .Where(n => n.ReceiverId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<int> GetUnreadCountAsync(Guid userId)
    {
        return await _context.Notifications
            .Where(n => n.ReceiverId == userId && !n.IsRead)
            .CountAsync();
    }

    //UC-46: Notify Admins for Pending Access Requests
    public async Task<bool> HasPendingAccessRequestAsync(Guid userId)
    {
        return await _context.Notifications
            .AnyAsync(n =>
                n.ReceiverId == userId &&
                n.Type == "ACCESS_REQUEST" &&
                !n.IsRead
            );
    }
    // =========================
    // COMMAND
    // =========================
    public async Task AddNotificationAsync(Notification notification)
    {
        await _context.Notifications.AddAsync(notification);
    }

    public async Task MarkAsReadAsync(Guid notificationId)
    {
        var noti = await _context.Notifications.FindAsync(notificationId);

        if (noti != null)
            noti.IsRead = true;
    }
    public async Task MarkAllAsReadAsync(Guid userId)
    {
        var list = await _context.Notifications
            .Where(n => n.ReceiverId == userId && !n.IsRead)
            .ToListAsync();

        foreach (var n in list)
            n.IsRead = true;
    }

    public async Task<int> CountByUserAsync(Guid userId, int page, int pageSize)
    {
        return await _context.Notifications
            .Where(n => n.ReceiverId == userId)
            .CountAsync();
    }
    // =========================
    // UNIT OF WORK
    // =========================
    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
