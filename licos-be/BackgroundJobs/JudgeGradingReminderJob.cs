using licos_be.Interfaces.IServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace licos_be.BackgroundJobs
{
    public class JudgeGradingReminderJob : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<JudgeGradingReminderJob> _logger;

        // config
        private readonly TimeSpan _interval = TimeSpan.FromMinutes(1);   // chạy mỗi 10 phút
        private readonly TimeSpan _reminderWindow = TimeSpan.FromHours(10); // nhắc trước 6h

        public JudgeGradingReminderJob(
            IServiceScopeFactory scopeFactory,
            ILogger<JudgeGradingReminderJob> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("JudgeGradingReminderJob started");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();

                    var notificationService = scope.ServiceProvider
                        .GetRequiredService<INotificationService>();

                    _logger.LogInformation("Running judge grading reminder job...");

                    await notificationService
                        .SendJudgeGradingDeadlineReminderAsync(_reminderWindow);

                    _logger.LogInformation("Judge reminder job completed");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in JudgeGradingReminderJob");
                }

                // delay
                await Task.Delay(_interval, stoppingToken);
            }

            _logger.LogInformation("JudgeGradingReminderJob stopped");
        }
    }
}
