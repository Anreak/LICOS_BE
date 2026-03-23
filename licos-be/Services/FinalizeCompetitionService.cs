using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Constants;
using licos_be.Models;
using licos_be.DTOs.Leaderboard;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Services
{
    public class FinalizeCompetitionService : IFinalizeCompetitionService
    {
        private readonly LicosDbContext _context;
        private readonly IFinalizeRepository _finalizeRepository;
        private readonly ILogger<FinalizeCompetitionService> _logger;

        public FinalizeCompetitionService(
            LicosDbContext context,
            IFinalizeRepository finalizeRepository,
            ILogger<FinalizeCompetitionService> logger)
        {
            _context = context;
            _finalizeRepository = finalizeRepository;
            _logger = logger;
        }

        public async Task<object> GetFinalizePreview(Guid competitionId)
        {
            var competition = await _context.Competitions
                .FirstOrDefaultAsync(x => x.CompetitionId == competitionId);

            if (competition == null)
                throw new Exception("Competition not found");

            var submissions = await _context.Submissions
                .Where(x => x.CompetitionId == competitionId)
                .Include(x => x.Team)
                .Include(x => x.CompetitionParticipant)
                .ToListAsync();

            var totalSubmissions = submissions.Count;

            var gradedSubmissionIds = await _context.JudgeScoreSheets
                .Where(x => x.CompetitionId == competitionId && x.IsFinalized)
                .Select(x => x.SubmissionId)
                .Distinct()
                .ToListAsync();

            var gradedCount = gradedSubmissionIds.Count;
            var ungradedCount = totalSubmissions - gradedCount;

            var likeDict = await _context.SubmissionLikes
                .Where(x => x.CompetitionId == competitionId && x.IsActive)
                .GroupBy(x => x.SubmissionId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

            var judgeScoreLookup = await _context.JudgeScoreSheets
                .Where(x => x.CompetitionId == competitionId && x.IsFinalized)
                .GroupBy(x => x.SubmissionId)
                .Select(g => new
                {
                    SubmissionId = g.Key,
                    AvgScore = g.Average(x => x.NormalizedScore)
                })
                .ToDictionaryAsync(x => x.SubmissionId, x => x.AvgScore);

            var preview = submissions.Select(s =>
            {
                var judgeScore = judgeScoreLookup.GetValueOrDefault(s.SubmissionId, 0);
                var like = likeDict.GetValueOrDefault(s.SubmissionId, 0);

                string displayName;

                if (competition.ParticipationModeCode == "TEAM")
                {
                    displayName = s.Team != null ? s.Team.TeamName : "N/A";
                }
                else
                {
                    displayName = s.CompetitionParticipant?.User?.FullName ?? "N/A";
                }

                return new
                {
                    s.SubmissionId,
                    DisplayName = displayName,
                    JudgeScore = judgeScore,
                    LikeCount = like
                };
            });

            return new
            {
                Competition = new
                {
                    competition.Title,
                    competition.StatusCode,
                    competition.VotingCloseAt,
                    competition.OrganizerWeightPct,
                    competition.LikeWeightPct,
                    competition.ParticipationModeCode
                },
                Summary = new
                {
                    totalSubmissions,
                    gradedCount,
                    ungradedCount
                },
                Validation = new
                {
                    IsVotingClosed = competition.VotingCloseAt == null || DateTime.UtcNow >= competition.VotingCloseAt,
                    HasSubmissions = totalSubmissions > 0,
                    AllGraded = ungradedCount == 0
                },
                Preview = preview
            };
        }

        public async Task FinalizeCompetitionAsync(Guid competitionId, Guid userId)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // 1. GET COMPETITION
                var competition = await _finalizeRepository.GetByIdAsync(competitionId);

                if (competition == null)
                    throw new Exception("Competition not found");

                // 2. AUTHORIZATION
                if (competition.CreatedByUserId != userId)
                    throw new UnauthorizedAccessException("Access denied");


                // 3. VALIDATE VOTING TIME
                var now = DateTime.UtcNow;

                if (competition.VotingCloseAt.HasValue && now < competition.VotingCloseAt)
                {
                    throw new Exception("Voting has not ended");
                }

                // 4. GET SUBMISSIONS
                var submissions = await _context.Submissions
                    .Where(x => x.CompetitionId == competitionId)
                    .ToListAsync();

                if (!submissions.Any())
                    throw new Exception("No submissions found");

                // 5. CHECK ALL GRADED
                var ungraded = submissions.Where(s =>
                    !_context.JudgeScoreSheets
                        .Any(js => js.SubmissionId == s.SubmissionId && js.IsFinalized)
                );

                if (ungraded.Any())
                    throw new Exception($"{ungraded.Count()} submissions are not graded");

                // 6. LOAD JUDGE SCORES (AVG)
                var judgeScoreLookup = await _context.JudgeScoreSheets
                    .Where(js => js.CompetitionId == competitionId && js.IsFinalized)
                    .GroupBy(js => js.SubmissionId)
                    .Select(g => new
                    {
                        SubmissionId = g.Key,
                        AvgScore = g.Average(x => x.NormalizedScore)
                    })
                    .ToDictionaryAsync(x => x.SubmissionId, x => x.AvgScore);

                // 7. LOAD LIKES (ACTIVE ONLY)
                var likeDict = await _context.SubmissionLikes
                    .Where(l => l.CompetitionId == competitionId && l.IsActive)
                    .GroupBy(l => l.SubmissionId)
                    .Select(g => new
                    {
                        SubmissionId = g.Key,
                        Count = g.Count()
                    })
                    .ToDictionaryAsync(x => x.SubmissionId, x => x.Count);

                var maxLike = likeDict.Any() ? likeDict.Values.Max() : 0;

                // 8. GET / CREATE OFFICIAL SCORES
                var scores = await _context.OfficialScores
                    .Where(x => x.CompetitionId == competitionId)
                    .ToListAsync();

                if (!scores.Any())
                {
                    var submissionsWithVersion = await _context.Submissions
                        .Where(s => s.CompetitionId == competitionId)
                        .Select(s => new
                        {
                            s.SubmissionId,
                            LatestVersionId = _context.SubmissionVersions
                                .Where(v => v.SubmissionId == s.SubmissionId)
                                .OrderByDescending(v => v.CreatedAt)
                                .Select(v => v.SubmissionVersionId)
                                .FirstOrDefault()
                        })
                        .ToListAsync();

                    scores = submissionsWithVersion.Select(s =>
                    {
                        if (s.LatestVersionId == Guid.Empty)
                            throw new Exception($"Submission {s.SubmissionId} has no version");

                        return new OfficialScore
                        {
                            OfficialScoreId = Guid.NewGuid(),
                            CompetitionId = competitionId,
                            SubmissionId = s.SubmissionId,

                            ScoredVersionId = s.LatestVersionId,

                            OrganizerRawScore = 0,
                            OrganizerNormalizedScore = judgeScoreLookup
                                .GetValueOrDefault(s.SubmissionId, 0),

                            LikeCount = 0,
                            LikeNormalizedScore = 0,
                            FinalScore = 0,

                            RankNumber = null,
                            IsPublished = false,

                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow,

                            UpdatedByUserId = userId
                        };
                    }).ToList();

                    await _context.OfficialScores.AddRangeAsync(scores);
                }
                else
                {
                    foreach (var score in scores)
                    {
                        score.OrganizerNormalizedScore = judgeScoreLookup
                            .GetValueOrDefault(score.SubmissionId, 0);

                        score.UpdatedAt = DateTime.UtcNow;
                        score.UpdatedByUserId = userId;
                    }
                }

                // 9. CALCULATE FINAL SCORE
                foreach (var score in scores)
                {
                    var likeCount = likeDict.GetValueOrDefault(score.SubmissionId, 0);

                    score.LikeCount = likeCount;

                    score.LikeNormalizedScore = maxLike == 0
                        ? 0
                        : (decimal)likeCount / maxLike * 100;

                    score.FinalScore =
                        (score.OrganizerNormalizedScore * competition.OrganizerWeightPct / 100)
                        + (score.LikeNormalizedScore * competition.LikeWeightPct / 100);

                    score.FinalizedAt = DateTime.UtcNow;
                    score.FinalizedByUserId = userId;
                }


                // 10. RANKING
                var ranked = scores
                    .OrderByDescending(x => x.FinalScore)
                    .ThenByDescending(x => x.OrganizerNormalizedScore)
                    .ThenByDescending(x => x.LikeCount)
                    .ToList();

                int rank = 1;

                for (int i = 0; i < ranked.Count; i++)
                {
                    if (i > 0 && ranked[i].FinalScore < ranked[i - 1].FinalScore)
                        rank = i + 1;

                    ranked[i].RankNumber = rank;
                }

                // 11. UPDATE DB

                competition.StatusCode = CompetitionStatusCode.Finalized;
                competition.StatusCode = CompetitionStatusCode.Finalized;
                competition.UpdatedAt = DateTime.UtcNow;

                _context.Competitions.Update(competition);

                // 12. SAVE
                var affected = await _context.SaveChangesAsync();


                // 13. COMMIT
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        //public async Task<List<LeaderboardDto>> GetLeaderboardPreview(Guid competitionId)
        //{

        //    var leaderboard = await _context.OfficialScores
        //        .Where(x => x.CompetitionId == competitionId)
        //        .OrderBy(x => x.RankNumber)
        //        .Select(x => new LeaderboardDto
        //        {
        //            RankNumber = x.RankNumber,
        //            SubmissionId = x.SubmissionId,

        //            Name = x.Submission.TeamId != null
        //                ? x.Submission.Team.TeamName
        //                : x.Submission.CreatedByUser.FullName,

        //            //JudgeAvg = x.Submission.JudgeScoreSheets
        //            //    .Where(js => js.IsFinalized)
        //            //    .Select(js => (decimal?)js.NormalizedScore)
        //            //    .Average() ?? 0,

        //            FinalScore = x.FinalScore,
        //            OrganizerNormalizedScore = x.OrganizerNormalizedScore,
        //            LikeNormalizedScore = x.LikeNormalizedScore,
        //            IsPublished = x.IsPublished
        //        })
        //        .ToListAsync();

        //    return leaderboard;
        //}
        public async Task<List<LeaderboardDto>> GetLeaderboardPreview(Guid competitionId, string? search)
        {
            var query = _context.OfficialScores
                .Where(x => x.CompetitionId == competitionId)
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
                .Select(x => new LeaderboardDto
                {
                    RankNumber = x.RankNumber,
                    SubmissionId = x.SubmissionId,

                    Name = x.Submission.TeamId != null
                        ? x.Submission.Team.TeamName
                        : x.Submission.CreatedByUser.FullName,

                    //JudgeAvg = x.Submission.JudgeScoreSheets
                    //    .Where(js => js.IsFinalized)
                    //    .Select(js => (decimal?)js.NormalizedScore)
                    //    .Average() ?? 0,

                    FinalScore = x.FinalScore,
                    OrganizerNormalizedScore = x.OrganizerNormalizedScore,
                    LikeNormalizedScore = x.LikeNormalizedScore,
                    IsPublished = x.IsPublished
                })
                .ToListAsync();

            return leaderboard;
        }

        public async Task PublishResultsAsync(Guid competitionId, Guid userId)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // 1. GET COMPETITION
                var competition = await _finalizeRepository.GetByIdAsync(competitionId);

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

                // 3. CHECK STATUS (PHẢI FINALIZED)
                if (competition.StatusCode != CompetitionStatusCode.Finalized)
                    throw new Exception("Competition must be finalized before publishing");

                // 4. GET OFFICIAL SCORES
                var scores = await _context.OfficialScores
                    .Where(x => x.CompetitionId == competitionId)
                    .ToListAsync();

                // A2 – NO PARTICIPANTS
                if (!scores.Any())
                    throw new Exception("No participants available for ranking");

                // 5. VALIDATE RANKING (safety)
                if (scores.Any(x => x.RankNumber == null))
                    throw new Exception("Ranking not calculated");

                // 6. PUBLISH RESULTS
                foreach (var score in scores)
                {
                    score.IsPublished = true;
                    score.PublishedAt = DateTime.UtcNow;
                    score.UpdatedAt = DateTime.UtcNow;
                    score.UpdatedByUserId = userId;
                }

                // 7. UPDATE COMPETITION
                competition.PreviousStatusCode = competition.StatusCode;
                competition.StatusCode = "RESULTS_PUBLISHED";

                competition.ResultsPublishedAt = DateTime.UtcNow;
                competition.UpdatedAt = DateTime.UtcNow;

                _context.Competitions.Update(competition);

                // 8. SAVE
                await _context.SaveChangesAsync();

                // 9. SEND NOTIFICATION
                //await SendResultNotifications(competitionId);

                // 10. COMMIT
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                _logger.LogError(ex,
                    "Error while publishing results for competition {CompetitionId}",
                    competitionId);

                throw;
            }
        }

        public async Task<List<OfficialLeaderboardDto>> GetPublicLeaderboardAsync(Guid competitionId, string? search)
        {
            var competition = await _context.Competitions
                .FirstOrDefaultAsync(x => x.CompetitionId == competitionId);

            if (competition == null)
                throw new Exception("Competition not found");

            if (competition.ResultsPublishedAt == null)
                return new List<OfficialLeaderboardDto>();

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

            return leaderboard;
        }

       
    }
}