using licos_be.Models;

namespace licos_be.Interfaces.Repositories;

public interface INotificationRepository
{
    Task AddNotificationAsync(Notification notification);
    Task SaveChangesAsync();
}
