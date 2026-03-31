using licos_be.Models;

namespace licos_be.Interfaces.Repositories;

public interface INotificationRepository
{
    Task<List<Notification>> GetUserNotificationsAsync(Guid userId, int page, int pageSize);
    Task<int> GetUnreadCountAsync(Guid userId);
    Task AddNotificationAsync(Notification notification);
    Task MarkAsReadAsync(Guid notificationId);
    Task SaveChangesAsync();
    Task MarkAllAsReadAsync(Guid userId);

    //UC-46: Notify Admins for Pending Access Requests
    Task<bool> HasPendingAccessRequestAsync(Guid userId);

}
