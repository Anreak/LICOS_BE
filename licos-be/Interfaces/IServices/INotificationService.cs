using licos_be.DTOs.Notification;
using licos_be.Models;

namespace licos_be.Interfaces.IServices
{
    public interface INotificationService
    {
        Task SendToUser(Guid userId, object notification);
        Task<NotificationListResponse> GetMyNotificationsAsync(Guid userId, int page, int pageSize);
        Task<int> GetUnreadCountAsync(Guid userId);
        Task MarkAsReadAsync(Guid notificationId);
        Task MarkAllAsReadAsync(Guid userId);
        Task NotifyAsync(
            Guid receiverId,
            string type,
            Dictionary<string, string> data,
            bool sendEmail = true);

        //Task NotifyManyAsync(
        //    List<Guid> receiverIds,
        //    string type,
        //    Dictionary<string, string> data,
        //    bool sendEmail = true);

        Task NotifyBulkAsync(
        List<(Guid userId, Dictionary<string, string> data)> payloads,
        string type,
        bool sendEmail = true);

        //UC-46: Notify Admins for Pending Access Requests
        Task NotifyAdminsNewAccessRequestAsync(User user);
        Task NotifyUserAccessApprovedAsync(User user);

        // UC-47: Submission deadline reminders
        Task SendSubmissionDeadlineRemindersAsync(TimeSpan reminderWindow);
        Task SendReminder(Guid userId, string userName, string competitionName, DateTime deadline);

        //UC-24: Receive Competition Reminder
        Task SendCompetitionRemindersAsync(TimeSpan reminderWindow);

        //UC-48
        Task NotifyScoreChangedAsync(Submission submission, decimal previousTotalScore, decimal newTotalScore);

        Task NotifyTeamInviteAsync(Guid userId, string userName, string teamName, string competitionName);
    }
}
