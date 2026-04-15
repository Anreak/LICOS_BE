using licos_be.Models;

namespace licos_be.Interfaces.Repositories;

public interface INotificationRepository
{
    // =========================
    // QUERY
    // =========================
    Task<List<Notification>> GetUserNotificationsAsync(Guid userId, int page, int pageSize);
    Task<int> GetUnreadCountAsync(Guid userId);
    //UC-46: Notify Admins for Pending Access Requests
    Task<bool> HasPendingAccessRequestAsync(Guid userId);

    // =========================
    // COMMAND
    // =========================
    Task AddNotificationAsync(Notification notification);
    Task MarkAsReadAsync(Guid notificationId);
    Task MarkAllAsReadAsync(Guid userId);
    Task<int> CountByUserAsync(Guid userId, int page, int pageSize);
   
    // =========================
    // UNIT OF WORK
    // =========================
    Task SaveChangesAsync();
}
