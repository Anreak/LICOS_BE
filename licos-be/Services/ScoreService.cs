using Microsoft.EntityFrameworkCore;
using licos_be.DTOs.Score;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Models;
using licos_be.Constants;

namespace licos_be.Services
{
    public class ScoreService : IScoreService
    {
        private readonly LicosDbContext _context;
        private readonly IScoreRepository _scoreRepository;
        private readonly ISubmissionRepository _submissionRepository;
        private readonly INotificationService _notificationService;
        private readonly IUserRepository _userRepository;

        public ScoreService(
            LicosDbContext context,
            IScoreRepository scoreRepository,
            ISubmissionRepository submissionRepository,
            INotificationService notificationService,
            IUserRepository userRepository)
        {
            _context = context;
            _scoreRepository = scoreRepository;
            _submissionRepository = submissionRepository;
            _notificationService = notificationService;
            _userRepository = userRepository;
        }

        // =====================================================
        // 1. GET SCORE SHEET
        // =====================================================
        //public async Task<List<CriterionScoreDto>> GetScoreSheet(Guid submissionId, Guid judgeId)
        //{
        //    var submission = await _submissionRepository.GetById(submissionId);

        //    if (submission == null)
        //        throw new Exception("Submission not found");

        //    var competitionId = submission.CompetitionId;

        //    var criteria = await _scoreRepository.GetCriteriaByCompetition(competitionId);

        //    var sheet = await _scoreRepository.GetScoreSheet(submissionId, judgeId);

        //    var items = sheet != null
        //        ? await _scoreRepository.GetScoreItems(sheet.JudgeScoreSheetId)
        //        : new List<JudgeScoreItem>();

        //    return criteria.Select(c =>
        //    {
        //        var item = items.FirstOrDefault(i => i.CriterionId == c.CriterionId);

        //        return new CriterionScoreDto
        //        {
        //            CriterionId = c.CriterionId,
        //            CriterionName = c.CriterionName,
        //            Description = c.Description,
        //            MaxScore = c.MaxScore,
        //            RawScore = item?.RawScore,
        //            Comment = item?.Comment
        //        };
        //    }).ToList();
        //}
        // =====================================================
        // 1. GET SCORE SHEET BY ASSIGNED JUDGE
        // =====================================================
        public async Task<List<CriterionScoreDto>> GetScoreSheet(Guid submissionId, Guid organizerUserId)
        {
            // 1. Lấy submission
            var submission = await _submissionRepository.GetById(submissionId);

            if (submission == null)
                throw new Exception("Submission not found");

            var competitionId = submission.CompetitionId;

            // 2. Kiểm tra xem organizer này có được assign chấm không
            var assignment = await _context.CompetitionOrganizerJudges
                .AsNoTracking()
                .FirstOrDefaultAsync(cj =>
                    cj.CompetitionId == competitionId &&
                    cj.OrganizerUserId == organizerUserId);

            if (assignment == null)
                throw new UnauthorizedAccessException("This organizer is not assigned to grade this competition.");

            // 3. Lấy tiêu chí của cuộc thi
            var criteria = await _scoreRepository.GetCriteriaByCompetition(competitionId);

            // 4. Lấy phiếu chấm của judge được assign (nếu đã finalize)
            var sheet = await _context.JudgeScoreSheets
                .AsNoTracking()
                .FirstOrDefaultAsync(js =>
                    js.SubmissionId == submissionId &&
                    js.JudgeUserId == organizerUserId &&
                    js.IsFinalized);

            var items = sheet != null
                ? await _context.JudgeScoreItems
                    .AsNoTracking()
                    .Where(i => i.JudgeScoreSheetId == sheet.JudgeScoreSheetId)
                    .ToListAsync()
                : new List<JudgeScoreItem>();

            // 5. Map sang DTO
            return criteria.Select(c =>
            {
                var item = items.FirstOrDefault(i => i.CriterionId == c.CriterionId);

                return new CriterionScoreDto
                {
                    CriterionId = c.CriterionId,
                    CriterionName = c.CriterionName,
                    Description = c.Description,
                    MaxScore = c.MaxScore,
                    RawScore = item?.RawScore,
                    Comment = item?.Comment
                };
            }).ToList();
        }

        // =====================================================
        // 2. GET SCORE PAGE
        // =====================================================
        public async Task<ScorePageDto> GetScorePage(Guid submissionId, Guid judgeId)
        {
            var submissionDetail = await _scoreRepository.GetScoreSubmissionDetail(submissionId);

            if (submissionDetail == null)
                throw new Exception("Submission not found");

            var scores = await GetScoreSheet(submissionId, judgeId);

            submissionDetail.AttachmentCount =
               (!string.IsNullOrEmpty(submissionDetail.SourceCodeUrl) ? 1 : 0) +
               (!string.IsNullOrEmpty(submissionDetail.DemoUrl) ? 1 : 0) +
               (!string.IsNullOrEmpty(submissionDetail.ArtifactPath) ? 1 : 0);

            return new ScorePageDto
            {
                scoreSubmissionDetail = submissionDetail,
                Scores = scores
            };
        }

        // =============================
        //  3. UC-38: GRADE SUBMISSION
        // =============================

        //public async Task<string> GradeSubmission(Guid submissionId, Guid judgeId, ScoreRequestDto request)
        //{
        //    if (request.Scores == null || request.Scores.Count == 0)
        //        throw new Exception("Score list cannot be empty");

        //    var submission = await _submissionRepository.GetById(submissionId);
        //    if (submission == null)
        //        throw new Exception("Submission not found");

        //    if (submission.StatusCode == null)
        //        throw new Exception("Invalid submission state");

        //    // LOCK: chỉ cho chấm 1 lần
        //    var existing = await _context.JudgeScoreSheets
        //        .FirstOrDefaultAsync(x =>
        //            x.SubmissionId == submissionId &&
        //            x.CompetitionId == submission.CompetitionId &&
        //            x.IsFinalized);

        //    if (existing != null)
        //        throw new Exception("Submission already graded. Locked.");

        //    var latestVersion = submission.SubmissionVersions
        //        .OrderByDescending(v => v.VersionNumber)
        //        .FirstOrDefault();

        //    if (latestVersion == null)
        //        throw new Exception("No version found");

        //    var criteria = await _scoreRepository.GetCriteriaByCompetition(submission.CompetitionId);

        //    using var transaction = await _context.Database.BeginTransactionAsync();

        //    try
        //    {
        //        decimal rawTotal = 0;
        //        decimal normalizedTotal = 0;

        //        var sheet = new JudgeScoreSheet
        //        {
        //            JudgeScoreSheetId = Guid.NewGuid(),
        //            CompetitionId = submission.CompetitionId,
        //            SubmissionId = submissionId,
        //            ScoredVersionId = latestVersion.SubmissionVersionId,
        //            JudgeUserId = judgeId,
        //            CreatedAt = DateTime.UtcNow,
        //            UpdatedAt = DateTime.UtcNow,
        //            IsFinalized = true,
        //            FinalizedAt = DateTime.UtcNow
        //        };

        //        await _context.JudgeScoreSheets.AddAsync(sheet);

        //        var items = new List<JudgeScoreItem>();

        //        foreach (var s in request.Scores)
        //        {
        //            var c = criteria.FirstOrDefault(x => x.CriterionId == s.CriterionId);
        //            if (c == null)
        //                throw new Exception("Criterion not found");

        //            if (s.RawScore < 0 || s.RawScore > c.MaxScore)
        //                throw new Exception($"{c.CriterionName} invalid");

        //            rawTotal += s.RawScore;
        //            normalizedTotal += (s.RawScore / c.MaxScore) * c.WeightPct;

        //            items.Add(new JudgeScoreItem
        //            {
        //                JudgeScoreItemId = Guid.NewGuid(),
        //                JudgeScoreSheetId = sheet.JudgeScoreSheetId,
        //                CriterionId = s.CriterionId,
        //                RawScore = s.RawScore,
        //                Comment = s.Comment,
        //                CreatedAt = DateTime.UtcNow
        //            });
        //        }

        //        sheet.RawTotalScore = rawTotal;
        //        sheet.NormalizedScore = normalizedTotal;

        //        await _context.JudgeScoreItems.AddRangeAsync(items);

        //        await _submissionRepository.UpdateSubmissionStatus(
        //            submissionId,
        //            SubmissionStatus.Graded.ToString()
        //        );

        //        await _context.SaveChangesAsync();
        //        await transaction.CommitAsync();

        //        return "Score saved successfully";
        //    }
        //    catch
        //    {
        //        await transaction.RollbackAsync();
        //        throw;
        //    }
        //}
        public enum ScoreSheetStatus
        {
            Draft,
            Finalized
        }

        public async Task<string> GradeSubmission(Guid submissionId, Guid judgeId, ScoreRequestDto request)
        {
            if (request?.Scores == null || request.Scores.Count == 0)
                throw new Exception("Score list cannot be empty");

            // =========================
            // GET SUBMISSION + COMPETITION
            // =========================
            var submission = await _submissionRepository.GetById(submissionId);
            if (submission == null)
                throw new Exception("Submission not found");

            var competition = await _context.Competitions
                .FirstOrDefaultAsync(x => x.CompetitionId == submission.CompetitionId);

            if (competition == null)
                throw new Exception("Competition not found");

            // =========================
            // CHECK JUDGE PERMISSION
            // =========================
            var isJudge = await _context.CompetitionOrganizerJudges
                .AnyAsync(x =>
                    x.CompetitionId == competition.CompetitionId &&
                    x.OrganizerUserId == judgeId);

            if (!isJudge)
                throw new Exception("You are not assigned as judge for this competition");

            // =========================
            // CHECK DUPLICATE SCORING
            // =========================
            var existing = await _context.JudgeScoreSheets
                .AnyAsync(x =>
                    x.SubmissionId == submissionId &&
                    x.JudgeUserId == judgeId);

            if (existing)
                throw new Exception("You already graded this submission");

            // =========================
            // GET LATEST VERSION
            // =========================
            var latestVersion = submission.SubmissionVersions
                .OrderByDescending(v => v.VersionNumber)
                .FirstOrDefault();

            if (latestVersion == null)
                throw new Exception("No version found");

            // =========================
            // GET CRITERIA
            // =========================
            var criteria = await _scoreRepository.GetCriteriaByCompetition(submission.CompetitionId);
            if (criteria == null || criteria.Count == 0)
                throw new Exception("No scoring criteria defined");

            // =========================
            // VALIDATE FULL CRITERIA
            // =========================
            if (request.Scores.Count != criteria.Count)
                throw new Exception("You must score all criteria");

            // =========================
            // VALIDATE DUPLICATE CRITERION
            // =========================
            if (request.Scores.Select(x => x.CriterionId).Distinct().Count() != request.Scores.Count)
                throw new Exception("Duplicate criteria detected");

            var criteriaDict = criteria.ToDictionary(x => x.CriterionId);

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                decimal rawTotal = 0;
                decimal normalizedTotal = 0;

                // =========================
                // CREATE JUDGE SCORE SHEET
                // =========================
                var sheet = new JudgeScoreSheet
                {
                    JudgeScoreSheetId = Guid.NewGuid(),
                    CompetitionId = submission.CompetitionId,
                    SubmissionId = submissionId,
                    ScoredVersionId = latestVersion.SubmissionVersionId,
                    JudgeUserId = judgeId,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    IsFinalized = true,
                    FinalizedAt = DateTime.UtcNow,
                    Status = ScoreSheetStatus.Finalized.ToString()
                };

                await _context.JudgeScoreSheets.AddAsync(sheet);

                var items = new List<JudgeScoreItem>();

                // =========================
                // LOOP SCORE ITEMS
                // =========================
                foreach (var s in request.Scores)
                {
                    if (!criteriaDict.TryGetValue(s.CriterionId, out var c))
                        throw new Exception("Criterion not found");

                    if (c.MaxScore <= 0)
                        throw new Exception($"Invalid MaxScore for {c.CriterionName}");

                    if (s.RawScore < 0 || s.RawScore > c.MaxScore)
                        throw new Exception($"{c.CriterionName} invalid");

                    rawTotal += s.RawScore;
                    normalizedTotal += (s.RawScore / c.MaxScore) * c.WeightPct;

                    items.Add(new JudgeScoreItem
                    {
                        JudgeScoreItemId = Guid.NewGuid(),
                        JudgeScoreSheetId = sheet.JudgeScoreSheetId,
                        CriterionId = s.CriterionId,
                        RawScore = s.RawScore,
                        Comment = s.Comment,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                sheet.RawTotalScore = rawTotal;
                sheet.NormalizedScore = normalizedTotal;

                await _context.JudgeScoreItems.AddRangeAsync(items);
                await _context.SaveChangesAsync();

                // =========================
                // UPDATE SUBMISSION STATUS IF ALL JUDGES HAVE SCORED
                // =========================
                var totalJudges = await _context.CompetitionOrganizerJudges
                    .CountAsync(x => x.CompetitionId == competition.CompetitionId);

                var gradedCount = await _context.JudgeScoreSheets
                    .CountAsync(x => x.SubmissionId == submissionId && x.IsFinalized);

                if (gradedCount == totalJudges)
                {
                    await _submissionRepository.UpdateSubmissionStatus(
                        submissionId,
                        SubmissionStatus.Graded.ToString()
                    );
                }

                // =========================
                // NOTE: OfficialScore is NOT calculated here
                // It will be calculated in FinalizeCompetitionAsync()
                // =========================

                await transaction.CommitAsync();

                return "Score submitted successfully";
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // =====================================================
        // 4. UPDATE SCORE 
        // =====================================================
        public async Task<string> UpdateScoreAsync(Guid submissionId, Guid judgeId, ScoreRequestDto request)
        {
            if (request.Scores == null || request.Scores.Count == 0)
                throw new Exception("Score list cannot be empty");

            var submission = await _submissionRepository.GetById(submissionId);
            if (submission == null)
                throw new Exception("Submission not found");

            var competition = await _context.Competitions
                .FirstOrDefaultAsync(x => x.CompetitionId == submission.CompetitionId);

            if (competition == null)
                throw new Exception("Competition not found");

            ValidateEvaluationMode(competition);

            if (competition.StatusCode != CompetitionStatusCode.StatusScored &&
                competition.StatusCode != CompetitionStatusCode.Result_Published)
                throw new Exception("Only allow update after finalized scored");

            var sheet = await _context.JudgeScoreSheets
                .FirstOrDefaultAsync(x =>
                    x.SubmissionId == submissionId &&
                    x.JudgeUserId == judgeId &&
                    x.IsFinalized);

            if (sheet == null)
                throw new Exception("Score sheet not found");

            var criteria = await _scoreRepository.GetCriteriaByCompetition(submission.CompetitionId);

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                decimal rawTotal = 0;
                decimal normalizedTotal = 0;
                var oldItems = _context.JudgeScoreItems
                    .Where(x => x.JudgeScoreSheetId == sheet.JudgeScoreSheetId);

                _context.JudgeScoreItems.RemoveRange(oldItems);

                var newItems = new List<JudgeScoreItem>();

                foreach (var s in request.Scores)
                {
                    var c = criteria.FirstOrDefault(x => x.CriterionId == s.CriterionId);
                    if (c == null)
                        throw new Exception("Criterion not found");

                    if (s.RawScore < 0 || s.RawScore > c.MaxScore)
                        throw new Exception($"{c.CriterionName} invalid");

                    rawTotal += s.RawScore;
                    normalizedTotal += (s.RawScore / c.MaxScore) * c.WeightPct;

                    newItems.Add(new JudgeScoreItem
                    {
                        JudgeScoreItemId = Guid.NewGuid(),
                        JudgeScoreSheetId = sheet.JudgeScoreSheetId,
                        CriterionId = s.CriterionId,
                        RawScore = s.RawScore,
                        Comment = s.Comment,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                await _context.JudgeScoreItems.AddRangeAsync(newItems);

                var previousTotalScore = sheet.RawTotalScore;
                sheet.RawTotalScore = rawTotal;
                sheet.NormalizedScore = normalizedTotal;
                sheet.UpdatedAt = DateTime.UtcNow;

                _context.JudgeScoreSheets.Update(sheet);

                await _context.SaveChangesAsync();
                await RecalculateOfficialScores(competition.CompetitionId, judgeId);

                await transaction.CommitAsync();

                // UC-48: Notify participant if competition published & score changed
                bool isPublished = competition.StatusCode == "RESULTS_PUBLISHED";

                if (isPublished && previousTotalScore != rawTotal)
                {
                    var participant = await _userRepository.GetUserByIdAsync(submission.CreatedByUserId);
                    var updatedBy = await _userRepository.GetUserByIdAsync(judgeId);

                    if (participant != null)
                    {
                        var payloads = new List<(Guid userId, Dictionary<string, string> data)>
                    {
                        (
                            participant.UserId,
                            new Dictionary<string, string>
                            {
                                ["UserName"] = participant.FullName ?? "User",
                                ["CompetitionName"] = competition.Title,
                                ["SubmissionId"] = submission.SubmissionId.ToString(),
                                ["PreviousScore"] = previousTotalScore.ToString("0.##"),
                                ["Score"] = rawTotal.ToString("0.##"),
                                ["UpdatedBy"] = updatedBy?.FullName ?? "Judge",
                                ["UpdatedAt"] = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm UTC"),
                                ["title"] = "Điểm số đã được cập nhật",
                                ["message"] = $"Điểm số của bạn cho <b>{competition.Title}</b> đã được cập nhật từ {previousTotalScore:0.##} lên {rawTotal:0.##}."
                            }
                        )
                    };

                        await _notificationService.NotifyBulkAsync(payloads, NotificationTypes.ScoreChanged);
                    }
                }

                    return "Updated & leaderboard recalculated successfully";
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // =====================================================
        // 5. UC-53: View My Competition Score Detail
        // =====================================================
        public async Task<List<MyCompetitionDto>> GetMyCompetitions(Guid userId)
        {
            return await _context.Competitions
                .Where(c => c.CompetitionParticipants
                    .Any(cp => cp.UserId == userId))
                .Select(c => new
                {
                    Competition = c,
                    BestScore = _context.OfficialScores
                        .Where(os => os.CompetitionId == c.CompetitionId
                                  && os.Submission.CreatedByUserId == userId
                                  && os.IsPublished)
                        .OrderByDescending(os => os.FinalScore)
                        .Select(os => new
                        {
                            os.FinalScore,
                            os.RankNumber
                        })
                        .FirstOrDefault()
                })
                .Select(x => new MyCompetitionDto
                {
                    CompetitionId = x.Competition.CompetitionId,
                    CompetitionCode = x.Competition.CompetitionCode,
                    Title = x.Competition.Title,
                    StatusCode = x.Competition.StatusCode,
                    ParticipationModeCode = x.Competition.ParticipationModeCode,
                    OpenAt = x.Competition.RegistrationOpenAt,
                    CloseAt = x.Competition.ClosedAt,

                    FinalScore = x.BestScore != null ? x.BestScore.FinalScore : null,
                    RankNumber = x.BestScore != null ? x.BestScore.RankNumber : null
                })
                .ToListAsync();
        }

        public async Task<MyCompetitionScoreDto?> GetMyCompetitionScore(Guid competitionId, Guid userId)
        {
            return await _scoreRepository.GetMyCompetitionScore(competitionId, userId);
        }

        // =====================================================
        // PRIVATE: RECALCULATE OFFICIAL SCORES
        // =====================================================
        private async Task RecalculateOfficialScores(Guid competitionId, Guid userId)
        {
            // LOAD COMPETITION
            var competition = await _context.Competitions
                .FirstOrDefaultAsync(x => x.CompetitionId == competitionId);

            if (competition == null)
                throw new Exception("Competition not found");

            ValidateEvaluationMode(competition);

            // LOAD SUBMISSIONS
            var submissions = await _context.Submissions
                .Where(x => x.CompetitionId == competitionId)
                .ToListAsync();

            // LOAD OFFICIAL SCORES
            var officialScores = await _context.OfficialScores
                .Where(x => x.CompetitionId == competitionId)
                .ToListAsync();

            // CREATE nếu chưa có
            if (officialScores.Count == 0)
            {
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

                officialScores = submissions.Select(s => new OfficialScore
                {
                    OfficialScoreId = Guid.NewGuid(),
                    CompetitionId = competitionId,
                    SubmissionId = s.SubmissionId,
                    ScoredVersionId = latestVersions[s.SubmissionId],

                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    UpdatedByUserId = userId
                }).ToList();

                await _context.OfficialScores.AddRangeAsync(officialScores);
                await _context.SaveChangesAsync(); 
            }

            // =========================
            // LOAD JUDGE SCORE
            // =========================
            var judgeLookup = await _context.JudgeScoreSheets
                .Where(x => x.CompetitionId == competitionId && x.IsFinalized)
                .GroupBy(x => x.SubmissionId)
                .Select(g => new
                {
                    SubmissionId = g.Key,
                    AvgRaw = g.Average(x => x.RawTotalScore),
                    AvgScore = g.Average(x => x.NormalizedScore)
                })
                .ToDictionaryAsync(x => x.SubmissionId);

            // =========================
            // LOAD LIKE
            // =========================
            var likeDict = await _context.SubmissionLikes
                .Where(x => x.CompetitionId == competitionId && x.IsActive)
                .GroupBy(x => x.SubmissionId)
                .Select(g => new
                {
                    SubmissionId = g.Key,
                    Count = g.Count()
                })
                .ToDictionaryAsync(x => x.SubmissionId, x => x.Count);

            var maxLike = likeDict.Count > 0 ? likeDict.Values.Max() : 0;

            // =========================
            // CALCULATE
            // =========================
            foreach (var score in officialScores)
            {
                if (!judgeLookup.ContainsKey(score.SubmissionId))
                    continue;

                var judge = judgeLookup[score.SubmissionId];
                var like = likeDict.GetValueOrDefault(score.SubmissionId, 0);

                score.OrganizerRawScore = judge.AvgRaw;
                score.OrganizerNormalizedScore = judge.AvgScore;

                score.LikeCount = like;
                score.LikeNormalizedScore = maxLike == 0
                    ? 0
                    : (decimal)like / maxLike * 100;

                score.FinalScore = CalculateFinalScore(
                    competition.EvaluationModeCode,
                    score.OrganizerNormalizedScore,
                    score.LikeNormalizedScore,
                    competition.OrganizerWeightPct,
                    competition.LikeWeightPct
                );

                score.UpdatedAt = DateTime.UtcNow;
                score.UpdatedByUserId = userId;
            }

            // =========================
            // RANK
            // =========================
            var ranked = officialScores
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

            _context.OfficialScores.UpdateRange(officialScores);

            await _context.SaveChangesAsync();
        }

        // =========================
        // HELPER
        // =========================
        private void ValidateEvaluationMode(Competition competition)
        {
            switch (competition.EvaluationModeCode)
            {
                case EvaluationMode.WEIGHTED:
                    if (competition.OrganizerWeightPct + competition.LikeWeightPct != 100)
                        throw new Exception("Weight must = 100");
                    break;

                case EvaluationMode.ORGANIZER_ONLY:
                    if (competition.OrganizerWeightPct != 100)
                        throw new Exception("Invalid ORGANIZER_ONLY");
                    break;

                case EvaluationMode.LIKE_ONLY:
                    if (competition.LikeWeightPct != 100)
                        throw new Exception("Invalid LIKE_ONLY");
                    break;

                default:
                    throw new Exception("Invalid mode");
            }
        }

        private static decimal CalculateFinalScore(
            string evaluationMode,
            decimal organizerScore,
            decimal likeScore,
            decimal organizerWeight,
            decimal likeWeight)
        {
            var result = evaluationMode switch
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

            return Math.Round(result, 2);
        }
    }
}