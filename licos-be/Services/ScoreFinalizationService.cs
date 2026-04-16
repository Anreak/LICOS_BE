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
        public async Task<FinalizePreviewDto> GetFinalizePreviewAsync(Guid competitionId)
        {
            // 1. GET COMPETITION
            var competition = await _context.Competitions
                .FirstOrDefaultAsync(x => x.CompetitionId == competitionId);

            if (competition == null)
                throw new Exception("Không tìm thấy cuộc thi");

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

            var isPublished = await _context.OfficialScores
                    .Where(x => x.CompetitionId == competitionId)
                    .AnyAsync(x => x.IsPublished);

            // 8. RETURN DTO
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

            if (submission == null) return null;

            // Official score
            var official = await _context.OfficialScores
                .FirstOrDefaultAsync(o => o.SubmissionId == submissionId);

            // Criteria avg (SAFE NULL)
            var criteriaScores = await _context.JudgeScoreItems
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

        //        // 2. AUTHORIZATION
        //        if (competition.CreatedByUserId != userId)
        //            throw new UnauthorizedAccessException("Không có quyền truy cập");
        //        // 3. VALIDATE MODE
        //        ValidateEvaluationMode(competition);

        //        // 4. VALIDATE VOTING TIME 
        //        var now = DateTime.UtcNow;

        //        if (IsLikeBasedMode(competition.EvaluationModeCode))
        //        {
        //            if (!competition.VotingCloseAt.HasValue)
        //                throw new Exception("Thời gian kết thúc bình chọn chưa được cấu hình");

        //            if (now < competition.VotingCloseAt.Value)
        //                throw new Exception("Bình chọn chưa kết thúc");
        //        }

        //        // 5. GET SUBMISSIONS
        //        var submissions = await _context.Submissions
        //            .Where(x => x.CompetitionId == competitionId)
        //            .ToListAsync();

        //        if (submissions.Count == 0)
        //            throw new Exception("Không tìm thấy bài dự thi");

        //        // 6. CHECK ALL GRADED 
        //        var gradedSubmissionIds = await _context.JudgeScoreSheets
        //            .Where(js => js.CompetitionId == competitionId && js.IsFinalized)
        //            .Select(js => js.SubmissionId)
        //            .Distinct()
        //            .ToListAsync();

        //        //var ungraded = submissions
        //        //    .Where(s => !gradedSubmissionIds.Contains(s.SubmissionId))
        //        //    .ToList();

        //        //if (ungraded.Count > 0)
        //        //    throw new Exception($"{ungraded.Count} bài dự thi chưa được chấm điểm");
        //        // =========================
        //        // DEADLINE LOGIC
        //        // =========================

        //        var isPastDeadline = now >= competition.ExpectedResultsPublishedAt;

        //        var judgeIds = await _context.CompetitionOrganizerJudges
        //            .Where(j => j.CompetitionId == competitionId)
        //            .Select(j => j.OrganizerUserId)
        //            .ToListAsync();

        //        var totalSubmissions = submissions.Count;

        //        var judgeStats = await _context.JudgeScoreSheets
        //            .Where(js => js.CompetitionId == competitionId && js.IsFinalized)
        //            .GroupBy(js => js.JudgeUserId)
        //            .Select(g => new
        //            {
        //                JudgeId = g.Key,
        //                Count = g.Select(x => x.SubmissionId).Distinct().Count()
        //            })
        //            .ToDictionaryAsync(x => x.JudgeId, x => x.Count);

        //        // ===== BEFORE DEADLINE =====
        //        if (!isPastDeadline)
        //        {
        //            var ungraded = submissions
        //                .Where(s => !gradedSubmissionIds.Contains(s.SubmissionId))
        //                .ToList();

        //            if (ungraded.Any())
        //                throw new Exception($"{ungraded.Count} bài chưa được chấm");
        //        }
        //        else
        //        {
        //            // ===== AFTER DEADLINE =====
        //            var invalidJudges = judgeIds
        //                .Where(j =>
        //                    !judgeStats.ContainsKey(j) ||
        //                    judgeStats[j] < totalSubmissions)
        //                .ToList();

        //            if (invalidJudges.Any())
        //            {
        //                // 1. Lấy sheet
        //                var sheetIds = await _context.JudgeScoreSheets
        //                    .Where(js =>
        //                        js.CompetitionId == competitionId &&
        //                        invalidJudges.Contains(js.JudgeUserId))
        //                    .Select(js => js.JudgeScoreSheetId)
        //                    .ToListAsync();

        //                // 2. XÓA ITEMS
        //                var items = await _context.JudgeScoreItems
        //                    .Where(i => sheetIds.Contains(i.JudgeScoreSheetId))
        //                    .ToListAsync();

        //                _context.JudgeScoreItems.RemoveRange(items);

        //                // 3. XÓA SHEETS
        //                var sheets = await _context.JudgeScoreSheets
        //                    .Where(js => sheetIds.Contains(js.JudgeScoreSheetId))
        //                    .ToListAsync();

        //                _context.JudgeScoreSheets.RemoveRange(sheets);

        //                // 4. XÓA JUDGE
        //                var judgesToRemove = await _context.CompetitionOrganizerJudges
        //                    .Where(j =>
        //                        j.CompetitionId == competitionId &&
        //                        invalidJudges.Contains(j.OrganizerUserId))
        //                    .ToListAsync();

        //                _context.CompetitionOrganizerJudges.RemoveRange(judgesToRemove);

        //                await _context.SaveChangesAsync();
        //            }

        //            var validJudgeCount = await _context.CompetitionOrganizerJudges
        //                .CountAsync(j => j.CompetitionId == competitionId);

        //            if (validJudgeCount == 0)
        //                throw new Exception("Không còn judge hợp lệ");
        //        }

        //        // 7. LOAD JUDGE SCORES (RAW + NORMALIZED)
        //        var expectedJudgeCount = await _context.CompetitionOrganizerJudges
        //            .CountAsync(x => x.CompetitionId == competitionId);

        //        var judgeScoreLookup = await _context.JudgeScoreSheets
        //            .Where(js => js.CompetitionId == competitionId && js.IsFinalized)
        //            .GroupBy(js => js.SubmissionId)
        //            .Select(g => new
        //            {
        //                SubmissionId = g.Key,
        //                JudgeCount = g.Count(),
        //                AvgRaw = g.Average(x => x.RawTotalScore),
        //                AvgScore = g.Average(x => x.NormalizedScore)
        //            })
        //            .ToDictionaryAsync(x => x.SubmissionId);

        //        // 8. LOAD LIKES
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

        //        // 9. LOAD LATEST VERSION 
        //        var latestVersions = await _context.SubmissionVersions
        //            .GroupBy(v => v.SubmissionId)
        //            .Select(g => new
        //            {
        //                SubmissionId = g.Key,
        //                LatestVersionId = g
        //                    .OrderByDescending(v => v.CreatedAt)
        //                    .Select(v => v.SubmissionVersionId)
        //                    .FirstOrDefault()
        //            })
        //            .ToDictionaryAsync(x => x.SubmissionId, x => x.LatestVersionId);

        //        var submissionTimeLookup = submissions
        //            .ToDictionary(s => s.SubmissionId, s => s.CreatedAt);

        //        // 10. GET / CREATE OFFICIAL SCORES
        //        var scores = await _context.OfficialScores
        //            .Where(x => x.CompetitionId == competitionId)
        //            .ToListAsync();

        //        if (scores.Any(x => x.IsPublished))
        //            throw new Exception("Cuộc thi đã được công bố. Không thể chốt điểm lại.");

        //        if (scores.Count == 0)
        //        {
        //            scores = submissions.Select(s =>
        //            {
        //                if (!latestVersions.ContainsKey(s.SubmissionId) || latestVersions[s.SubmissionId] == Guid.Empty)
        //                    throw new Exception($"Bài nộp {s.SubmissionId} không có phiên bản nào.");

        //                var judgeData = judgeScoreLookup.ContainsKey(s.SubmissionId)
        //                    ? judgeScoreLookup[s.SubmissionId]
        //                    : null;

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

        //                    RankNumber = null,
        //                    IsPublished = false,

        //                    CreatedAt = DateTime.UtcNow,
        //                    UpdatedAt = DateTime.UtcNow,
        //                    UpdatedByUserId = userId
        //                };
        //            }).ToList();

        //            await _context.OfficialScores.AddRangeAsync(scores);
        //        }

        //        // 11. CALCULATE FINAL SCORE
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

        //        // 12. RANKING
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

        //        // 13. UPDATE COMPETITION
        //        competition.UpdatedAt = DateTime.UtcNow;

        //        _context.Competitions.Update(competition);

        //        // 14. SAVE
        //        await _context.SaveChangesAsync();

        //        // 15. COMMIT
        //        await transaction.CommitAsync();

        //        return "Chốt điểm và xếp hạng cuộc thi thành công.";
        //    }
        //    catch
        //    {
        //        await transaction.RollbackAsync();
        //        throw;
        //    }
        //}

        public async Task<string> FinalizeScoreAndRankAsync(Guid competitionId, Guid userId)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // 1. GET COMPETITION
                var competition = await _scoreFinalizationRepository.GetByIdAsync(competitionId);

                if (competition == null)
                    throw new Exception("Không tìm thấy cuộc thi");

                if (competition.StatusCode == CompetitionStatusCode.StatusSubmissionOpen)
                    throw new InvalidOperationException("Không thể chốt điểm khi cuộc thi vẫn đang mở");

                if (competition.CreatedByUserId != userId)
                    throw new UnauthorizedAccessException("Không có quyền truy cập");

                ValidateEvaluationMode(competition);

                var now = DateTime.UtcNow;

                if (IsLikeBasedMode(competition.EvaluationModeCode))
                {
                    if (!competition.VotingCloseAt.HasValue)
                        throw new Exception("Thiếu thời gian kết thúc voting");

                    if (now < competition.VotingCloseAt.Value)
                        throw new Exception("Bình chọn chưa kết thúc");
                }

                // 2. LOAD SUBMISSIONS
                var submissions = await _context.Submissions
                    .Where(x => x.CompetitionId == competitionId)
                    .ToListAsync();

                if (!submissions.Any())
                    throw new Exception("Không có bài dự thi");

                var totalSubmissions = submissions.Count;

                // 3. JUDGE STATS
                var judgeStats = await _context.JudgeScoreSheets
                    .Where(js => js.CompetitionId == competitionId && js.IsFinalized)
                    .GroupBy(js => js.JudgeUserId)
                    .Select(g => new
                    {
                        JudgeId = g.Key,
                        Count = g.Select(x => x.SubmissionId).Distinct().Count()
                    })
                    .ToDictionaryAsync(x => x.JudgeId, x => x.Count);

                // 4. SPLIT VALID / INVALID JUDGES
                var validJudgeIds = judgeStats
                    .Where(j => j.Value == totalSubmissions)
                    .Select(j => j.Key)
                    .ToList();

                var invalidJudgeIds = judgeStats
                    .Where(j => j.Value < totalSubmissions)
                    .Select(j => j.Key)
                    .ToList();

                // 5. CLEAN INVALID DATA (SAFETY)
                // =========================
                // CLEAN INVALID JUDGES DATA
                // =========================
                if (invalidJudgeIds.Any())
                {
                    var sheetIds = await _context.JudgeScoreSheets
                        .Where(x => x.CompetitionId == competitionId &&
                                    invalidJudgeIds.Contains(x.JudgeUserId))
                        .Select(x => x.JudgeScoreSheetId)
                        .ToListAsync();

                    // ❗ DELETE ITEMS FIRST (no SaveChanges)
                    var items = await _context.JudgeScoreItems
                        .Where(x => sheetIds.Contains(x.JudgeScoreSheetId))
                        .ToListAsync();

                    _context.JudgeScoreItems.RemoveRange(items);

                    // ❗ DELETE SHEETS
                    var sheets = await _context.JudgeScoreSheets
                        .Where(x => sheetIds.Contains(x.JudgeScoreSheetId))
                        .ToListAsync();

                    _context.JudgeScoreSheets.RemoveRange(sheets);

                    // ❗ DELETE JUDGES LAST
                    var judges = await _context.CompetitionOrganizerJudges
                        .Where(x => x.CompetitionId == competitionId &&
                                    invalidJudgeIds.Contains(x.OrganizerUserId))
                        .ToListAsync();

                    _context.CompetitionOrganizerJudges.RemoveRange(judges);

                    // ❗ ONLY ONE SAVE
                    await _context.SaveChangesAsync();
                }

                // 6. RELOAD VALID JUDGE SCORES ONLY
                var judgeScoreLookup = await _context.JudgeScoreSheets
                    .Where(js =>
                        js.CompetitionId == competitionId &&
                        js.IsFinalized &&
                        validJudgeIds.Contains(js.JudgeUserId))
                    .GroupBy(js => js.SubmissionId)
                    .Select(g => new
                    {
                        SubmissionId = g.Key,
                        AvgRaw = g.Average(x => x.RawTotalScore),
                        AvgScore = g.Average(x => x.NormalizedScore)
                    })
                    .ToDictionaryAsync(x => x.SubmissionId);

                // 7. LOAD LIKES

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

                // 8.. LOAD LATEST VERSION 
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


                // 9. OFFICIAL SCORES
                var scores = await _context.OfficialScores
                    .Where(x => x.CompetitionId == competitionId)
                    .ToListAsync();

                if (scores.Any(x => x.IsPublished))
                    throw new Exception("Cuộc thi đã được publish");

                if (!scores.Any())
                {
                    scores = submissions.Select(s =>
                    {
                        if (!latestVersions.ContainsKey(s.SubmissionId) || latestVersions[s.SubmissionId] == Guid.Empty)
                            throw new Exception($"Bài nộp {s.SubmissionId} không có phiên bản nào.");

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

                            IsPublished = false,
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow,
                            UpdatedByUserId = userId
                        };
                    }).ToList();

                    await _context.OfficialScores.AddRangeAsync(scores);
                }

                // 10. CALCULATE FINAL SCORE
                foreach (var score in scores)
                {
                    if (!judgeScoreLookup.ContainsKey(score.SubmissionId))
                        throw new Exception($"Thiếu dữ liệu điểm giám khảo cho bài nộp {score.SubmissionId}");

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

                // 11. RANKING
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

                // 12. UPDATE COMPETITION
                competition.UpdatedAt = DateTime.UtcNow;
                _context.Competitions.Update(competition);

                // 13. SAVE + COMMIT
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return "Chốt điểm và xếp hạng thành công.";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                var message = ex.InnerException?.InnerException?.Message
                              ?? ex.InnerException?.Message
                              ?? ex.Message;

                throw new Exception(message);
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
                    if (competition.OrganizerWeightPct != 100 || competition.LikeWeightPct != 0)
                        throw new Exception("Cấu hình không hợp lệ cho ORGANIZER_ONLY");
                    break;

                case EvaluationMode.LIKE_ONLY:
                    if (competition.OrganizerWeightPct != 0 || competition.LikeWeightPct != 100)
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
