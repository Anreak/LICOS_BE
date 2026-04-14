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
        private readonly ILogger<PublishResultService> _logger;

        public PublishResultService(
            LicosDbContext context,
            IScoreFinalizationRepository scoreFinalizationRepository,
            ILogger<PublishResultService> logger)
        {
            _context = context;
            _scoreFinalizationRepository = scoreFinalizationRepository;
            _logger = logger;
        }
        public async Task PublishResultsAsync(Guid competitionId, Guid userId)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // 1. GET COMPETITION
                var competition = await _scoreFinalizationRepository.GetByIdAsync(competitionId);

                if (competition == null)
                    throw new Exception("Competition not found");

                if (competition.StatusCode == "RESULTS_PUBLISHED")
                {
                    _logger.LogInformation("Competition already published");
                    return;
                }

                // 2. CHECK AUTH
                if (competition.CreatedByUserId != userId)
                    throw new UnauthorizedAccessException("Access denied");

                if (competition.StatusCode != CompetitionStatusCode.Judging)
                    throw new InvalidOperationException("Competition must be in JUDGING before publishing results");

                // 3. GET OFFICIAL SCORES
                var scores = await _context.OfficialScores
                    .Where(x => x.CompetitionId == competitionId)
                    .ToListAsync();

                // A2 – NO PARTICIPANTS
                if (scores.Count == 0)
                    throw new Exception("No participants available for ranking");

                // 4. VALIDATE RANKING (safety)
                if (scores.Any(x => x.RankNumber == null))
                    throw new Exception("Ranking not calculated");

                var now = DateTime.UtcNow;

                // 6. UPDATE COMPETITION
                competition.PreviousStatusCode = competition.StatusCode;
                competition.StatusCode = CompetitionStatusCode.StatusResultsPublished;

                competition.ResultsPublishedAt = now;

                competition.UpdatedAt = now;

                // 5. PUBLISH RESULTS
                foreach (var score in scores)
                {
                    score.IsPublished = true;
                    score.PublishedAt = DateTime.UtcNow;
                    score.UpdatedAt = DateTime.UtcNow;
                    score.UpdatedByUserId = userId;
                }            

                _context.Competitions.Update(competition);
                _context.OfficialScores.UpdateRange(scores);


                // 7. SAVE
                await _context.SaveChangesAsync();

                // 8. SEND NOTIFICATION
                //await SendResultNotifications(competitionId);

                // 9. COMMIT
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // =========================
        // PUBLIC (User)
        // =========================    
        public async Task<PublicLeaderboardResponseDto> GetPublicLeaderboardAsync(Guid competitionId, string? search)
        {
            var competition = await _context.Competitions
                .FirstOrDefaultAsync(x => x.CompetitionId == competitionId);

            if (competition == null)
                throw new Exception("Competition not found");

            if (competition.ResultsPublishedAt == null)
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


            var leaderboard = await query
                .OrderBy(x => x.RankNumber)
                .Select(x => new OfficialLeaderboardDto
                {
                    RankNumber = x.RankNumber,
                    SubmissionId = x.SubmissionId,

                    Name = x.Submission.TeamId != null
                        ? x.Submission.Team.TeamName
                        : x.Submission.CreatedByUser.FullName,

                    FinalScore = x.FinalScore,
                    OrganizerNormalizedScore = x.OrganizerNormalizedScore,
                    LikeNormalizedScore = x.LikeNormalizedScore,
                    LikeCount = x.LikeCount
                })
                .ToListAsync();

            return new PublicLeaderboardResponseDto
            {
                CompetitionName = competition.Title,
                TotalParticipants = leaderboard.Count, 
                Leaderboard = leaderboard
            };
        }
    }
}
