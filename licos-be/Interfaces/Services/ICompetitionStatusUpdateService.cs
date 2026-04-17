namespace licos_be.Interfaces.Services;

public interface ICompetitionStatusUpdateService
{
    Task<CompetitionStatusUpdateSummary> UpdateCompetitionStatusesAsync(
        CancellationToken cancellationToken,
        Guid? competitionId = null);
}

public sealed record CompetitionStatusUpdateSummary(
    DateTime EvaluatedAtUtc,
    int EvaluatedCount,
    int TransitionedCount,
    int WarningCount,
    IReadOnlyCollection<CompetitionStatusUpdateDetail> Details);

public sealed record CompetitionStatusUpdateDetail(
    Guid CompetitionId,
    string PreviousStatusCode,
    string? NewStatusCode,
    string? RuleCode,
    string? WarningCode,
    string? WarningMessage,
    bool Transitioned);
