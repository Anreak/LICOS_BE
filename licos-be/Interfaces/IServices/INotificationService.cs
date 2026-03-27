using licos_be.DTOs.Notification;
using licos_be.Models;

namespace licos_be.Interfaces.IServices
{
    public interface INotificationService
    {
        Task<NotificationListResponse> GetMyNotificationsAsync(Guid userId);
        Task<int> GetUnreadCountAsync(Guid userId);
        Task MarkAsReadAsync(Guid notificationId);
        Task NotifyAsync(
            Guid receiverId,
            string type,
            Dictionary<string, string> data,
            bool sendEmail = true);

        Task NotifyManyAsync(
            List<Guid> receiverIds,
            string type,
            Dictionary<string, string> data,
            bool sendEmail = true);

        //UC-46: Notify Admins for Pending Access Requests
        Task NotifyAdminsNewAccessRequestAsync(User user);
        Task NotifyUserAccessApprovedAsync(User user);

        // UC-47: Submission deadline reminders
        Task SendSubmissionDeadlineRemindersAsync(TimeSpan reminderWindow);
        Task SendReminder(Guid userId, string userName, string competitionName, DateTime deadline);
    }
}
