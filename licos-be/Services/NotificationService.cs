using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Models;

namespace licos_be.Services
{
    public class NotificationService : INotificationService
    {
        private readonly INotificationRepository _notificationRepository;
        private readonly IUserRepository _userRepository;
        private readonly IEmailService _emailService;
        private readonly INotificationTemplateService _templateService;

        public NotificationService(
            INotificationRepository notificationRepository,
            IUserRepository userRepository,
            IEmailService emailService,
            INotificationTemplateService templateService)
        {
            _notificationRepository = notificationRepository;
            _userRepository = userRepository;
            _emailService = emailService;
            _templateService = templateService;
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

            if (sendEmail && !string.IsNullOrEmpty(user.Email))
            {
                await _emailService.SendEmailAsync(user.Email, subject, body);
            }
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
}
