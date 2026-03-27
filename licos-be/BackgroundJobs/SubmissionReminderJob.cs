using licos_be.Interfaces.IServices;
using Microsoft.Extensions.Hosting;

namespace licos_be.BackgroundJobs
{
    public class SubmissionReminderJob : BackgroundService
    {
        private readonly INotificationService _notificationService;
        private readonly TimeSpan _interval = TimeSpan.FromHours(1);
        private readonly TimeSpan _reminderWindow = TimeSpan.FromHours(24);

        public SubmissionReminderJob(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await _notificationService.SendSubmissionDeadlineRemindersAsync(_reminderWindow);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Submission Deadline Reminder Job ERROR: {ex.Message}");
                }

                await Task.Delay(_interval, stoppingToken);
            }
        }
    }
}
