using DocumentFormat.OpenXml.Spreadsheet;
using licos_be.Constants;
using licos_be.DTOs.Leaderboard;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Services
{
    public class PublishResultService : IPublishResultService
    {
        private readonly LicosDbContext _context;
        private readonly IScoreFinalizationRepository _scoreFinalizationRepository;
        private readonly INotificationService _notificationService;
        private readonly ILogger<PublishResultService> _logger;

        public PublishResultService(
            LicosDbContext context,
            IScoreFinalizationRepository scoreFinalizationRepository,
            INotificationService notificationService,
            ILogger<PublishResultService> logger)
        {
            _context = context;
            _scoreFinalizationRepository = scoreFinalizationRepository;
            _notificationService = notificationService;
            _logger = logger;
        }

        public async Task PublishResultsAsync(Guid competitionId, Guid userId)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            var competition = await _scoreFinalizationRepository.GetByIdAsync(competitionId);

            if (competition == null)
                throw new Exception("Không tìm thấy cuộc thi");

            if (competition.CreatedByUserId != userId)
                throw new UnauthorizedAccessException("Không có quyền truy cập");

            if (competition.StatusCode != CompetitionStatusCode.Judging)
                throw new InvalidOperationException("Cuộc thi phải ở trạng thái ĐANG CHẤM ĐIỂM");

            var scores = await _context.OfficialScores
                .Where(x => x.CompetitionId == competitionId)
                .ToListAsync();

            if (scores.Count == 0)
                throw new Exception("Không có điểm số");

            if (scores.Any(x => x.RankNumber == null))
                throw new Exception("Xếp hạng chưa sẵn sàng");

            var now = DateTime.UtcNow;

            var affected = await _context.Competitions
                .Where(x => x.CompetitionId == competitionId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.PreviousStatusCode, x => x.StatusCode)
                    .SetProperty(x => x.StatusCode, _ => CompetitionStatusCode.StatusResultsPublished)
                    .SetProperty(x => x.ResultsPublishedAt, _ => now)
                    .SetProperty(
                        x => x.AppealCloseAt,
                        x => x.AppealReceptionDays.HasValue
                            ? now.AddDays(x.AppealReceptionDays.Value)
                            : (DateTime?)null)
                    .SetProperty(x => x.UpdatedAt, _ => now)
                    .SetProperty(x => x.UpdatedByUserId, _ => userId)
                );

            if (affected == 0)
                throw new Exception("Cập nhật thất bại");

            foreach (var score in scores)
            {
                score.IsPublished = true;
                score.PublishedAt = now;
                score.UpdatedAt = now;
                score.UpdatedByUserId = userId;
            }

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            try
            {
                var submissions = await _context.Submissions
                    .Where(x => x.CompetitionId == competitionId)
                    .Include(x => x.CreatedByUser)
                    .Include(x => x.Team)
                        .ThenInclude(t => t.TeamMembers.Where(tm => tm.State))
                            .ThenInclude(tm => tm.User)
                    .ToListAsync();

                var payloads = new List<(Guid userId, Dictionary<string, string> data)>();

                foreach (var submission in submissions)
                {
                    var receivers = submission.TeamId.HasValue
                        ? submission.Team?.TeamMembers
                            .Where(x => x.State)
                            .Select(x => x.User)
                            .Where(x => x != null)
                            .Cast<User>()
                            .ToList()
                        : submission.CreatedByUser != null
                            ? new List<User> { submission.CreatedByUser }
                            : new List<User>();

                    foreach (var receiver in receivers
                        .GroupBy(x => x.UserId)
                        .Select(x => x.First()))
                    {
                        payloads.Add((
                            receiver.UserId,
                            new Dictionary<string, string>
                            {
                                ["UserName"] = receiver.FullName ?? "Người dùng",
                                ["CompetitionName"] = competition.Title,
                                ["CompetitionId"] = competitionId.ToString(),
                                ["title"] = "Kết quả cuộc thi đã được công bố",
                                ["message"] = $"Kết quả cuộc thi {competition.Title} đã được công bố."
                            }
                        ));
                    }
                }

                if (payloads.Count > 0)
                {
                    await _notificationService.NotifyBulkAsync(payloads, NotificationTypes.CompetitionResult);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Failed to send publish-result notifications for competition {CompetitionId}", competitionId);
            }
        }       
        // =========================
        // PUBLIC (User)
        // =========================    
        public async Task<PublicLeaderboardResponseDto> GetPublicLeaderboardAsync(Guid competitionId,string? search, int page = 1, int pageSize = 10)
        {
            var competition = await _context.Competitions
                .FirstOrDefaultAsync(x => x.CompetitionId == competitionId);

            if (competition == null)
                throw new Exception("Không tìm thấy cuộc thi");

            if (!IsResultsVisibleForPublic(competition.StatusCode))
                return new PublicLeaderboardResponseDto
                {
                    CompetitionName = competition.Title,
                    TotalParticipants = 0,
                    Leaderboard = new List<OfficialLeaderboardDto>()
                };

            var query = _context.OfficialScores
                .Where(x => x.CompetitionId == competitionId && x.IsPublished)
                .Include(x => x.Submission)
                    .ThenInclude(s => s.Team)
                .Include(x => x.Submission)
                    .ThenInclude(s => s.CreatedByUser)
                .Include(x => x.Submission)
                    .ThenInclude(s => s.Competition)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    (x.Submission.TeamId != null &&
                     EF.Functions.Like(x.Submission.Team.TeamName, $"%{search}%"))
                    ||
                    (x.Submission.TeamId == null &&
                     EF.Functions.Like(x.Submission.CreatedByUser.FullName, $"%{search}%"))
                );
            }
            var totalCount = await query.CountAsync();

            var leaderboard = await query
                 .OrderBy(x => x.RankNumber ?? int.MaxValue)
                 .Skip((page - 1) * pageSize)
                 .Take(pageSize)
                 .Select(x => new OfficialLeaderboardDto
                 {
                     RankNumber = x.RankNumber,
                     SubmissionId = x.SubmissionId,

                     Name = competition.ParticipationModeCode == "TEAM"
                         ? x.Submission.Team.TeamName
                         : x.Submission.CreatedByUser.FullName,

                     FinalScore = x.FinalScore,
                     OrganizerNormalizedScore = x.OrganizerNormalizedScore,
                     LikeNormalizedScore = x.LikeNormalizedScore,
                     LikeCount = x.LikeCount,
                     EvaluationModeCode = x.Submission.Competition.EvaluationModeCode
                 })
                 .ToListAsync();

            return new PublicLeaderboardResponseDto
            {
                CompetitionName = competition.Title,
                TotalParticipants = totalCount,
                ParticipationModeCode = competition.ParticipationModeCode,
                Leaderboard = leaderboard,
                Page = page,
                PageSize = pageSize,
                HasMore = (page * pageSize) < totalCount
            };
        }

        private static bool IsResultsVisibleForPublic(string? statusCode)
        {
            return string.Equals(statusCode, CompetitionStatusCode.StatusResultsPublished, StringComparison.OrdinalIgnoreCase)
                   || string.Equals(statusCode, "APPEAL_OPEN", StringComparison.OrdinalIgnoreCase)
                   || string.Equals(statusCode, CompetitionStatusCode.Awarding, StringComparison.OrdinalIgnoreCase)
                   || string.Equals(statusCode, "AWARDED", StringComparison.OrdinalIgnoreCase)
                   || string.Equals(statusCode, CompetitionStatusCode.Closed, StringComparison.OrdinalIgnoreCase);
        }
    }
}
