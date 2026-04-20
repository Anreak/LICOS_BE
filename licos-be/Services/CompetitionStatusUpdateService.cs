using System.Text.Json;
using licos_be.Hubs;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Services;
using licos_be.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Services;

public sealed class CompetitionStatusUpdateService(
    LicosDbContext dbContext,
    IHubContext<NotificationHub> hubContext,
    IPrizeService prizeService,
    ICertificateService certificateService,
    INotificationService notificationService,
    ILogger<CompetitionStatusUpdateService> logger) : ICompetitionStatusUpdateService
{
    private const string StatusRegistrationOpen = "REGISTRATION_OPEN";
    private const string StatusSubmissionOpen = "SUBMISSION_OPEN";
    private const string StatusJudging = "JUDGING";
    private const string StatusResultsPublished = "RESULTS_PUBLISHED";
    private const string StatusAppealOpen = "APPEAL_OPEN";
    private const string StatusAwarding = "AWARDING";
    private const string StatusClosed = "CLOSED";

    private readonly LicosDbContext _dbContext = dbContext;
    private readonly IHubContext<NotificationHub> _hubContext = hubContext;
    private readonly IPrizeService _prizeService = prizeService;
    private readonly ICertificateService _certificateService = certificateService;
    private readonly INotificationService _notificationService = notificationService;
    private readonly ILogger<CompetitionStatusUpdateService> _logger = logger;

    private static readonly string[] AutoManagedStatuses =
    [
        StatusRegistrationOpen,
        StatusSubmissionOpen,
        StatusJudging,
        StatusResultsPublished,
        StatusAppealOpen
    ];

    public async Task<CompetitionStatusUpdateSummary> UpdateCompetitionStatusesAsync(
        CancellationToken cancellationToken,
        Guid? competitionId = null)
    {
        var nowUtc = DateTime.UtcNow;
        var candidates = await _dbContext.Competitions
            .AsNoTracking()
            .Where(x =>
                AutoManagedStatuses.Contains(x.StatusCode)
                && (!competitionId.HasValue || x.CompetitionId == competitionId.Value))
            .OrderBy(x => x.CompetitionId)
            .Select(x => new CompetitionStatusCandidate(
                x.CompetitionId,
                x.StatusCode,
                x.SubmissionOpenAt,
                x.SubmissionCloseAt,
                x.ResultsPublishedAt,
                x.AppealCloseAt,
                x.Prizes.Any(p => p.Rewards.Any()),
                x.Prizes.Any(p => p.CertificateTemplateId != null || p.MonetaryValue > 0),
                x.PrizeAwards.Any() && x.PrizeAwards.All(pa => pa.IsAwarded)))
            .ToListAsync(cancellationToken);

        var warningCount = 0;
        var transitionCount = 0;
        var auditLogs = new List<AuditLog>();
        var transitionEvents = new List<CompetitionStatusChangedEvent>();
        var details = new List<CompetitionStatusUpdateDetail>();

        var ownsTransaction = _dbContext.Database.CurrentTransaction is null;
        await using var transaction = ownsTransaction
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            foreach (var candidate in candidates)
            {
                var decision = EvaluateTransition(candidate, nowUtc);
                if (decision.WarningCode is not null)
                {
                    warningCount++;
                    details.Add(new CompetitionStatusUpdateDetail(
                        CompetitionId: candidate.CompetitionId,
                        PreviousStatusCode: candidate.StatusCode,
                        NewStatusCode: null,
                        RuleCode: null,
                        WarningCode: decision.WarningCode,
                        WarningMessage: decision.WarningMessage,
                        Transitioned: false));
                    _logger.LogWarning(
                        "Skipped auto status update for competition {CompetitionId}. Status={StatusCode}, WarningCode={WarningCode}, Message={WarningMessage}",
                        candidate.CompetitionId,
                        candidate.StatusCode,
                        decision.WarningCode,
                        decision.WarningMessage);
                    continue;
                }

                if (decision.NextStatusCode is null || decision.RuleCode is null)
                {
                    details.Add(new CompetitionStatusUpdateDetail(
                        CompetitionId: candidate.CompetitionId,
                        PreviousStatusCode: candidate.StatusCode,
                        NewStatusCode: candidate.StatusCode,
                        RuleCode: null,
                        WarningCode: null,
                        WarningMessage: null,
                        Transitioned: false));
                    continue;
                }

                var currentStatus = candidate.StatusCode;
                var nextStatus = decision.NextStatusCode;
                var competitions = _dbContext.Competitions
                    .Where(x => x.CompetitionId == candidate.CompetitionId && x.StatusCode == currentStatus);
                var affectedRows = nextStatus == StatusClosed
                    ? await competitions.ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(x => x.StatusCode, _ => nextStatus)
                            .SetProperty(x => x.PreviousStatusCode, _ => (string?)null)
                            .SetProperty(x => x.PausedAt, _ => (DateTime?)null)
                            .SetProperty(x => x.PausedByUserId, _ => (Guid?)null)
                            .SetProperty(x => x.PauseReason, _ => (string?)null)
                            .SetProperty(x => x.ClosedAt, _ => nowUtc)
                            .SetProperty(x => x.UpdatedAt, _ => nowUtc)
                            .SetProperty(x => x.UpdatedByUserId, _ => (Guid?)null),
                        cancellationToken)
                    : await competitions.ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(x => x.StatusCode, _ => nextStatus)
                            .SetProperty(x => x.PreviousStatusCode, _ => (string?)null)
                            .SetProperty(x => x.PausedAt, _ => (DateTime?)null)
                            .SetProperty(x => x.PausedByUserId, _ => (Guid?)null)
                            .SetProperty(x => x.PauseReason, _ => (string?)null)
                            .SetProperty(x => x.UpdatedAt, _ => nowUtc)
                            .SetProperty(x => x.UpdatedByUserId, _ => (Guid?)null),
                        cancellationToken);

                if (affectedRows == 0)
                {
                    _logger.LogInformation(
                        "Skipped stale competition status update for competition {CompetitionId}. ExpectedCurrentStatus={ExpectedStatus}, TargetStatus={TargetStatus}",
                        candidate.CompetitionId,
                        currentStatus,
                        nextStatus);
                    details.Add(new CompetitionStatusUpdateDetail(
                        CompetitionId: candidate.CompetitionId,
                        PreviousStatusCode: currentStatus,
                        NewStatusCode: nextStatus,
                        RuleCode: decision.RuleCode,
                        WarningCode: "STALE_STATE",
                        WarningMessage: "Competition status changed concurrently before transition could be applied.",
                        Transitioned: false));
                    continue;
                }

                transitionCount++;
                transitionEvents.Add(new CompetitionStatusChangedEvent(
                    candidate.CompetitionId,
                    currentStatus,
                    nextStatus,
                    decision.RuleCode,
                    nowUtc));
                details.Add(new CompetitionStatusUpdateDetail(
                    CompetitionId: candidate.CompetitionId,
                    PreviousStatusCode: currentStatus,
                    NewStatusCode: nextStatus,
                    RuleCode: decision.RuleCode,
                    WarningCode: null,
                    WarningMessage: null,
                    Transitioned: true));
                auditLogs.Add(BuildAuditLog(
                    candidate.CompetitionId,
                    currentStatus,
                    nextStatus,
                    decision.RuleCode,
                    nowUtc));
            }

            if (auditLogs.Count > 0)
            {
                _dbContext.AuditLogs.AddRange(auditLogs);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            if (ownsTransaction && transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch
        {
            if (ownsTransaction && transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }
            throw;
        }

        foreach (var transitionEvent in transitionEvents)
        {
            try
            {
                await _hubContext.Clients.All.SendAsync(
                    "CompetitionStatusChanged",
                    new
                    {
                        transitionEvent.CompetitionId,
                        transitionEvent.PreviousStatusCode,
                        transitionEvent.NewStatusCode,
                        transitionEvent.RuleCode,
                        transitionEvent.OccurredAtUtc
                    },
                    cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Failed to push SignalR competition status update event. CompetitionId={CompetitionId}, NewStatus={NewStatus}",
                    transitionEvent.CompetitionId,
                    transitionEvent.NewStatusCode);
            }

            // --- AWARDING AUTOMATION (UC-Awarding) ---
            if (transitionEvent.NewStatusCode == StatusAwarding)
            {
                try
                {
                    _logger.LogInformation("Starting Awarding Workflow for Competition {CompetitionId}", transitionEvent.CompetitionId);

                    // 1. Award Prizes (Creates PrizeAward records)
                    await _prizeService.AwardPrizesAsync(transitionEvent.CompetitionId);

                    // 2. Generate Certificates (Generates IssuedCertificates)
                    await _certificateService.GenerateBatchAsync(transitionEvent.CompetitionId);

                    // 3. Selective Auto-Confirmation
                    // Only auto-confirm if competition has NO physical rewards.
                    // This keeps the manual confirmation flow intact for competitions with physical rewards.
                    var hasPhysicalRewards = await _dbContext.Prizes
                        .Where(p => p.CompetitionId == transitionEvent.CompetitionId)
                        .AnyAsync(p => p.Rewards.Any(), cancellationToken);

                    if (!hasPhysicalRewards)
                    {
                        await _dbContext.PrizeAwards
                            .Where(pa => pa.CompetitionId == transitionEvent.CompetitionId)
                            .ExecuteUpdateAsync(setter => setter
                                .SetProperty(pa => pa.IsAwarded, true)
                                .SetProperty(pa => pa.AwardedAt, nowUtc),
                            cancellationToken);
                        _logger.LogInformation("Auto-confirmed all awards for competition {CompetitionId} (No physical rewards).", transitionEvent.CompetitionId);
                    }

                    _logger.LogInformation("Successfully completed Awarding Workflow for Competition {CompetitionId}", transitionEvent.CompetitionId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to complete Awarding Workflow for competition {CompetitionId}", transitionEvent.CompetitionId);
                }
            }
        }

        return new CompetitionStatusUpdateSummary(
            EvaluatedAtUtc: nowUtc,
            EvaluatedCount: candidates.Count,
            TransitionedCount: transitionCount,
            WarningCount: warningCount,
            Details: details);
    }

    private static StatusTransitionDecision EvaluateTransition(CompetitionStatusCandidate candidate, DateTime nowUtc)
    {
        return candidate.StatusCode switch
        {
            StatusRegistrationOpen => nowUtc >= candidate.SubmissionOpenAt
                ? StatusTransitionDecision.Transition(StatusSubmissionOpen, "R1_REGISTRATION_TO_SUBMISSION")
                : StatusTransitionDecision.NoTransition(),

            StatusSubmissionOpen => nowUtc > candidate.SubmissionCloseAt
                ? StatusTransitionDecision.Transition(StatusJudging, "R2_SUBMISSION_TO_JUDGING")
                : StatusTransitionDecision.NoTransition(),

            StatusJudging => EvaluateJudgingTransition(),

            StatusResultsPublished => EvaluateResultsPublishedTransition(candidate),

            StatusAppealOpen => EvaluateAppealOpenTransition(candidate, nowUtc),

            StatusAwarding => EvaluateAwardingTransition(candidate),

            _ => StatusTransitionDecision.NoTransition()
        };
    }

    private static StatusTransitionDecision EvaluateJudgingTransition()
    {
        // Results publishing is a manual domain action, not an automatic scheduler transition.
        return StatusTransitionDecision.NoTransition();
    }

    private static StatusTransitionDecision EvaluateResultsPublishedTransition(CompetitionStatusCandidate candidate)
    {
        if (!candidate.ResultsPublishedAt.HasValue)
        {
            return StatusTransitionDecision.Warning(
                warningCode: "MISSING_RESULTS_PUBLISHED_AT",
                warningMessage: "ResultsPublishedAt must be set for RESULTS_PUBLISHED transitions.");
        }

        if (HasInvalidAppealTimeline(candidate.ResultsPublishedAt.Value, candidate.AppealCloseAt))
        {
            return StatusTransitionDecision.Warning(
                warningCode: "INVALID_RESULTS_APPEAL_TIMELINE",
                warningMessage: "AppealCloseAt must be greater than ResultsPublishedAt when AppealCloseAt is set.");
        }

        if (!candidate.AppealCloseAt.HasValue)
        {
            var hasAnyPrizes = candidate.HasPrizeRewards || candidate.HasAutoPrizes;
            return hasAnyPrizes
                ? StatusTransitionDecision.Transition(StatusAwarding, "R5A_RESULTS_PUBLISHED_TO_AWARDING_NO_APPEAL_WINDOW")
                : StatusTransitionDecision.Transition(StatusClosed, "R5B_RESULTS_PUBLISHED_TO_CLOSED_NO_REWARDS_NO_APPEAL_WINDOW");
        }

        return StatusTransitionDecision.Transition(StatusAppealOpen, "R4_RESULTS_PUBLISHED_TO_APPEAL_OPEN");
    }

    private static StatusTransitionDecision EvaluateAppealOpenTransition(CompetitionStatusCandidate candidate, DateTime nowUtc)
    {
        if (!HasValidAppealTimeline(candidate.ResultsPublishedAt, candidate.AppealCloseAt))
        {
            return StatusTransitionDecision.Warning(
                warningCode: "INVALID_RESULTS_APPEAL_TIMELINE",
                warningMessage: "APPEAL_OPEN requires AppealCloseAt to be set and greater than ResultsPublishedAt.");
        }

        if (nowUtc < candidate.AppealCloseAt!.Value)
        {
            return StatusTransitionDecision.NoTransition();
        }

        var hasAnyPrizes = candidate.HasPrizeRewards || candidate.HasAutoPrizes;
        return hasAnyPrizes
            ? StatusTransitionDecision.Transition(StatusAwarding, "R6_APPEAL_OPEN_TO_AWARDING")
            : StatusTransitionDecision.Transition(StatusClosed, "R6B_APPEAL_OPEN_TO_CLOSED_NO_REWARDS");
    }

    private static StatusTransitionDecision EvaluateAwardingTransition(CompetitionStatusCandidate candidate)
    {
        // If all prizes are already awarded (confirmed), move to CLOSED.
        // This is primarily for the automated awarding flow.
        return candidate.IsAllAwarded
            ? StatusTransitionDecision.Transition(StatusClosed, "R7_AWARDING_TO_CLOSED_AUTOMATED")
            : StatusTransitionDecision.NoTransition();
    }

    private static bool HasInvalidAppealTimeline(DateTime resultsPublishedAt, DateTime? appealCloseAt)
    {
        return appealCloseAt.HasValue
               && appealCloseAt.Value <= resultsPublishedAt;
    }

    private static bool HasValidAppealTimeline(DateTime? resultsPublishedAt, DateTime? appealCloseAt)
    {
        return resultsPublishedAt.HasValue
               && appealCloseAt.HasValue
               && appealCloseAt.Value > resultsPublishedAt.Value;
    }

    private static AuditLog BuildAuditLog(
        Guid competitionId,
        string previousStatus,
        string newStatus,
        string ruleCode,
        DateTime occurredAtUtc)
    {
        return new AuditLog
        {
            AuditLogId = Guid.NewGuid(),
            ActorUserId = null,
            ActionCode = "COMPETITION_STATUS_AUTO_UPDATED",
            EntityTypeCode = "Competition",
            EntityId = competitionId,
            CompetitionId = competitionId,
            CorrelationId = Guid.NewGuid(),
            DetailsJson = JsonSerializer.Serialize(new
            {
                PreviousStatus = previousStatus,
                NewStatus = newStatus,
                RuleCode = ruleCode,
                OccurredAtUtc = occurredAtUtc
            }),
            OccurredAt = occurredAtUtc
        };
    }

    private sealed record CompetitionStatusCandidate(
        Guid CompetitionId,
        string StatusCode,
        DateTime SubmissionOpenAt,
        DateTime SubmissionCloseAt,
        DateTime? ResultsPublishedAt,
        DateTime? AppealCloseAt,
        bool HasPrizeRewards,
        bool HasAutoPrizes,
        bool IsAllAwarded);

    private sealed record CompetitionStatusChangedEvent(
        Guid CompetitionId,
        string PreviousStatusCode,
        string NewStatusCode,
        string RuleCode,
        DateTime OccurredAtUtc);

    private sealed record StatusTransitionDecision(
        string? NextStatusCode,
        string? RuleCode,
        string? WarningCode,
        string? WarningMessage)
    {
        public static StatusTransitionDecision NoTransition() =>
            new(
                NextStatusCode: null,
                RuleCode: null,
                WarningCode: null,
                WarningMessage: null);

        public static StatusTransitionDecision Transition(string nextStatusCode, string ruleCode) =>
            new(
                NextStatusCode: nextStatusCode,
                RuleCode: ruleCode,
                WarningCode: null,
                WarningMessage: null);

        public static StatusTransitionDecision Warning(string warningCode, string warningMessage) =>
            new(
                NextStatusCode: null,
                RuleCode: null,
                WarningCode: warningCode,
                WarningMessage: warningMessage);
    }
}
