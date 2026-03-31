using licos_be.Interfaces.IServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace licos_be.BackgroundJobs
{
    public class SubmissionReminderJob : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly TimeSpan _interval = TimeSpan.FromHours(1);
        private readonly TimeSpan _reminderWindow = TimeSpan.FromHours(24);

        public SubmissionReminderJob(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();

                    var notificationService = scope.ServiceProvider
                        .GetRequiredService<INotificationService>();

                    await notificationService.SendSubmissionDeadlineRemindersAsync(_reminderWindow);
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