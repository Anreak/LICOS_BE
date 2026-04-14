using DocumentFormat.OpenXml.InkML;
using licos_be.Constants;
using licos_be.DTOs.FinalizeCompetition;
using licos_be.DTOs.ScoreFinalize;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Models;
using licos_fe.DTOs.FinalizeCompetition;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Services
{
    public class FinalizeCompetitionService : IFinalizeCompetitionService
    {
      
        private readonly LicosDbContext _context;
        private readonly IFinalizeRepository _repo;
        private readonly ILogger<FinalizeCompetitionService> _logger;
        private readonly INotificationService _notificationService;

        public FinalizeCompetitionService(LicosDbContext context, IFinalizeRepository repo, ILogger<FinalizeCompetitionService> logger, INotificationService notificationService)
        {
            _context = context;
            _repo = repo;
            _logger = logger;
            _notificationService = notificationService;
        }

        public async Task<FinalizeReportDto> GetFinalizeCompetitionPreviewAsync(Guid competitionId, Guid userId)
        {
            var competition = await _repo.GetByIdAsync(competitionId);

            if (competition == null)
                throw new Exception("Competition not found");

            if (competition.CreatedByUserId != userId)
                throw new UnauthorizedAccessException("Access denied");

            var now = DateTime.UtcNow;

            // Timeline status
            var submissionClosed = now >= competition.SubmissionCloseAt;

            var votingClosed =
                !competition.VotingCloseAt.HasValue ||
                now >= competition.VotingCloseAt.Value;

            var resultsPublished = competition.ResultsPublishedAt.HasValue;

            //var appealClosed =
            //    !competition.AppealCloseAt.HasValue ||
            //    now >= competition.AppealCloseAt.Value;

            var awarded = !competition.AwardedAt.HasValue? false : true;

            //Data statistics 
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

            var gradedSubmissions = await _context.JudgeScoreSheets
                .Where(x => x.CompetitionId == competitionId && x.IsFinalized)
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

            var allGraded = totalSubmissions > 0 && gradedSubmissions == totalSubmissions;

            // =========================
            // BLOCKING RULES
            // =========================
            var reasons = new List<string>();

            if (!submissionClosed)
                reasons.Add("Thời gian nộp bài vẫn còn mở");

            if (!votingClosed)
                reasons.Add("Thời gian bình chọn vẫn đang diễn ra");

            if (totalSubmissions == 0)
                reasons.Add("Chưa có bài nộp nào");

            if (!allGraded)
                reasons.Add("Chưa chấm điểm tất cả bài nộp");

            if (!resultsPublished)
                reasons.Add("Kết quả chưa được công bố");

            //if (!competition.AppealCloseAt.HasValue)
            //{
            //    reasons.Add("Thiếu mốc thời gian kết thúc khiếu nại");
            //}
            //else if (competition.AppealCloseAt <= competition.ResultsPublishedAt)
            //{
            //    reasons.Add("Thời gian khiếu nại phải sau thời gian công bố kết quả");
            //}

            //if (!appealClosed)
            //    reasons.Add("Giai đoạn khiếu nại chưa kết thúc");

            if (!awarded)
                reasons.Add("Chưa trao giải");

            if (competition.StatusCode != CompetitionStatusCode.Awarding)
                reasons.Add("Cuộc thi chưa ở trạng thái trao giải (AWARDING)");

            var canFinalize = reasons.Count == 0;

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
                    ValidSubmissions = validSubmissions
                },

                Scoring = new ScoringSummaryDto
                {
                    GradedSubmissions = gradedSubmissions,
                    UngradedSubmissions = totalSubmissions - gradedSubmissions,
                    CompletionRate = totalSubmissions > 0
                        ? (double)gradedSubmissions / totalSubmissions * 100
                        : 0
                },

                Voting = new VotingSummaryDto
                {
                    TotalVotes = totalVotes,
                    UniqueVoters = uniqueVoters
                },

                Result = new ResultSummaryDto
                {
                    IsPublished = resultsPublished,
                    WinnerSubmissionId = null 
                },

                Finalization = new FinalizationStatusDto
                {
                    CanFinalize = canFinalize,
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

        public async Task<FinalizeCompetitionResultDto> FinalizeAsync(Guid competitionId, Guid userId)
        {
            var competition = await _repo.GetByIdAsync(competitionId);

            if (competition == null)
                throw new KeyNotFoundException("Competition not found.");

            if (competition.CreatedByUserId != userId)
                throw new UnauthorizedAccessException("Access denied.");

            if (competition.StatusCode == CompetitionStatusCode.Closed)
                throw new InvalidOperationException("Competition has already been finalized.");

            var preview = await GetFinalizeCompetitionPreviewAsync(competitionId, userId);

            if (!preview.Finalization.CanFinalize)
                throw new InvalidOperationException(
                    "Cannot finalize competition due to incomplete processes."
                );

            var now = DateTime.UtcNow;

            // =========================
            // FINALIZE
            // =========================
            competition.PreviousStatusCode = competition.StatusCode;
            competition.StatusCode = CompetitionStatusCode.Closed;
            competition.ClosedAt = now;
            competition.UpdatedAt = now;

            var participants = await _context.CompetitionParticipants
                .Where(x => x.CompetitionId == competitionId)
                .Select(x => x.UserId)
                .ToListAsync();

            var payloads = participants.Select(userId => (
                userId,
                new Dictionary<string, string>
                {
                    ["title"] = "Cuộc thi đã kết thúc",
                    ["message"] = $"Cuộc thi {competition.Title} đã chính thức kết thúc.",
                    ["CompetitionId"] = competitionId.ToString(),
                    ["CompetitionTitle"] = competition.Title,
                }
            )).ToList();

            // await _notificationService.NotifyBulkAsync(payloads, NotificationTypes.CompetitionClosed);
            _context.Competitions.Update(competition);
            await _repo.SaveChangesAsync();
            await _notificationService.NotifyBulkAsync(
                payloads,
                NotificationTypes.CompetitionClosed
            );
            return new FinalizeCompetitionResultDto
            {
                CompetitionId = competition.CompetitionId,
                StatusCode = competition.StatusCode,
                ClosedAt = now
            };
        }
    }
}