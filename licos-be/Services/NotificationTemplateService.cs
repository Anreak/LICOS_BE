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
                case "COMPETITION_SUSPENDED":
                    return (
                        $"Competition Suspended: {data["CompetitionName"]}",
                        $"Competition <b>{data["CompetitionName"]}</b> was suspended.<br/>" +
                        $"Previous status: <b>{data["PreviousStatus"]}</b><br/>" +
                        $"Current status: <b>{data["CurrentStatus"]}</b><br/>" +
                        $"Action by: <b>{data["ActionBy"]}</b><br/>" +
                        $"At: <b>{data["AtUtc"]}</b><br/>" +
                        (string.IsNullOrWhiteSpace(data["Note"]) ? "" : $"Note: {data["Note"]}")
                    );
                case "COMPETITION_RESUMED":
                    return (
                        $"Competition Resumed: {data["CompetitionName"]}",
                        $"Competition <b>{data["CompetitionName"]}</b> was resumed.<br/>" +
                        $"Previous status: <b>{data["PreviousStatus"]}</b><br/>" +
                        $"Current status: <b>{data["CurrentStatus"]}</b><br/>" +
                        $"Action by: <b>{data["ActionBy"]}</b><br/>" +
                        $"At: <b>{data["AtUtc"]}</b><br/>" +
                        (string.IsNullOrWhiteSpace(data["Note"]) ? "" : $"Note: {data["Note"]}")
                    );
                case "PARTICIPANT_REMOVED":
                    return (
                        $"Participation Updated: {data["CompetitionName"]}",
                        $"Your participant status in <b>{data["CompetitionName"]}</b> was changed to <b>{data["RemovalType"]}</b>.<br/>" +
                        $"Reason: <b>{data["Reason"]}</b>"
                    );
                case "ACCESS_APPROVED":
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
