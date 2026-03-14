using licos_be.Hubs;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Models;
using Microsoft.AspNetCore.SignalR;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IUserRepository _userRepository;
    private readonly IEmailService _emailService;
    private readonly INotificationTemplateService _templateService;
    private readonly IHubContext<NotificationHub> _hub;

    public NotificationService(
        INotificationRepository notificationRepository,
        IUserRepository userRepository,
        IEmailService emailService,
        INotificationTemplateService templateService,
        IHubContext<NotificationHub> hub)
    {
        _notificationRepository = notificationRepository;
        _userRepository = userRepository;
        _emailService = emailService;
        _templateService = templateService;
        _hub = hub;
    }

    public async Task NotifyAsync(
        Guid receiverId,
        string type,
        Dictionary<string, string> data,
        bool sendEmail = true)
    {
        var user = await _userRepository.GetUserByIdAsync(receiverId);
        if (user == null) return;

        var (subject, body) = _templateService.Generate(type, data);

        var notification = new Notification
        {
            NotificationId = Guid.NewGuid(),
            ReceiverId = receiverId,
            Title = subject,
            Message = body,
            Type = type,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        await _notificationRepository.AddNotificationAsync(notification);
        await _notificationRepository.SaveChangesAsync();

        // Email
        if (sendEmail && !string.IsNullOrEmpty(user.Email))
        {
            await _emailService.SendEmailAsync(user.Email, subject, body);
        }

        // SignR 
        await _hub.Clients.Group(receiverId.ToString())
            .SendAsync("ReceiveNotification", new
            {
                notification.NotificationId,
                notification.Title,
                notification.Message,
                notification.Type,
                notification.CreatedAt
            });
    }

    public async Task NotifyManyAsync(
        List<Guid> receiverIds,
        string type,
        Dictionary<string, string> data,
        bool sendEmail = true)
    {
        foreach (var id in receiverIds.Distinct())
        {
            await NotifyAsync(id, type, data, sendEmail);
        }
    }
}