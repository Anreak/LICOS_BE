namespace licos_be.Interfaces.Services;

public interface ICompetitionStatusUpdateService
{
    Task<CompetitionStatusUpdateSummary> UpdateCompetitionStatusesAsync(CancellationToken cancellationToken);
}

public sealed record CompetitionStatusUpdateSummary(
    DateTime EvaluatedAtUtc,
    int EvaluatedCount,
    int TransitionedCount,
    int WarningCount);
