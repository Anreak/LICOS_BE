using licos_be.Interfaces.Repositories;
using licos_be.Models;

namespace licos_be.Repositories;

public class NotificationRepository : INotificationRepository
{
    private readonly LicosDbContext _context;

    public NotificationRepository(LicosDbContext context)
    {
        _context = context;
    }

    public async Task AddNotificationAsync(Notification notification)
    {
        await _context.Notifications.AddAsync(notification);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
