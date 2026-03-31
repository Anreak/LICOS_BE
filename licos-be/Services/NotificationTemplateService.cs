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
                case "COMPETITION_REMINDER":
                    return (
                        $"Reminder: {data["CompetitionName"]}",
                        $"Dear {data["UserName"]},<br/>" +
                        $"Event <b>{data["CompetitionName"]}</b> will start at {data["StartTime"]}."
                    );

                case "COMPETITION_RESULT":
                    return (
                        $"Result: {data["CompetitionName"]}",
                        $"The results for <b>{data["CompetitionName"]}</b> have been published."
                    );

                case "COMPETITION_CANCELLED":
                    return (
                        $"Event Cancelled: {data["CompetitionName"]}",
                        $"We regret to inform that <b>{data["CompetitionName"]}</b> has been cancelled."
                    );

                case "PENDING_ACCESS_REQUEST":
                    return (
                        "New Access Request",
                        $"User <b>{data["UserName"]}</b> has requested access to the system."
                    );

                case "SUBMISSION_DEADLINE_REMINDER":
                    return (
                        $"Submission Deadline Reminder",
                        $"Dear {data["UserName"]},<br/>" +
                        $"Your submission for <b>{data["CompetitionName"]}</b> closes at <b>{data["Deadline"]}</b>."
                    );

                case "SCORE_CHANGED":
                    return (
                        $"Score Updated",
                        $"Your score for <b>{data["CompetitionName"]}</b> has been updated to <b>{data["Score"]}</b>."
                    );
                case "ACCESS_APPROVED":
                    return (
                        "Access Approved",
                        $"Dear {data["UserName"]},<br/>" +
                        $"Your access request has been <b>approved</b>.<br/>" +
                        $"You can now log in."
                    );
                case "AWARD_RECEIVED":
                    return (
                        $"Chúc mừng! Bạn đã đạt {data["PrizeName"]}",
                        $"Chúc mừng <b>{data["WinnerName"]}</b>!<br/>" +
                        $"Bạn đã xuất sắc đạt được <b>{data["PrizeName"]}</b> trong cuộc thi <b>{data["CompetitionName"]}</b>."
                    );
                default:
                    return ("Notification", "You have a new notification.");
            }
        }
    }
}
