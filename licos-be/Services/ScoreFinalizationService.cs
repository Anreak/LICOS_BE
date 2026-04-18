using licos_be.Constants;
using licos_be.DTOs.Leaderboard;
using licos_be.DTOs.Score;
using licos_be.DTOs.ScoreFinalize;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Services
{
    public class ScoreFinalizationService : IScoreFinalizationService
    {
        private readonly LicosDbContext _context;
        private readonly IScoreFinalizationRepository _scoreFinalizationRepository;
        private readonly ILogger<ScoreFinalizationService> _logger;

        public ScoreFinalizationService(
            LicosDbContext context,
            IScoreFinalizationRepository scoreFinalizationRepository,
            ILogger<ScoreFinalizationService> logger)
        {
            _context = context;
            _scoreFinalizationRepository = scoreFinalizationRepository;
            _logger = logger;
        }

        // =========================
        // SCORE PREVIEW (Organizer)
        // =========================
        //public async Task<FinalizePreviewDto> GetFinalizePreviewAsync(Guid competitionId)
        //{
        //    // 1. GET COMPETITION
        //    var competition = await _context.Competitions
        //        .FirstOrDefaultAsync(x => x.CompetitionId == competitionId);

        //    if (competition == null)
        //        throw new Exception("Không tìm thấy cuộc thi");

        //    // 2. GET SUBMISSIONS
        //    var submissions = await _context.Submissions
        //        .Where(x => x.CompetitionId == competitionId)
        //        .Include(x => x.Team)
        //        .Include(x => x.CompetitionParticipant)
        //            .ThenInclude(cp => cp.User)
        //        .ToListAsync();

        //    var totalSubmissions = submissions.Count;

        //    // 3. GRADED
        //    var gradedSubmissionIds = await _context.JudgeScoreSheets
        //        .Where(x => x.CompetitionId == competitionId && x.IsFinalized)
        //        .Select(x => x.SubmissionId)
        //        .Distinct()
        //        .ToListAsync();

        //    var gradedCount = gradedSubmissionIds.Count;
        //    var ungradedCount = totalSubmissions - gradedCount;

        //    // 4. LIKE
        //    var likeDict = await _context.SubmissionLikes
        //        .Where(x => x.CompetitionId == competitionId && x.IsActive)
        //        .GroupBy(x => x.SubmissionId)
        //        .Select(g => new { g.Key, Count = g.Count() })
        //        .ToDictionaryAsync(x => x.Key, x => x.Count);

        //    // 5. JUDGE SCORE
        //    var judgeScoreLookup = await _context.JudgeScoreSheets
        //        .Where(x => x.CompetitionId == competitionId && x.IsFinalized)
        //        .GroupBy(x => x.SubmissionId)
        //        .Select(g => new
        //        {
        //            SubmissionId = g.Key,
        //            AvgScore = g.Average(x => x.NormalizedScore)
        //        })
        //        .ToDictionaryAsync(x => x.SubmissionId, x => x.AvgScore);

        //    // 6. BUILD PREVIEW LIST
        //    var previewList = submissions.Select(s =>
        //    {
        //        var judgeScore = judgeScoreLookup.GetValueOrDefault(s.SubmissionId, 0);
        //        var like = likeDict.GetValueOrDefault(s.SubmissionId, 0);

        //        string displayName;

        //        if (competition.ParticipationModeCode == "TEAM")
        //        {
        //            displayName = s.Team != null ? s.Team.TeamName : "N/A";
        //        }
        //        else
        //        {
        //            displayName = s.CompetitionParticipant?.User?.FullName ?? "N/A";
        //        }

        //        return new SubmissionPreviewDto
        //        {
        //            SubmissionId = s.SubmissionId,
        //            DisplayName = displayName,
        //            JudgeScore = judgeScore,
        //            LikeCount = like
        //        };
        //    }).ToList();

        //    // 7. VALIDATION
        //    var isVotingClosed = competition.VotingCloseAt == null || DateTime.UtcNow >= competition.VotingCloseAt;
        //    var hasSubmissions = totalSubmissions > 0;
        //    var allGraded = ungradedCount == 0;

        //    var isPublished = await _context.OfficialScores
        //            .Where(x => x.CompetitionId == competitionId)
        //            .AnyAsync(x => x.IsPublished);

        //    // 8. RETURN DTO
        //    return new FinalizePreviewDto
        //    {
        //        Competition = new CompetitionDto
        //        {
        //            Title = competition.Title,
        //            StatusCode = competition.StatusCode,
        //            EvaluationModeCode = competition.EvaluationModeCode,
        //            VotingCloseAt = competition.VotingCloseAt,
        //            OrganizerWeightPct = competition.OrganizerWeightPct,
        //            LikeWeightPct = competition.LikeWeightPct,
        //            ParticipationModeCode = competition.ParticipationModeCode,
        //            IsPublished = isPublished
        //        },

        //        Summary = new SummaryDto
        //        {
        //            TotalSubmissions = totalSubmissions,
        //            GradedCount = gradedCount,
        //            UngradedCount = ungradedCount
        //        },

        //        Validation = new ValidationDto
        //        {
        //            IsVotingClosed = isVotingClosed,
        //            HasSubmissions = hasSubmissions,
        //            AllGraded = allGraded
        //        },

        //        Preview = previewList
        //    };
        //}
        public async Task<FinalizePreviewDto> GetFinalizePreviewAsync(Guid competitionId)
        {
            var competition = await _context.Competitions
                .FirstOrDefaultAsync(x => x.CompetitionId == competitionId);

            if (competition == null)
                throw new Exception("Không tìm thấy cuộc thi");

            var mode = competition.EvaluationModeCode;

            bool useJudge = mode == EvaluationMode.WEIGHTED
                         || mode == EvaluationMode.ORGANIZER_ONLY;

            bool useLike = mode == EvaluationMode.WEIGHTED
                        || mode == EvaluationMode.LIKE_ONLY;

            // ===== SUBMISSIONS =====
            var submissions = await _context.Submissions
                .Where(x => x.CompetitionId == competitionId)
                .Include(x => x.Team)
                .Include(x => x.CompetitionParticipant)
                    .ThenInclude(cp => cp.User)
                .ToListAsync();

            int totalSubmissions = submissions.Count;

            // ===== JUDGE =====
            Dictionary<Guid, decimal> judgeScoreLookup = new();
            int gradedCount = 0;

            if (useJudge)
            {
                var judgeData = await _context.JudgeScoreSheets
                    .Where(x => x.CompetitionId == competitionId && x.IsFinalized)
                    .GroupBy(x => x.SubmissionId)
                    .Select(g => new
                    {
                        SubmissionId = g.Key,
                        AvgScore = g.Average(x => x.NormalizedScore)
                    })
                    .ToListAsync();

                judgeScoreLookup = judgeData.ToDictionary(x => x.SubmissionId, x => x.AvgScore);
                gradedCount = judgeScoreLookup.Count;
            }

            int ungradedCount = useJudge ? totalSubmissions - gradedCount : 0;

            // ===== LIKE =====
            Dictionary<Guid, int> likeDict = new();

            if (useLike)
            {
                likeDict = await _context.SubmissionLikes
                    .Where(x => x.CompetitionId == competitionId && x.IsActive)
                    .GroupBy(x => x.SubmissionId)
                    .Select(g => new { g.Key, Count = g.Count() })
                    .ToDictionaryAsync(x => x.Key, x => x.Count);
            }

            // ===== PREVIEW =====
            var previewList = submissions.Select(s =>
            {
                var judgeScore = useJudge
                    ? judgeScoreLookup.GetValueOrDefault(s.SubmissionId, 0)
                    : 0;

                var like = useLike
                    ? likeDict.GetValueOrDefault(s.SubmissionId, 0)
                    : 0;

                string displayName = competition.ParticipationModeCode == "TEAM"
                    ? s.Team?.TeamName ?? "N/A"
                    : s.CompetitionParticipant?.User?.FullName ?? "N/A";

                return new SubmissionPreviewDto
                {
                    SubmissionId = s.SubmissionId,
                    DisplayName = displayName,
                    JudgeScore = judgeScore,
                    LikeCount = like
                };
            }).ToList();

            // ===== VALIDATION =====
            var isVotingClosed = !useLike ||
                (competition.VotingCloseAt == null || DateTime.UtcNow >= competition.VotingCloseAt);

            var hasSubmissions = totalSubmissions > 0;
            var allGraded = !useJudge || ungradedCount == 0;

            var isPublished = await _context.OfficialScores
                .AnyAsync(x => x.CompetitionId == competitionId && x.IsPublished);

            return new FinalizePreviewDto
            {
                Competition = new CompetitionDto
                {
                    Title = competition.Title,
                    StatusCode = competition.StatusCode,
                    EvaluationModeCode = competition.EvaluationModeCode,
                    VotingCloseAt = competition.VotingCloseAt,
                    OrganizerWeightPct = competition.OrganizerWeightPct,
                    LikeWeightPct = competition.LikeWeightPct,
                    ParticipationModeCode = competition.ParticipationModeCode,
                    IsPublished = isPublished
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

        public async Task<SubmissionDetailScoreDto?> GetSubmissionDetailScore(Guid submissionId)
        {
            var submission = await _context.Submissions
                .Include(s => s.Team)
                .Include(s => s.CreatedByUser)
                .FirstOrDefaultAsync(s => s.SubmissionId == submissionId);

            if (submission == null)
            {
                // Log so you can confirm whether 404 comes from here
                Console.WriteLine($"[DEBUG] Submission not found: {submissionId}");
                return null;
            }

            // Official score
            var official = await _context.OfficialScores
                .FirstOrDefaultAsync(o => o.SubmissionId == submissionId);

            // Criteria avg (SAFE NULL)
            var criteriaScores = await _context.JudgeScoreItems
                .Include(i => i.JudgeScoreSheet)
                .Include(i => i.Criterion)
                .Where(i => i.JudgeScoreSheet.SubmissionId == submissionId
                            && i.JudgeScoreSheet.IsFinalized)
                .Select(i => new
                {
                    i.CriterionId,
                    CriterionName = i.Criterion != null ? i.Criterion.CriterionName : "N/A",
                    i.RawScore
                })
                .ToListAsync();

            var grouped = criteriaScores
                .GroupBy(x => new { x.CriterionId, x.CriterionName })
                .Select(g => new MyCriterionScoreDto
                {
                    CriterionId = g.Key.CriterionId,
                    CriterionName = g.Key.CriterionName,
                    RawScore = g.Average(x => x.RawScore)
                })
                .ToList();

            return new SubmissionDetailScoreDto
            {
                SubmissionId = submission.SubmissionId,
                Title = submission.Title ?? "N/A",

                Name = submission.TeamId != null
                    ? submission.Team?.TeamName ?? "N/A"
                    : submission.CreatedByUser?.FullName ?? "N/A",

                OrganizerRawScore = official?.OrganizerRawScore ?? 0,
                OrganizerNormalizedScore = official?.OrganizerNormalizedScore ?? 0,
                LikeCount = official?.LikeCount ?? 0,
                LikeNormalizedScore = official?.LikeNormalizedScore ?? 0,
                FinalScore = official?.FinalScore ?? 0,
                RankNumber = official?.RankNumber,

                CriteriaScores = grouped ?? new List<MyCriterionScoreDto>()
            };
        }
        // =========================
        // SCORE FINALIZE FLOW
        // =========================

        //public async Task<string> FinalizeScoreAndRankAsync(Guid competitionId, Guid userId)
        //{
        //    using var transaction = await _context.Database.BeginTransactionAsync();

        //    try
        //    {
        //        // 1. GET COMPETITION
        //        var competition = await _scoreFinalizationRepository.GetByIdAsync(competitionId);

        //        if (competition == null)
        //            throw new Exception("Không tìm thấy cuộc thi");

        //        if (competition.StatusCode == CompetitionStatusCode.StatusSubmissionOpen)
        //            throw new InvalidOperationException("Không thể chốt điểm khi cuộc thi vẫn đang mở");

        //        if (competition.CreatedByUserId != userId)
        //            throw new UnauthorizedAccessException("Không có quyền truy cập");

        //        ValidateEvaluationMode(competition);

        //        var now = DateTime.UtcNow;

        //        if (IsLikeBasedMode(competition.EvaluationModeCode))
        //        {
        //            if (!competition.VotingCloseAt.HasValue)
        //                throw new Exception("Thiếu thời gian kết thúc voting");

        //            if (now < competition.VotingCloseAt.Value)
        //                throw new Exception("Bình chọn chưa kết thúc");
        //        }

        //        // 2. LOAD SUBMISSIONS
        //        var submissions = await _context.Submissions
        //            .Where(x => x.CompetitionId == competitionId)
        //            .ToListAsync();

        //        if (!submissions.Any())
        //            throw new Exception("Không có bài dự thi");

        //        var totalSubmissions = submissions.Count;

        //        // 3. JUDGE STATS
        //        var judgeStats = await _context.JudgeScoreSheets
        //            .Where(js => js.CompetitionId == competitionId && js.IsFinalized)
        //            .GroupBy(js => js.JudgeUserId)
        //            .Select(g => new
        //            {
        //                JudgeId = g.Key,
        //                Count = g.Select(x => x.SubmissionId).Distinct().Count()
        //            })
        //            .ToDictionaryAsync(x => x.JudgeId, x => x.Count);

        //        // 4. SPLIT VALID / INVALID JUDGES
        //        var validJudgeIds = judgeStats
        //            .Where(j => j.Value == totalSubmissions)
        //            .Select(j => j.Key)
        //            .ToList();

        //        var invalidJudgeIds = judgeStats
        //            .Where(j => j.Value < totalSubmissions)
        //            .Select(j => j.Key)
        //            .ToList();

        //        // 5. CLEAN INVALID DATA 
        //        if (invalidJudgeIds.Any())
        //        {
        //            var sheetIds = await _context.JudgeScoreSheets
        //                .Where(x => x.CompetitionId == competitionId &&
        //                            invalidJudgeIds.Contains(x.JudgeUserId))
        //                .Select(x => x.JudgeScoreSheetId)
        //                .ToListAsync();

        //            // DELETE ITEMS FIRST
        //            var items = await _context.JudgeScoreItems
        //                .Where(x => sheetIds.Contains(x.JudgeScoreSheetId))
        //                .ToListAsync();

        //            _context.JudgeScoreItems.RemoveRange(items);

        //            // DELETE SHEETS
        //            var sheets = await _context.JudgeScoreSheets
        //                .Where(x => sheetIds.Contains(x.JudgeScoreSheetId))
        //                .ToListAsync();

        //            _context.JudgeScoreSheets.RemoveRange(sheets);

        //            // DELETE JUDGES LAST
        //            var judges = await _context.CompetitionOrganizerJudges
        //                .Where(x => x.CompetitionId == competitionId &&
        //                            invalidJudgeIds.Contains(x.OrganizerUserId))
        //                .ToListAsync();

        //            _context.CompetitionOrganizerJudges.RemoveRange(judges);

        //            // ONLY ONE SAVE
        //            await _context.SaveChangesAsync();
        //        }

        //        // 6. RELOAD VALID JUDGE SCORES ONLY
        //        var judgeScoreLookup = await _context.JudgeScoreSheets
        //            .Where(js =>
        //                js.CompetitionId == competitionId &&
        //                js.IsFinalized &&
        //                validJudgeIds.Contains(js.JudgeUserId))
        //            .GroupBy(js => js.SubmissionId)
        //            .Select(g => new
        //            {
        //                SubmissionId = g.Key,
        //                AvgRaw = g.Average(x => x.RawTotalScore),
        //                AvgScore = g.Average(x => x.NormalizedScore)
        //            })
        //            .ToDictionaryAsync(x => x.SubmissionId);

        //        // 7. LOAD LIKES

        //        var likeDict = await _context.SubmissionLikes
        //            .Where(l => l.CompetitionId == competitionId && l.IsActive)
        //            .GroupBy(l => l.SubmissionId)
        //            .Select(g => new
        //            {
        //                SubmissionId = g.Key,
        //                Count = g.Count()
        //            })
        //            .ToDictionaryAsync(x => x.SubmissionId, x => x.Count);

        //        var maxLike = likeDict.Any() ? likeDict.Values.Max() : 0;

        //        // 8.. LOAD LATEST VERSION 
        //        var latestVersions = await _context.SubmissionVersions
        //             .GroupBy(v => v.SubmissionId)
        //             .Select(g => new
        //             {
        //                 SubmissionId = g.Key,
        //                 LatestVersionId = g
        //                     .OrderByDescending(v => v.CreatedAt)
        //                     .Select(v => v.SubmissionVersionId)
        //                     .FirstOrDefault()
        //             })
        //             .ToDictionaryAsync(x => x.SubmissionId, x => x.LatestVersionId);

        //        var submissionTimeLookup = submissions
        //            .ToDictionary(s => s.SubmissionId, s => s.CreatedAt);


        //        // 9. OFFICIAL SCORES
        //        var scores = await _context.OfficialScores
        //            .Where(x => x.CompetitionId == competitionId)
        //            .ToListAsync();

        //        if (scores.Any(x => x.IsPublished))
        //            throw new Exception("Cuộc thi đã được publish");

        //        if (!scores.Any())
        //        {
        //            scores = submissions.Select(s =>
        //            {
        //                if (!latestVersions.ContainsKey(s.SubmissionId) || latestVersions[s.SubmissionId] == Guid.Empty)
        //                    throw new Exception($"Bài nộp {s.SubmissionId} không có phiên bản nào.");

        //                var judgeData = judgeScoreLookup.ContainsKey(s.SubmissionId)
        //                 ? judgeScoreLookup[s.SubmissionId]
        //                 : null;

        //                return new OfficialScore
        //                {
        //                    OfficialScoreId = Guid.NewGuid(),
        //                    CompetitionId = competitionId,
        //                    SubmissionId = s.SubmissionId,
        //                    ScoredVersionId = latestVersions[s.SubmissionId],

        //                    OrganizerRawScore = judgeData?.AvgRaw ?? 0,
        //                    OrganizerNormalizedScore = judgeData?.AvgScore ?? 0,

        //                    LikeCount = 0,
        //                    LikeNormalizedScore = 0,
        //                    FinalScore = 0,

        //                    IsPublished = false,
        //                    CreatedAt = DateTime.UtcNow,
        //                    UpdatedAt = DateTime.UtcNow,
        //                    UpdatedByUserId = userId
        //                };
        //            }).ToList();

        //            await _context.OfficialScores.AddRangeAsync(scores);
        //        }

        //        // 10. CALCULATE FINAL SCORE
        //        foreach (var score in scores)
        //        {
        //            if (!judgeScoreLookup.ContainsKey(score.SubmissionId))
        //                throw new Exception($"Thiếu dữ liệu điểm giám khảo cho bài nộp {score.SubmissionId}");

        //            var judgeData = judgeScoreLookup[score.SubmissionId];
        //            var likeCount = likeDict.GetValueOrDefault(score.SubmissionId, 0);

        //            score.LikeCount = likeCount;

        //            score.LikeNormalizedScore = maxLike == 0
        //                ? 0
        //                : (decimal)likeCount / maxLike * 100;

        //            score.OrganizerRawScore = judgeData.AvgRaw;
        //            score.OrganizerNormalizedScore = judgeData.AvgScore;

        //            score.FinalScore = CalculateFinalScore(
        //                competition.EvaluationModeCode,
        //                score.OrganizerNormalizedScore,
        //                score.LikeNormalizedScore,
        //                competition.OrganizerWeightPct,
        //                competition.LikeWeightPct
        //            );

        //            score.FinalizedAt = DateTime.UtcNow;
        //            score.FinalizedByUserId = userId;
        //            score.UpdatedAt = DateTime.UtcNow;
        //            score.UpdatedByUserId = userId;
        //        }

        //        // 11. RANKING
        //        var ranked = scores
        //            .OrderByDescending(x => x.FinalScore)
        //            .ThenByDescending(x => x.OrganizerNormalizedScore)
        //            .ThenByDescending(x => x.LikeCount)
        //            .ThenBy(x => submissionTimeLookup[x.SubmissionId])
        //            .ToList();

        //        int rank = 1;

        //        for (int i = 0; i < ranked.Count; i++)
        //        {
        //            if (i > 0 && ranked[i].FinalScore < ranked[i - 1].FinalScore)
        //                rank = i + 1;

        //            ranked[i].RankNumber = rank;
        //        }

        //        // 12. UPDATE COMPETITION
        //        competition.UpdatedAt = DateTime.UtcNow;
        //        _context.Competitions.Update(competition);

        //        // 13. SAVE + COMMIT
        //        await _context.SaveChangesAsync();
        //        await transaction.CommitAsync();

        //        return "Chốt điểm và xếp hạng thành công.";
        //    }
        //    catch (Exception ex)
        //    {
        //        await transaction.RollbackAsync();

        //        var message = ex.InnerException?.InnerException?.Message
        //                      ?? ex.InnerException?.Message
        //                      ?? ex.Message;

        //        throw new Exception(message);
        //    }
        //}
        public async Task<string> FinalizeScoreAndRankAsync(Guid competitionId, Guid userId)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // ===== 1. COMPETITION =====
                var competition = await _scoreFinalizationRepository.GetByIdAsync(competitionId);
                if (competition == null)
                    throw new Exception("Không tìm thấy cuộc thi");

                if (competition.StatusCode == CompetitionStatusCode.StatusSubmissionOpen)
                    throw new Exception("Không thể chốt điểm khi cuộc thi đang mở");

                if (competition.CreatedByUserId != userId)
                    throw new UnauthorizedAccessException("Không có quyền");

                ValidateEvaluationMode(competition);

                var mode = competition.EvaluationModeCode;

                bool useJudge = mode == EvaluationMode.WEIGHTED
                             || mode == EvaluationMode.ORGANIZER_ONLY;

                bool useLike = mode == EvaluationMode.WEIGHTED
                            || mode == EvaluationMode.LIKE_ONLY;

                // ===== 2. VOTING VALIDATION =====
                if (useLike)
                {
                    if (!competition.VotingCloseAt.HasValue)
                        throw new Exception("Thiếu thời gian đóng voting");

                    if (DateTime.UtcNow < competition.VotingCloseAt.Value)
                        throw new Exception("Voting chưa kết thúc");
                }

                // ===== 3. SUBMISSIONS =====
                var submissions = await _context.Submissions
                    .Where(x => x.CompetitionId == competitionId)
                    .ToListAsync();

                if (!submissions.Any())
                    throw new Exception("Không có bài dự thi");

                int totalSubmissions = submissions.Count;

                // ===== 4. JUDGE =====
                var judgeLookup = new Dictionary<Guid, (decimal AvgRaw, decimal AvgScore)>();

                if (useJudge)
                {
                    var judgeStats = await _context.JudgeScoreSheets
                        .Where(x => x.CompetitionId == competitionId && x.IsFinalized)
                        .GroupBy(x => x.JudgeUserId)
                        .Select(g => new
                        {
                            JudgeId = g.Key,
                            Count = g.Select(x => x.SubmissionId).Distinct().Count()
                        })
                        .ToDictionaryAsync(x => x.JudgeId, x => x.Count);

                    var validJudges = judgeStats
                        .Where(x => x.Value == totalSubmissions)
                        .Select(x => x.Key)
                        .ToList();

                    var invalidJudges = judgeStats
                        .Where(x => x.Value < totalSubmissions)
                        .Select(x => x.Key)
                        .ToList();

                    // cleanup invalid judge
                    if (invalidJudges.Any())
                    {
                        var sheetIds = await _context.JudgeScoreSheets
                            .Where(x => x.CompetitionId == competitionId &&
                                        invalidJudges.Contains(x.JudgeUserId))
                            .Select(x => x.JudgeScoreSheetId)
                            .ToListAsync();

                        var items = await _context.JudgeScoreItems
                            .Where(x => sheetIds.Contains(x.JudgeScoreSheetId))
                            .ToListAsync();

                        _context.JudgeScoreItems.RemoveRange(items);

                        var sheets = await _context.JudgeScoreSheets
                            .Where(x => sheetIds.Contains(x.JudgeScoreSheetId))
                            .ToListAsync();

                        _context.JudgeScoreSheets.RemoveRange(sheets);

                        var judges = await _context.CompetitionOrganizerJudges
                            .Where(x => x.CompetitionId == competitionId &&
                                        invalidJudges.Contains(x.OrganizerUserId))
                            .ToListAsync();

                        _context.CompetitionOrganizerJudges.RemoveRange(judges);

                        await _context.SaveChangesAsync();
                    }

                    judgeLookup = await _context.JudgeScoreSheets
                        .Where(x =>
                            x.CompetitionId == competitionId &&
                            x.IsFinalized &&
                            validJudges.Contains(x.JudgeUserId))
                        .GroupBy(x => x.SubmissionId)
                        .Select(g => new
                        {
                            SubmissionId = g.Key,
                            AvgRaw = g.Average(x => x.RawTotalScore),
                            AvgScore = g.Average(x => x.NormalizedScore)
                        })
                        .ToDictionaryAsync(
                            x => x.SubmissionId,
                            x => (x.AvgRaw, x.AvgScore)
                        );
                }

                // ===== 5. LIKE =====
                var likeDict = new Dictionary<Guid, int>();
                int maxLike = 0;

                if (useLike)
                {
                    likeDict = await _context.SubmissionLikes
                        .Where(x => x.CompetitionId == competitionId && x.IsActive)
                        .GroupBy(x => x.SubmissionId)
                        .Select(g => new
                        {
                            SubmissionId = g.Key,
                            Count = g.Count()
                        })
                        .ToDictionaryAsync(x => x.SubmissionId, x => x.Count);

                    maxLike = likeDict.Any() ? likeDict.Values.Max() : 0;
                }

                // ===== 6. VERSION =====
                var latestVersions = await _context.SubmissionVersions
                    .GroupBy(v => v.SubmissionId)
                    .Select(g => new
                    {
                        SubmissionId = g.Key,
                        VersionId = g.OrderByDescending(v => v.CreatedAt)
                                     .Select(v => v.SubmissionVersionId)
                                     .FirstOrDefault()
                    })
                    .ToDictionaryAsync(x => x.SubmissionId, x => x.VersionId);

                var submissionTime = submissions.ToDictionary(x => x.SubmissionId, x => x.CreatedAt);

                // ===== 7. OFFICIAL SCORE =====
                var scores = await _context.OfficialScores
                    .Where(x => x.CompetitionId == competitionId)
                    .ToListAsync();

                if (scores.Any(x => x.IsPublished))
                    throw new Exception("Đã publish");

                if (!scores.Any())
                {
                    scores = submissions.Select(s => new OfficialScore
                    {
                        OfficialScoreId = Guid.NewGuid(),
                        CompetitionId = competitionId,
                        SubmissionId = s.SubmissionId,
                        ScoredVersionId = latestVersions[s.SubmissionId],
                        CreatedAt = DateTime.UtcNow
                    }).ToList();

                    await _context.OfficialScores.AddRangeAsync(scores);
                }

                // ===== 8. CALCULATE =====
                foreach (var score in scores)
                {
                    decimal organizerScore = 0;
                    decimal likeScore = 0;

                    if (useJudge)
                    {
                        if (!judgeLookup.ContainsKey(score.SubmissionId))
                            throw new Exception($"Thiếu judge score: {score.SubmissionId}");

                        var j = judgeLookup[score.SubmissionId];

                        score.OrganizerRawScore = j.AvgRaw;
                        score.OrganizerNormalizedScore = j.AvgScore;

                        organizerScore = j.AvgScore;
                    }

                    if (useLike)
                    {
                        var like = likeDict.GetValueOrDefault(score.SubmissionId, 0);

                        score.LikeCount = like;
                        score.LikeNormalizedScore = maxLike == 0
                            ? 0
                            : (decimal)like / maxLike * 100;

                        likeScore = score.LikeNormalizedScore;
                    }

                    score.FinalScore = CalculateFinalScore(
                        mode,
                        organizerScore,
                        likeScore,
                        competition.OrganizerWeightPct,
                        competition.LikeWeightPct
                    );

                    score.UpdatedAt = DateTime.UtcNow;
                    score.UpdatedByUserId = userId;
                }

                // ===== 9. RANK =====
                var ranked = scores
                    .OrderByDescending(x => x.FinalScore)
                    .ThenByDescending(x => x.OrganizerNormalizedScore)
                    .ThenByDescending(x => x.LikeCount)
                    .ThenBy(x => submissionTime[x.SubmissionId])
                    .ToList();

                int rank = 1;
                for (int i = 0; i < ranked.Count; i++)
                {
                    if (i > 0 && ranked[i].FinalScore < ranked[i - 1].FinalScore)
                        rank = i + 1;

                    ranked[i].RankNumber = rank;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return "Finalize thành công";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw new Exception(ex.Message);
            }
        }

        // =========================
        // HELPER
        // =========================
        private static bool IsLikeBasedMode(string mode)
        {
            return mode == EvaluationMode.WEIGHTED
                || mode == EvaluationMode.LIKE_ONLY;
        }
        private static void ValidateEvaluationMode(Competition competition)
        {
            switch (competition.EvaluationModeCode)
            {
                case EvaluationMode.WEIGHTED:
                    if (competition.OrganizerWeightPct + competition.LikeWeightPct != 100)
                        throw new Exception("Tổng trọng số phải là 100%");
                    break;

                case EvaluationMode.ORGANIZER_ONLY:
                    if (competition.OrganizerWeightPct != 100)
                        throw new Exception("Cấu hình không hợp lệ cho ORGANIZER_ONLY");
                    break;

                case EvaluationMode.LIKE_ONLY:
                    if ( competition.LikeWeightPct != 100)
                        throw new Exception("Cấu hình không hợp lệ cho LIKE_ONLY");
                    break;

                default:
                    throw new Exception("Mã chế độ đánh giá không hợp lệ");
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

                _ => throw new Exception("Chế độ đánh giá không hợp lệ")
            };
        }
    }
}
