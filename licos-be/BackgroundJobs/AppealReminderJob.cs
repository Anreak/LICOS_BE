using licos_be.Interfaces.IServices;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace licos_be.BackgroundJobs
{
    public class AppealReminderJob : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly TimeSpan _interval = TimeSpan.FromMinutes(10); // Runs every 10 min

        public AppealReminderJob(IServiceScopeFactory scopeFactory)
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
                    var appealCaseService = scope.ServiceProvider.GetRequiredService<IAppealCaseService>();
                    await appealCaseService.AutoRejectOverdueAppealsAsync();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Appeal Auto-Reject Job ERROR: {ex.Message}");
                }

                await Task.Delay(_interval, stoppingToken);
            }
        }
    }
}
