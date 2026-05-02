
using licos_be.Constants;
using licos_be.DTOs.FinalizeCompetition;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_fe.DTOs.FinalizeCompetition;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace licos_be.Services
{
    public class FinalizeCompetitionService : IFinalizeCompetitionService
    {
        private readonly LicosDbContext _context;
        private readonly IFinalizeRepository _repo;
        private readonly ILogger<FinalizeCompetitionService> _logger;
        private readonly INotificationService _notificationService;
        private readonly IPrizeService _prizeService;
        private readonly ICertificateService _certificateService;

        public FinalizeCompetitionService(
            LicosDbContext context,
            IFinalizeRepository repo,
            ILogger<FinalizeCompetitionService> logger,
            INotificationService notificationService,             
            IPrizeService prizeService,
            ICertificateService certificateService)
        {
            _context = context;
            _repo = repo;
            _logger = logger;
            _notificationService = notificationService;
            _prizeService = prizeService;
            _certificateService = certificateService;
        }

        // =========================
        // PREVIEW 
        // =========================
        public async Task<FinalizeReportDto> GetFinalizeCompetitionPreviewAsync(Guid competitionId, Guid userId)
        {
            var competition = await _context.Competitions
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.CompetitionId == competitionId);

            if (competition == null)
                throw new Exception("Không tìm thấy cuộc thi.");

            if (competition.CreatedByUserId != userId)
                throw new UnauthorizedAccessException("Không có quyền truy cập.");

            var reasons = await ValidateFinalizeRulesAsync(competitionId, competition);

            var totalParticipants = await _context.CompetitionParticipants
                .CountAsync(x => x.CompetitionId == competitionId);

            var totalSubmissions = await _context.Submissions
                .CountAsync(x => x.CompetitionId == competitionId);

            var validSubmissions = await _context.Submissions
                .CountAsync(x =>
                    x.CompetitionId == competitionId &&
                    x.WithdrawnAt == null &&
                    x.DisqualifiedReason == null
                );

            var gradedSubmissions = await _context.OfficialScores
                .Where(x => x.CompetitionId == competitionId)
                .Select(x => x.SubmissionId)
                .Distinct()
                .CountAsync();

            var totalVotes = await _context.SubmissionLikes
                .CountAsync(x => x.CompetitionId == competitionId);

            var uniqueVoters = await _context.SubmissionLikes
                .Where(x => x.CompetitionId == competitionId)
                .Select(x => x.LikedByUserId)
                .Distinct()
                .CountAsync();

            var completionRate = totalSubmissions > 0
                ? (double)gradedSubmissions / validSubmissions * 100
                : 0;

            var withdrawnSubmissions = await _context.Submissions
                .CountAsync(x =>
                    x.CompetitionId == competitionId &&
                    x.WithdrawnAt != null
                );

            var disqualifiedSubmissions = await _context.Submissions
                .CountAsync(x =>
                    x.CompetitionId == competitionId &&
                    x.DisqualifiedReason != null
                );
            // =========================
            // RETURN FULL DATA
            // =========================
            return new FinalizeReportDto
            {
                Competition = new CompetitionSummaryDto
                {
                    Title = competition.Title,
                    StatusCode = competition.StatusCode,
                    EvaluationModeCode = competition.EvaluationModeCode,
                    ParticipationModeCode = competition.ParticipationModeCode
                },

                Participation = new ParticipationSummaryDto
                {
                    TotalParticipants = totalParticipants,
                    ParticipationRate = totalParticipants > 0
                        ? (double)totalSubmissions / totalParticipants * 100
                        : 0
                },

                Submission = new SubmissionSummaryDto
                {
                    TotalSubmissions = totalSubmissions,
                    ValidSubmissions = validSubmissions,
                    WithdrawnSubmissions = withdrawnSubmissions,
                    DisqualifiedSubmissions = disqualifiedSubmissions
                },

                Scoring = new ScoringSummaryDto
                {
                    GradedSubmissions = gradedSubmissions,
                    UngradedSubmissions = validSubmissions - gradedSubmissions,
                    CompletionRate = completionRate
                },

                Voting = new VotingSummaryDto
                {
                    TotalVotes = totalVotes,
                    UniqueVoters = uniqueVoters
                },

                Result = new ResultSummaryDto
                {
                    IsPublished = IsResultsPublishedByLifecycle(competition.StatusCode),
                    WinnerSubmissionId = null
                },

                Finalization = new FinalizationStatusDto
                {
                    CanFinalize = reasons.Count == 0,
                    BlockingReasons = reasons
                },

                Timeline = new FinalizeTimelineDto
                {
                    SubmissionCloseAt = competition.SubmissionCloseAt,
                    VotingCloseAt = competition.VotingCloseAt,
                    ResultsPublishedAt = competition.ResultsPublishedAt,
                    AppealCloseAt = competition.AppealCloseAt,
                    AwardedAt = competition.AwardedAt
                }
            };
        }

        // =========================
        // FINALIZE COMPETITION
        // =========================
        public async Task<FinalizeCompetitionResultDto> FinalizeAsync(Guid competitionId, Guid userId)
        {
            var competition = await _repo.GetByIdAsync(competitionId);

            if (competition == null)
                throw new KeyNotFoundException("Không tìm thấy cuộc thi.");

            if (competition.CreatedByUserId != userId)
                throw new UnauthorizedAccessException("Không có quyền truy cập.");

            if (competition.StatusCode == CompetitionStatusCode.Closed)
                throw new InvalidOperationException("Cuộc thi đã được hoàn tất.");

            // Validate: chỉ block các điều kiện cứng, không block AWARDING
            var reasons = await ValidateFinalizeRulesAsync(competitionId, competition);
            if (reasons.Any())
            {
                _logger.LogError(
                    "Finalize blocked for competition {CompetitionId}: {Reasons}",
                    competitionId,
                    string.Join(", ", reasons));

                throw new InvalidOperationException(
                    $"Cannot finalize:\n- {string.Join("\n- ", reasons)}");
            }

            var now = DateTime.UtcNow;

            await using var transaction = await _repo.BeginTransactionAsync();
            try
            {
                // Nếu Worker chưa kịp chuyển sang AWARDING, mình tự xử lý
                if (competition.StatusCode != CompetitionStatusCode.Awarding)
                {
                    _logger.LogInformation(
                        "Buộc chuyển sang chế độ AWARDING cho cuộc thi {CompetitionId}", competitionId);

                    await _context.Competitions
                        .Where(x => x.CompetitionId == competitionId)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(x => x.PreviousStatusCode, x => x.StatusCode)
                            .SetProperty(x => x.StatusCode, _ => CompetitionStatusCode.Awarding)
                            .SetProperty(x => x.UpdatedAt, _ => now));
                }

                // Chạy awarding nếu chưa có (idempotent guard)
                if (!competition.AwardedAt.HasValue)
                {
                    _logger.LogInformation(
                        "Đang thực hiện quy trình trao giải cho cuộc thi {CompetitionId}", competitionId);

                    await _prizeService.AwardPrizesAsync(competitionId);
                    await _certificateService.GenerateBatchAsync(competitionId);

                    await _context.Competitions
                        .Where(x => x.CompetitionId == competitionId)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(x => x.AwardedAt, _ => now)
                            .SetProperty(x => x.UpdatedAt, _ => now));
                }

                // Anti-race: chỉ update nếu chưa CLOSED
                var affectedRows = await _repo.FinalizeCompetitionAsync(competitionId, userId, now);

                if (affectedRows == 0)
                    throw new InvalidOperationException("Trạng thái cuộc thi đã thay đổi. Vui lòng làm mới trang.");

                _context.AuditLogs.Add(new AuditLog
                {
                    AuditLogId = Guid.NewGuid(),
                    ActorUserId = userId,
                    ActionCode = "COMPETITION_FINALIZED",
                    EntityTypeCode = "Competition",
                    EntityId = competitionId,
                    CompetitionId = competitionId,
                    CorrelationId = Guid.NewGuid(),
                    DetailsJson = JsonSerializer.Serialize(new
                    {
                        From = competition.StatusCode,
                        To = CompetitionStatusCode.Closed,
                        At = now
                    }),
                    OccurredAt = now
                });

                await _repo.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            try
            {
                var participants = await _context.CompetitionParticipants
                    .Where(x => x.CompetitionId == competitionId)
                    .Select(x => x.UserId)
                    .ToListAsync();

                var payloads = participants.Select(u => (
                    u,
                    new Dictionary<string, string>
                    {
                        ["title"] = "Cuộc thi đã kết thúc",
                        ["message"] = $"Cuộc thi {competition.Title} đã kết thúc",
                        ["CompetitionId"] = competitionId.ToString()
                    }
                )).ToList();

                await _notificationService.NotifyBulkAsync(payloads, NotificationTypes.CompetitionClosed);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Failed to send completion notifications for competition {CompetitionId}", competitionId);
            }

            return new FinalizeCompetitionResultDto
            {
                CompetitionId = competitionId,
                StatusCode = CompetitionStatusCode.Closed,
                ClosedAt = now
            };
        }

        // =========================
        // SHARED VALIDATION
        // =========================
        protected virtual async Task<List<string>> ValidateFinalizeRulesAsync(Guid competitionId, Competition competition)
        {
            var now = DateTime.UtcNow;
            var reasons = new List<string>();

            var mode = competition.EvaluationModeCode;

            var submissionClosed = now >= competition.SubmissionCloseAt;

            var hasVoting = competition.VotingCloseAt.HasValue;
            var votingClosed = hasVoting && now >= competition.VotingCloseAt.Value;

            var resultsPublished = IsResultsPublishedByLifecycle(competition.StatusCode);

            var totalSubmissions = await _context.Submissions
                .CountAsync(x => x.CompetitionId == competitionId);

            var validSubmissions = await _context.Submissions
                .CountAsync(x =>
                    x.CompetitionId == competitionId &&
                    x.WithdrawnAt == null &&
                    x.DisqualifiedReason == null
                );

            var gradedSubmissions = await _context.JudgeScoreSheets
                .Where(x => x.CompetitionId == competitionId && x.IsFinalized)
                .Select(x => x.SubmissionId)
                .Distinct()
                .CountAsync();

            var alreadyAwarded = competition.AwardedAt.HasValue;

            var allGraded =
                alreadyAwarded ||
                validSubmissions == 0 ||
                gradedSubmissions == validSubmissions;

            // RULES CHUNG
            if (!submissionClosed)
                reasons.Add("Submission vẫn còn mở");

            if (!resultsPublished)
            {
                reasons.Add("Kết quả chưa được công bố");
            }
            else
            {
                if (competition.ResultsPublishedAt.HasValue &&
                    now < competition.ResultsPublishedAt.Value)
                {
                    reasons.Add("Chưa đến thời điểm công bố kết quả");
                }
            }
            // RULES THEO MODE
            var needVoting = mode == "LIKE_ONLY" || mode == "WEIGHTED";
            var needGrading = mode == "ORGANIZER_ONLY" || mode == "WEIGHTED";

            // ===== VOTING =====
            if (needVoting)
            {
                if (!competition.VotingCloseAt.HasValue)
                {
                    reasons.Add("Chưa thiết lập thời gian đóng bình chọn");
                }
                else if (now < competition.VotingCloseAt.Value)
                {
                    reasons.Add("Voting vẫn còn mở");
                }
            }

            if (needGrading && !allGraded)
            {
                reasons.Add($"Chấm điểm chưa hoàn tất ({gradedSubmissions}/{validSubmissions} bài đã được chấm)");
            }

            var canAutoMoveToAwarding =
                resultsPublished &&
                (!competition.AppealCloseAt.HasValue || now >= competition.AppealCloseAt.Value);

            if (!canAutoMoveToAwarding)
            {
                _logger.LogWarning(
                    "⚠️ Buộc hoàn tất trước khi đóng khiếu nại. CompetitionId={CompetitionId}",
                    competitionId
                );
            }

            return reasons;
        }

        private static bool IsResultsPublishedByLifecycle(string? statusCode)
        {
            return string.Equals(statusCode, CompetitionStatusCode.StatusResultsPublished, StringComparison.OrdinalIgnoreCase)
                   || string.Equals(statusCode, "APPEAL_OPEN", StringComparison.OrdinalIgnoreCase)
                   || string.Equals(statusCode, CompetitionStatusCode.Awarding, StringComparison.OrdinalIgnoreCase)
                   || string.Equals(statusCode, "AWARDED", StringComparison.OrdinalIgnoreCase)
                   || string.Equals(statusCode, CompetitionStatusCode.Closed, StringComparison.OrdinalIgnoreCase);
        }
    }
}
