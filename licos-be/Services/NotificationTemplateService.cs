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

                default:
                    return ("Notification", "You have a new notification.");
            }
        }
    }
}
