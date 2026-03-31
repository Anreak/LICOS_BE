using licos_be.Constants;
using licos_be.Interfaces.IServices;

namespace licos_be.Services
{
    public class NotificationTemplateService : INotificationTemplateService
    {
        public (string subject, string body) Generate(
            string type,
            Dictionary<string, string> data)
        {
            switch (type)
            {
                case NotificationTypes.CompetitionReminder:
                    return (
                        $"Reminder: {data["CompetitionName"]}",
                        $"Dear {data["UserName"]},<br/>" +
                        $"Event <b>{data["CompetitionName"]}</b> will start at {data["StartTime"]}."
                    );

                case NotificationTypes.CompetitionResult:
                    return (
                        $"Result: {data["CompetitionName"]}",
                        $"The results for <b>{data["CompetitionName"]}</b> have been published."
                    );

                case NotificationTypes.CompetitionCancelled:
                    return (
                        $"Event Cancelled: {data["CompetitionName"]}",
                        $"We regret to inform that <b>{data["CompetitionName"]}</b> has been cancelled."
                    );

                case NotificationTypes.PendingAccessRequest:
                    return (
                        "New Access Request",
                        $"User <b>{data["UserName"]}</b> has requested access to the system."
                    );

                case NotificationTypes.SubmissionDeadlineReminder:
                    return (
                        $"Submission Deadline Reminder",
                        $"Dear {data["UserName"]},<br/>" +
                        $"Your submission for <b>{data["CompetitionName"]}</b> closes at <b>{data["Deadline"]}</b>."
                    );

                case NotificationTypes.ScoreChanged:
                    string previousScore = data.ContainsKey("PreviousScore") ? data["PreviousScore"] : "N/A";
                    string updatedBy = data.ContainsKey("UpdatedBy") ? data["UpdatedBy"] : "Judge";
                    string updatedAt = data.ContainsKey("UpdatedAt") ? data["UpdatedAt"] : DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm UTC");

                    return (
                        "Score Updated",
                        $"Dear {data["UserName"]},<br/>" +
                        $"Your score for <b>{data["CompetitionName"]}</b> has been updated.<br/>" +
                        $"<b>Previous Score:</b> {previousScore}<br/>" +
                        $"<b>New Score:</b> {data["Score"]}<br/>" +
                        $"<b>Updated By:</b> {updatedBy}<br/>" +
                        $"<b>Updated At:</b> {updatedAt}<br/>"
                    );
                case NotificationTypes.AccessApproved:
                    return (
                        "Access Approved",
                        $"Dear {data["UserName"]},<br/>" +
                        $"Your access request has been <b>approved</b>.<br/>" +
                        $"You can now log in."
                    );
                default:
                    return ("Notification", "You have a new notification.");
            }
        }
    }
}
