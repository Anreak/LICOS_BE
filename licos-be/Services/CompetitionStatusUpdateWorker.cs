using licos_be.Configuration;
using licos_be.Interfaces.Services;
using Microsoft.Extensions.Options;

namespace licos_be.Services;

public sealed class CompetitionStatusUpdateWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<CompetitionStatusUpdateOptions> options,
    ILogger<CompetitionStatusUpdateWorker> logger) : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly CompetitionStatusUpdateOptions _options = options.Value;
    private readonly ILogger<CompetitionStatusUpdateWorker> _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Competition status update worker is disabled.");
            return;
        }

        var intervalSeconds = _options.IntervalSeconds < 10 ? 10 : _options.IntervalSeconds;
        var interval = TimeSpan.FromSeconds(intervalSeconds);
        _logger.LogInformation(
            "Competition status update worker started. IntervalSeconds={IntervalSeconds}",
            intervalSeconds);

        using var timer = new PeriodicTimer(interval);
        while (!stoppingToken.IsCancellationRequested)
        {
            await RunCycleAsync(stoppingToken);

            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task RunCycleAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var updateService = scope.ServiceProvider.GetRequiredService<ICompetitionStatusUpdateService>();
            var summary = await updateService.UpdateCompetitionStatusesAsync(cancellationToken);

            if (summary.TransitionedCount > 0 || summary.WarningCount > 0)
            {
                _logger.LogInformation(
                    "Competition status update cycle completed. Evaluated={EvaluatedCount}, Transitioned={TransitionedCount}, Warnings={WarningCount}, EvaluatedAtUtc={EvaluatedAtUtc:O}",
                    summary.EvaluatedCount,
                    summary.TransitionedCount,
                    summary.WarningCount,
                    summary.EvaluatedAtUtc);
            }

            
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Graceful shutdown.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Competition status update cycle failed.");
        }
    }
}
