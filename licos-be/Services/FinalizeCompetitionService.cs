using licos_be.Constants;
using licos_be.DTOs.Finalize;
using licos_be.DTOs.Leaderboard;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Models;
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

        // =========================
        // PREVIEW (Organizer)
        // =========================
        public async Task<FinalizePreviewDto> GetFinalizePreviewAsync(Guid competitionId)
        {
            // 1. GET COMPETITION
            var competition = await _context.Competitions
                .FirstOrDefaultAsync(x => x.CompetitionId == competitionId);

            if (competition == null)
                throw new Exception("Competition not found");

            // 2. GET SUBMISSIONS
            var submissions = await _context.Submissions
                .Where(x => x.CompetitionId == competitionId)
                .Include(x => x.Team)
                .Include(x => x.CompetitionParticipant)
                    .ThenInclude(cp => cp.User)
                .ToListAsync();

            var totalSubmissions = submissions.Count;

            // 3. GRADED
            var gradedSubmissionIds = await _context.JudgeScoreSheets
                .Where(x => x.CompetitionId == competitionId && x.IsFinalized)
                .Select(x => x.SubmissionId)
                .Distinct()
                .ToListAsync();

            var gradedCount = gradedSubmissionIds.Count;
            var ungradedCount = totalSubmissions - gradedCount;

            // 4. LIKE
            var likeDict = await _context.SubmissionLikes
                .Where(x => x.CompetitionId == competitionId && x.IsActive)
                .GroupBy(x => x.SubmissionId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

            // 5. JUDGE SCORE
            var judgeScoreLookup = await _context.JudgeScoreSheets
                .Where(x => x.CompetitionId == competitionId && x.IsFinalized)
                .GroupBy(x => x.SubmissionId)
                .Select(g => new
                {
                    SubmissionId = g.Key,
                    AvgScore = g.Average(x => x.NormalizedScore)
                })
                .ToDictionaryAsync(x => x.SubmissionId, x => x.AvgScore);

            // 6. BUILD PREVIEW LIST
            var previewList = submissions.Select(s =>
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

                return new SubmissionPreviewDto
                {
                    SubmissionId = s.SubmissionId,
                    DisplayName = displayName,
                    JudgeScore = judgeScore,
                    LikeCount = like
                };
            }).ToList();

            // 7. VALIDATION
            var isVotingClosed = competition.VotingCloseAt == null || DateTime.UtcNow >= competition.VotingCloseAt;
            var hasSubmissions = totalSubmissions > 0;
            var allGraded = ungradedCount == 0;

            // 8. RETURN DTO
            return new FinalizePreviewDto
            {
                Competition = new CompetitionDto
                {
                    Title = competition.Title,
                    StatusCode = competition.StatusCode,
                    VotingCloseAt = competition.VotingCloseAt,
                    OrganizerWeightPct = competition.OrganizerWeightPct,
                    LikeWeightPct = competition.LikeWeightPct,
                    ParticipationModeCode = competition.ParticipationModeCode
                },

                Summary = new SummaryDto
                {
                    TotalSubmissions = totalSubmissions,
                    GradedCount = gradedCount,
                    UngradedCount = ungradedCount
                },

                Validation = new ValidationDto
                {
                    IsVotingClosed = isVotingClosed,
                    HasSubmissions = hasSubmissions,
                    AllGraded = allGraded
                },

                Preview = previewList
            };
        }

        public async Task<List<LeaderboardDto>> GetLeaderboardPreviewAsync(Guid competitionId, string? search)
        {
            var query = _context.OfficialScores
                .Where(x => x.CompetitionId == competitionId)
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
                    IsPublished = x.IsPublished,
                    OrganizerWeightPct = x.Submission.Competition.OrganizerWeightPct,
                    LikeWeightPct = x.Submission.Competition.LikeWeightPct
                })
                .ToListAsync();

            return leaderboard;
        }

        // =========================
        // FINALIZE FLOW
        // =========================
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

                // 3. VALIDATE MODE
                ValidateEvaluationMode(competition);

                // 4. VALIDATE VOTING TIME
                var now = DateTime.UtcNow;
                if (competition.VotingCloseAt.HasValue && now < competition.VotingCloseAt)
                    throw new Exception("Voting has not ended");

                // 5. GET SUBMISSIONS
                var submissions = await _context.Submissions
                    .Where(x => x.CompetitionId == competitionId)
                    .ToListAsync();

                if (submissions.Count == 0)
                    throw new Exception("No submissions found");

                // 6. CHECK ALL GRADED (FIX N+1)
                var gradedSubmissionIds = await _context.JudgeScoreSheets
                    .Where(js => js.CompetitionId == competitionId && js.IsFinalized)
                    .Select(js => js.SubmissionId)
                    .Distinct()
                    .ToListAsync();

                var ungraded = submissions
                    .Where(s => !gradedSubmissionIds.Contains(s.SubmissionId))
                    .ToList();

                if (ungraded.Count > 0)
                    throw new Exception($"{ungraded.Count} submissions are not graded");

                // 7. LOAD JUDGE SCORES (RAW + NORMALIZED)
                var judgeScoreLookup = await _context.JudgeScoreSheets
                    .Where(js => js.CompetitionId == competitionId && js.IsFinalized)
                    .GroupBy(js => js.SubmissionId)
                    .Select(g => new
                    {
                        SubmissionId = g.Key,
                        AvgRaw = g.Average(x => x.RawTotalScore),
                        AvgScore = g.Average(x => x.NormalizedScore)
                    })
                    .ToDictionaryAsync(x => x.SubmissionId);

                // 8. LOAD LIKES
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

                // 9. LOAD LATEST VERSION (FIX N+1)
                var latestVersions = await _context.SubmissionVersions
                    .GroupBy(v => v.SubmissionId)
                    .Select(g => new
                    {
                        SubmissionId = g.Key,
                        LatestVersionId = g
                            .OrderByDescending(v => v.CreatedAt)
                            .Select(v => v.SubmissionVersionId)
                            .FirstOrDefault()
                    })
                    .ToDictionaryAsync(x => x.SubmissionId, x => x.LatestVersionId);

                var submissionTimeLookup = submissions
                    .ToDictionary(s => s.SubmissionId, s => s.CreatedAt);

                // 10. GET / CREATE OFFICIAL SCORES
                var scores = await _context.OfficialScores
                    .Where(x => x.CompetitionId == competitionId)
                    .ToListAsync();

                if (scores.Count == 0)
                {
                    scores = submissions.Select(s =>
                    {
                        if (!latestVersions.ContainsKey(s.SubmissionId) || latestVersions[s.SubmissionId] == Guid.Empty)
                            throw new Exception($"Submission {s.SubmissionId} has no version");

                        var judgeData = judgeScoreLookup.ContainsKey(s.SubmissionId)
                            ? judgeScoreLookup[s.SubmissionId]
                            : null;

                        return new OfficialScore
                        {
                            OfficialScoreId = Guid.NewGuid(),
                            CompetitionId = competitionId,
                            SubmissionId = s.SubmissionId,
                            ScoredVersionId = latestVersions[s.SubmissionId],

                            OrganizerRawScore = judgeData?.AvgRaw ?? 0,
                            OrganizerNormalizedScore = judgeData?.AvgScore ?? 0,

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

                // 11. CALCULATE FINAL SCORE
                foreach (var score in scores)
                {
                    if (!judgeScoreLookup.ContainsKey(score.SubmissionId))
                        throw new Exception($"Missing judge score for {score.SubmissionId}");

                    var judgeData = judgeScoreLookup[score.SubmissionId];
                    var likeCount = likeDict.GetValueOrDefault(score.SubmissionId, 0);

                    score.LikeCount = likeCount;

                    score.LikeNormalizedScore = maxLike == 0
                        ? 0
                        : (decimal)likeCount / maxLike * 100;

                    score.OrganizerRawScore = judgeData.AvgRaw;
                    score.OrganizerNormalizedScore = judgeData.AvgScore;

                    score.FinalScore = CalculateFinalScore(
                        competition.EvaluationModeCode,
                        score.OrganizerNormalizedScore,
                        score.LikeNormalizedScore,
                        competition.OrganizerWeightPct,
                        competition.LikeWeightPct
                    );

                    score.FinalizedAt = DateTime.UtcNow;
                    score.FinalizedByUserId = userId;
                    score.UpdatedAt = DateTime.UtcNow;
                    score.UpdatedByUserId = userId;
                }

                // 12. RANKING
                var ranked = scores
                    .OrderByDescending(x => x.FinalScore)
                    .ThenByDescending(x => x.OrganizerNormalizedScore)
                    .ThenByDescending(x => x.LikeCount)
                    .ThenBy(x => submissionTimeLookup[x.SubmissionId])
                    .ToList();

                int rank = 1;

                for (int i = 0; i < ranked.Count; i++)
                {
                    if (i > 0 && ranked[i].FinalScore < ranked[i - 1].FinalScore)
                        rank = i + 1;

                    ranked[i].RankNumber = rank;
                }

                // 13. UPDATE COMPETITION
                competition.StatusCode = CompetitionStatusCode.Finalized;
                competition.UpdatedAt = DateTime.UtcNow;

                _context.Competitions.Update(competition);

                // 14. SAVE
                await _context.SaveChangesAsync();

                // 15. COMMIT
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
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
                if (scores.Count == 0)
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
                throw;
            }
        }

        // =========================
        // PUBLIC (User)
        // =========================    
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
        // =========================
        // HELPER
        // =========================
        private static void ValidateEvaluationMode(Competition competition)
        {
            switch (competition.EvaluationModeCode)
            {
                case EvaluationMode.WEIGHTED:
                    if (competition.OrganizerWeightPct + competition.LikeWeightPct != 100)
                        throw new Exception("Total weight must be 100%");
                    break;

                case EvaluationMode.ORGANIZER_ONLY:
                    if (competition.OrganizerWeightPct != 100 || competition.LikeWeightPct != 0)
                        throw new Exception("Invalid config for ORGANIZER_ONLY");
                    break;

                case EvaluationMode.LIKE_ONLY:
                    if (competition.OrganizerWeightPct != 0 || competition.LikeWeightPct != 100)
                        throw new Exception("Invalid config for LIKE_ONLY");
                    break;

                default:
                    throw new Exception("Invalid EvaluationModeCode");
            }
        }

        private static decimal CalculateFinalScore(
            string evaluationMode,
            decimal organizerScore,
            decimal likeScore,
            decimal organizerWeight,
            decimal likeWeight)
        {
            return evaluationMode switch
            {
                EvaluationMode.WEIGHTED =>
                    (organizerScore * organizerWeight / 100)
                  + (likeScore * likeWeight / 100),

                EvaluationMode.ORGANIZER_ONLY =>
                    organizerScore,

                EvaluationMode.LIKE_ONLY =>
                    likeScore,

                _ => throw new Exception("Invalid evaluation mode")
            };
        }
    }
}