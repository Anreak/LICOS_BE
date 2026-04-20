using licos_be.DTOs.Admin;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Services;
using licos_be.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Services;

public sealed class AdminCompetitionStatusDemoService(
    LicosDbContext dbContext,
    ICompetitionStatusUpdateService competitionStatusUpdateService,
    ILogger<AdminCompetitionStatusDemoService> logger) : IAdminCompetitionStatusDemoService
{
    private const string StatusRegistrationOpen = "REGISTRATION_OPEN";
    private const string StatusSubmissionOpen = "SUBMISSION_OPEN";
    private const string StatusResultsPublished = "RESULTS_PUBLISHED";
    private const string StatusAppealOpen = "APPEAL_OPEN";
    private const string StatusJudging = "JUDGING";
    private const string StatusAwarding = "AWARDING";
    private const string StatusClosed = "CLOSED";

    private readonly LicosDbContext _dbContext = dbContext;
    private readonly ICompetitionStatusUpdateService _competitionStatusUpdateService = competitionStatusUpdateService;
    private readonly ILogger<AdminCompetitionStatusDemoService> _logger = logger;

    public async Task<AdminCompetitionStatusDemoListResponseDto> GetDemoCompetitionsAsync(
        string? search,
        string? status,
        CancellationToken cancellationToken)
    {
        var normalizedSearch = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        var normalizedStatus = string.IsNullOrWhiteSpace(status) ? null : status.Trim().ToUpperInvariant();
        var nowUtc = DateTime.UtcNow;

        var query = _dbContext.Competitions
            .AsNoTracking()
            .AsQueryable();

        if (normalizedStatus is not null)
        {
            query = query.Where(x => x.StatusCode == normalizedStatus);
        }

        if (normalizedSearch is not null)
        {
            query = query.Where(x =>
                EF.Functions.Like(x.CompetitionCode, $"%{normalizedSearch}%")
                || EF.Functions.Like(x.Title, $"%{normalizedSearch}%"));
        }

        var rows = await query
            .OrderByDescending(x => x.UpdatedAt)
            .Take(200)
            .Select(x => new DemoCompetitionProjection
            {
                CompetitionId = x.CompetitionId,
                CompetitionCode = x.CompetitionCode,
                Title = x.Title,
                StatusCode = x.StatusCode,
                MentorReviewStatusCode = x.MentorReviewStatusCode,
                RegistrationOpenAt = x.RegistrationOpenAt,
                RegistrationCloseAt = x.RegistrationCloseAt,
                SubmissionOpenAt = x.SubmissionOpenAt,
                SubmissionCloseAt = x.SubmissionCloseAt,
                ExpectedResultsPublishedAt = x.ExpectedResultsPublishedAt,
                VotingOpenAt = x.VotingOpenAt,
                VotingCloseAt = x.VotingCloseAt,
                ResultsPublishedAt = x.ResultsPublishedAt,
                AppealCloseAt = x.AppealCloseAt,
                AppealReceptionDays = x.AppealReceptionDays,
                HasPrizeRewards = x.Prizes.Any(p => p.Rewards.Any()),
                HasPositiveMonetaryValue = x.Prizes.Any(p => p.MonetaryValue.HasValue && p.MonetaryValue.Value > 0m)
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(row =>
            {
                var plan = BuildTransitionPlan(
                    statusCode: row.StatusCode,
                    registrationOpenAt: row.RegistrationOpenAt,
                    submissionOpenAt: row.SubmissionOpenAt,
                    submissionCloseAt: row.SubmissionCloseAt,
                    votingOpenAt: row.VotingOpenAt,
                    votingCloseAt: row.VotingCloseAt,
                    resultsPublishedAt: row.ResultsPublishedAt,
                    appealCloseAt: row.AppealCloseAt,
                    appealReceptionDays: row.AppealReceptionDays,
                    hasPrizeRewards: row.HasPrizeRewards,
                    hasPositiveMonetaryValue: row.HasPositiveMonetaryValue,
                    nowUtc: nowUtc);

                return new AdminCompetitionStatusDemoItemDto
                {
                    CompetitionId = row.CompetitionId,
                    CompetitionCode = row.CompetitionCode,
                    Title = row.Title,
                    StatusCode = row.StatusCode,
                    MentorReviewStatusCode = row.MentorReviewStatusCode,
                    RegistrationOpenAt = row.RegistrationOpenAt,
                    RegistrationCloseAt = row.RegistrationCloseAt,
                    SubmissionOpenAt = row.SubmissionOpenAt,
                    SubmissionCloseAt = row.SubmissionCloseAt,
                    ExpectedResultsPublishedAt = row.ExpectedResultsPublishedAt,
                    VotingOpenAt = row.VotingOpenAt,
                    VotingCloseAt = row.VotingCloseAt,
                    ResultsPublishedAt = row.ResultsPublishedAt,
                    AppealCloseAt = row.AppealCloseAt,
                    AppealReceptionDays = row.AppealReceptionDays,
                    IsSupportedForAdvanceDemo = plan.IsSupported,
                    IsActionBlocked = !string.IsNullOrWhiteSpace(plan.BlockingMessage),
                    BlockingReason = plan.BlockingMessage,
                    NextRuleCode = plan.RuleCode,
                    NextStatusCode = plan.NextStatusCode,
                    NextThresholdUtc = plan.ThresholdUtc,
                    PreviewShiftSeconds = plan.ShiftSeconds,
                    PreviewNote = plan.Message
                };
            })
            .ToList();

        return new AdminCompetitionStatusDemoListResponseDto
        {
            GeneratedAtUtc = nowUtc,
            Items = items
        };
    }

    public async Task<AdminCompetitionStatusAdvanceResponseDto> AdvanceCompetitionToNextAutoStatusAsync(
        Guid competitionId,
        Guid adminUserId,
        CancellationToken cancellationToken)
    {
        var competition = await _dbContext.Competitions
            .FirstOrDefaultAsync(x => x.CompetitionId == competitionId, cancellationToken);

        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound, "Không tìm thấy cuộc thi.");
        }

        var hasPrizeRewards = await _dbContext.Prizes
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId)
            .AnyAsync(x => x.Rewards.Any(), cancellationToken);
        var hasPositiveMonetaryValue = await _dbContext.Prizes
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId)
            .AnyAsync(x => x.MonetaryValue.HasValue && x.MonetaryValue.Value > 0m, cancellationToken);

        var nowUtc = DateTime.UtcNow;
        var plan = BuildTransitionPlan(
            statusCode: competition.StatusCode,
            registrationOpenAt: competition.RegistrationOpenAt,
            submissionOpenAt: competition.SubmissionOpenAt,
            submissionCloseAt: competition.SubmissionCloseAt,
            votingOpenAt: competition.VotingOpenAt,
            votingCloseAt: competition.VotingCloseAt,
            resultsPublishedAt: competition.ResultsPublishedAt,
            appealCloseAt: competition.AppealCloseAt,
            appealReceptionDays: competition.AppealReceptionDays,
            hasPrizeRewards: hasPrizeRewards,
            hasPositiveMonetaryValue: hasPositiveMonetaryValue,
            nowUtc: nowUtc);

        if (!plan.IsSupported)
        {
            throw new CompetitionServiceException(StatusCodes.Status409Conflict, plan.Message);
        }

        if (!string.IsNullOrWhiteSpace(plan.BlockingMessage))
        {
            throw new CompetitionServiceException(StatusCodes.Status409Conflict, plan.BlockingMessage);
        }

        var beforeStatusCode = competition.StatusCode;
        var beforeTimeline = BuildTimelineSnapshot(competition);
        var shiftSeconds = plan.ShiftSeconds;
        var bypassEnabled = false;

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            if (shiftSeconds > 0)
            {
                await SetTimelineBypassContextAsync(1, cancellationToken);
                bypassEnabled = true;
                await ShiftTimelineFieldsAsync(competitionId, shiftSeconds, adminUserId, cancellationToken);
            }

            var updateSummary = await _competitionStatusUpdateService.UpdateCompetitionStatusesAsync(
                cancellationToken,
                competitionId);

            if (bypassEnabled)
            {
                await SetTimelineBypassContextAsync(null, cancellationToken);
                bypassEnabled = false;
            }

            await transaction.CommitAsync(cancellationToken);

            var afterCompetition = await _dbContext.Competitions
                .AsNoTracking()
                .FirstAsync(x => x.CompetitionId == competitionId, cancellationToken);

            return new AdminCompetitionStatusAdvanceResponseDto
            {
                CompetitionId = competitionId,
                PreviousStatusCode = beforeStatusCode,
                CurrentStatusCode = afterCompetition.StatusCode,
                NextRuleCode = plan.RuleCode,
                NextStatusCode = plan.NextStatusCode,
                NextThresholdUtc = plan.ThresholdUtc,
                AppliedShiftSeconds = shiftSeconds,
                ExecutedAtUtc = nowUtc,
                TimelineBefore = beforeTimeline,
                TimelineAfter = BuildTimelineSnapshot(afterCompetition),
                UpdateSummary = MapSummary(updateSummary)
            };
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
        finally
        {
            if (bypassEnabled)
            {
                try
                {
                    await SetTimelineBypassContextAsync(null, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Unable to clear ADMIN_DEMO_TIMELINE_SHIFT_BYPASS context after failed demo advance for competition {CompetitionId}",
                        competitionId);
                }
            }
        }
    }

    private async Task ShiftTimelineFieldsAsync(
        Guid competitionId,
        long shiftSeconds,
        Guid adminUserId,
        CancellationToken cancellationToken)
    {
        var shift = (double)shiftSeconds;
        var affected = await _dbContext.Competitions
            .Where(x => x.CompetitionId == competitionId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.RegistrationOpenAt, x => x.RegistrationOpenAt.AddSeconds(-shift))
                .SetProperty(x => x.RegistrationCloseAt, x => x.RegistrationCloseAt.AddSeconds(-shift))
                .SetProperty(x => x.SubmissionOpenAt, x => x.SubmissionOpenAt.AddSeconds(-shift))
                .SetProperty(x => x.SubmissionCloseAt, x => x.SubmissionCloseAt.AddSeconds(-shift))
                .SetProperty(x => x.ExpectedResultsPublishedAt, x => x.ExpectedResultsPublishedAt.AddSeconds(-shift))
                .SetProperty(
                    x => x.VotingOpenAt,
                    x => x.VotingOpenAt.HasValue
                        ? x.VotingOpenAt.Value.AddSeconds(-shift)
                        : (DateTime?)null)
                .SetProperty(
                    x => x.VotingCloseAt,
                    x => x.VotingCloseAt.HasValue
                        ? x.VotingCloseAt.Value.AddSeconds(-shift)
                        : (DateTime?)null)
                .SetProperty(
                    x => x.ResultsPublishedAt,
                    x => x.AppealReceptionDays.HasValue && x.ResultsPublishedAt.HasValue
                        ? x.ResultsPublishedAt.Value.AddSeconds(-shift)
                        : x.ResultsPublishedAt)
                .SetProperty(
                    x => x.AppealCloseAt,
                    x => x.AppealReceptionDays.HasValue && x.AppealCloseAt.HasValue
                        ? x.AppealCloseAt.Value.AddSeconds(-shift)
                        : x.AppealCloseAt)
                .SetProperty(x => x.UpdatedAt, _ => DateTime.UtcNow)
                .SetProperty(x => x.UpdatedByUserId, _ => adminUserId),
                cancellationToken);

        if (affected == 0)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound, "Không tìm thấy cuộc thi để dịch mốc thời gian.");
        }
    }

    private async Task SetTimelineBypassContextAsync(int? value, CancellationToken cancellationToken)
    {
        var parameter = new SqlParameter("@value", value.HasValue ? value.Value : DBNull.Value);
        await _dbContext.Database.ExecuteSqlRawAsync(
            "EXEC sys.sp_set_session_context @key=N'ADMIN_DEMO_TIMELINE_SHIFT_BYPASS', @value=@value;",
            [parameter],
            cancellationToken);
    }

    private static AdminCompetitionStatusDemoTimelineSnapshotDto BuildTimelineSnapshot(Competition competition)
    {
        return new AdminCompetitionStatusDemoTimelineSnapshotDto
        {
            RegistrationOpenAt = competition.RegistrationOpenAt,
            RegistrationCloseAt = competition.RegistrationCloseAt,
            SubmissionOpenAt = competition.SubmissionOpenAt,
            SubmissionCloseAt = competition.SubmissionCloseAt,
            ExpectedResultsPublishedAt = competition.ExpectedResultsPublishedAt,
            VotingOpenAt = competition.VotingOpenAt,
            VotingCloseAt = competition.VotingCloseAt,
            ResultsPublishedAt = competition.ResultsPublishedAt,
            AppealCloseAt = competition.AppealCloseAt
        };
    }

    private static AdminCompetitionStatusUpdateSummaryDto MapSummary(CompetitionStatusUpdateSummary summary)
    {
        return new AdminCompetitionStatusUpdateSummaryDto
        {
            EvaluatedAtUtc = summary.EvaluatedAtUtc,
            EvaluatedCount = summary.EvaluatedCount,
            TransitionedCount = summary.TransitionedCount,
            WarningCount = summary.WarningCount,
            Details = summary.Details
                .Select(x => new AdminCompetitionStatusUpdateDetailDto
                {
                    CompetitionId = x.CompetitionId,
                    PreviousStatusCode = x.PreviousStatusCode,
                    NewStatusCode = x.NewStatusCode,
                    RuleCode = x.RuleCode,
                    WarningCode = x.WarningCode,
                    WarningMessage = x.WarningMessage,
                    Transitioned = x.Transitioned
                })
                .ToList()
        };
    }

    private static TransitionPlan BuildTransitionPlan(
        string? statusCode,
        DateTime registrationOpenAt,
        DateTime submissionOpenAt,
        DateTime submissionCloseAt,
        DateTime? votingOpenAt,
        DateTime? votingCloseAt,
        DateTime? resultsPublishedAt,
        DateTime? appealCloseAt,
        int? appealReceptionDays,
        bool hasPrizeRewards,
        bool hasPositiveMonetaryValue,
        DateTime nowUtc)
    {
        var status = string.IsNullOrWhiteSpace(statusCode)
            ? string.Empty
            : statusCode.Trim().ToUpperInvariant();

        if (status == StatusRegistrationOpen)
        {
            var shiftThreshold = nowUtc < registrationOpenAt
                ? registrationOpenAt
                : submissionOpenAt;
            var shiftSeconds = CalculateShiftSeconds(nowUtc, shiftThreshold);
            var message = nowUtc < registrationOpenAt
                ? "Dịch mốc thời gian theo RegistrationOpenAt để mở đăng ký trước, sau đó chạy chu kỳ cập nhật trạng thái."
                : "Dịch mốc thời gian theo SubmissionOpenAt để tiến sang SUBMISSION_OPEN, sau đó chạy chu kỳ cập nhật trạng thái.";

            return new TransitionPlan(
                IsSupported: true,
                RuleCode: "R1_REGISTRATION_TO_SUBMISSION",
                NextStatusCode: StatusSubmissionOpen,
                ThresholdUtc: shiftThreshold,
                ShiftSeconds: shiftSeconds,
                Message: message,
                BlockingMessage: null);
        }

        if (status == StatusSubmissionOpen)
        {
            var threshold = submissionCloseAt.AddSeconds(1);
            var shiftSeconds = CalculateShiftSeconds(nowUtc, threshold);
            return new TransitionPlan(
                IsSupported: true,
                RuleCode: "R2_SUBMISSION_TO_JUDGING",
                NextStatusCode: StatusJudging,
                ThresholdUtc: threshold,
                ShiftSeconds: shiftSeconds,
                Message: "Dịch mốc thời gian để now > SubmissionCloseAt, sau đó chạy chu kỳ cập nhật trạng thái.",
                BlockingMessage: null);
        }

        if (status == StatusJudging)
        {
            if (!votingOpenAt.HasValue
                || !votingCloseAt.HasValue
                || votingOpenAt.Value >= votingCloseAt.Value)
            {
                return new TransitionPlan(
                    IsSupported: false,
                    RuleCode: null,
                    NextStatusCode: null,
                    ThresholdUtc: null,
                    ShiftSeconds: 0,
                    Message: "Trạng thái JUDGING chỉ hỗ trợ demo voting khi VotingOpenAt/VotingCloseAt hợp lệ.",
                    BlockingMessage: null);
            }

            var threshold = nowUtc < votingOpenAt.Value
                ? votingOpenAt.Value
                : votingCloseAt.Value;
            var shiftSeconds = CalculateShiftSeconds(nowUtc, threshold);
            var message = nowUtc < votingOpenAt.Value
                ? "Dịch mốc thời gian theo VotingOpenAt để mở giai đoạn voting trong JUDGING; scheduler vẫn không tự chuyển khỏi JUDGING."
                : nowUtc < votingCloseAt.Value
                    ? "Dịch mốc thời gian theo VotingCloseAt để kết thúc voting trong JUDGING; scheduler vẫn không tự chuyển khỏi JUDGING."
                    : "Voting đã qua mốc VotingCloseAt; chạy scheduler chỉ đồng bộ trạng thái hiện tại theo rule JUDGING (không tự chuyển).";

            return new TransitionPlan(
                IsSupported: true,
                RuleCode: "J1_JUDGING_VOTING_WINDOW_DEMO_SHIFT",
                NextStatusCode: StatusJudging,
                ThresholdUtc: threshold,
                ShiftSeconds: shiftSeconds,
                Message: message,
                BlockingMessage: null);
        }

        if (status == StatusResultsPublished)
        {
            if (!resultsPublishedAt.HasValue)
            {
                return new TransitionPlan(
                    IsSupported: true,
                    RuleCode: null,
                    NextStatusCode: null,
                    ThresholdUtc: null,
                    ShiftSeconds: 0,
                    Message: "RESULTS_PUBLISHED yêu cầu ResultsPublishedAt để chạy transition.",
                    BlockingMessage: null);
            }

            if (appealCloseAt.HasValue && appealCloseAt.Value <= resultsPublishedAt.Value)
            {
                return new TransitionPlan(
                    IsSupported: true,
                    RuleCode: null,
                    NextStatusCode: null,
                    ThresholdUtc: appealCloseAt,
                    ShiftSeconds: 0,
                    Message: "Timeline runtime không hợp lệ: AppealCloseAt phải lớn hơn ResultsPublishedAt.",
                    BlockingMessage: null);
            }

            var hasAwardingAssets = hasPrizeRewards || hasPositiveMonetaryValue;
            var ruleCode = appealCloseAt.HasValue
                ? "R4_RESULTS_PUBLISHED_TO_APPEAL_OPEN"
                : (hasAwardingAssets
                    ? "R5A_RESULTS_PUBLISHED_TO_AWARDING_NO_APPEAL_WINDOW"
                    : "R5B_RESULTS_PUBLISHED_TO_CLOSED_NO_REWARDS_NO_APPEAL_WINDOW");
            var nextStatusCode = appealCloseAt.HasValue
                ? StatusAppealOpen
                : hasAwardingAssets
                    ? StatusAwarding
                    : StatusClosed;

            return new TransitionPlan(
                IsSupported: true,
                RuleCode: ruleCode,
                NextStatusCode: nextStatusCode,
                ThresholdUtc: null,
                ShiftSeconds: 0,
                Message: "RESULTS_PUBLISHED chuyển trạng thái ngay theo rule runtime hiện tại; không cần dịch mốc thời gian.",
                BlockingMessage: null);
        }

        if (status == StatusAppealOpen)
        {
            if (!resultsPublishedAt.HasValue || !appealCloseAt.HasValue || appealCloseAt.Value <= resultsPublishedAt.Value)
            {
                return new TransitionPlan(
                    IsSupported: true,
                    RuleCode: null,
                    NextStatusCode: null,
                    ThresholdUtc: appealCloseAt,
                    ShiftSeconds: 0,
                    Message: "APPEAL_OPEN yêu cầu ResultsPublishedAt/AppealCloseAt hợp lệ.",
                    BlockingMessage: null);
            }

            var shiftSeconds = CalculateShiftSeconds(nowUtc, appealCloseAt.Value);
            var blockingMessage = shiftSeconds > 0 && !appealReceptionDays.HasValue
                ? "Không thể cưỡng tiến APPEAL_OPEN vì AppealReceptionDays đang null; theo cấu hình demo chỉ được dịch ResultsPublishedAt/AppealCloseAt khi có AppealReceptionDays."
                : null;

            var hasAwardingAssets = hasPrizeRewards || hasPositiveMonetaryValue;
            var ruleCode = hasAwardingAssets
                ? "R6_APPEAL_OPEN_TO_AWARDING"
                : "R6B_APPEAL_OPEN_TO_CLOSED_NO_REWARDS";
            var nextStatusCode = hasAwardingAssets ? StatusAwarding : StatusClosed;

            return new TransitionPlan(
                IsSupported: true,
                RuleCode: ruleCode,
                NextStatusCode: nextStatusCode,
                ThresholdUtc: appealCloseAt,
                ShiftSeconds: shiftSeconds,
                Message: "Dịch mốc thời gian để now >= AppealCloseAt, sau đó chạy chu kỳ cập nhật trạng thái.",
                BlockingMessage: blockingMessage);
        }

        return new TransitionPlan(
            IsSupported: false,
            RuleCode: null,
            NextStatusCode: null,
            ThresholdUtc: null,
            ShiftSeconds: 0,
            Message: "Trạng thái hiện tại không thuộc nhóm auto-transition của UC-SYS-01 để demo chuyển tiếp.",
            BlockingMessage: null);
    }

    private static long CalculateShiftSeconds(DateTime nowUtc, DateTime thresholdUtc)
    {
        if (nowUtc >= thresholdUtc)
        {
            return 0;
        }

        return (long)Math.Ceiling((thresholdUtc - nowUtc).TotalSeconds);
    }

    private sealed record DemoCompetitionProjection
    {
        public Guid CompetitionId { get; init; }
        public string CompetitionCode { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public string StatusCode { get; init; } = string.Empty;
        public string MentorReviewStatusCode { get; init; } = string.Empty;
        public DateTime RegistrationOpenAt { get; init; }
        public DateTime RegistrationCloseAt { get; init; }
        public DateTime SubmissionOpenAt { get; init; }
        public DateTime SubmissionCloseAt { get; init; }
        public DateTime ExpectedResultsPublishedAt { get; init; }
        public DateTime? VotingOpenAt { get; init; }
        public DateTime? VotingCloseAt { get; init; }
        public DateTime? ResultsPublishedAt { get; init; }
        public DateTime? AppealCloseAt { get; init; }
        public int? AppealReceptionDays { get; init; }
        public bool HasPrizeRewards { get; init; }
        public bool HasPositiveMonetaryValue { get; init; }
    }

    private sealed record TransitionPlan(
        bool IsSupported,
        string? RuleCode,
        string? NextStatusCode,
        DateTime? ThresholdUtc,
        long ShiftSeconds,
        string Message,
        string? BlockingMessage);
}
