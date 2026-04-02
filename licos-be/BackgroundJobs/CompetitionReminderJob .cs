using licos_be.Interfaces.IServices;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace licos_be.BackgroundJobs
{
    public class CompetitionReminderJob : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly TimeSpan _interval = TimeSpan.FromMinutes(10);
        private readonly TimeSpan _reminderWindow = TimeSpan.FromHours(2);

        public CompetitionReminderJob(IServiceScopeFactory scopeFactory)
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

                    await notificationService.SendCompetitionRemindersAsync(_reminderWindow);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Competition Reminder Job ERROR: {ex.Message}");
                }

                await Task.Delay(_interval, stoppingToken);
            }
        }
    }
}