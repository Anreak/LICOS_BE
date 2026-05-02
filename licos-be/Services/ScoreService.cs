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
        // 1. GET SCORE SHEET BY ASSIGNED JUDGEScore list cannot be empty"
        // =====================================================
        public async Task<List<CriterionScoreDto>> GetScoreSheet(Guid submissionId, Guid organizerUserId)
        {
            // 1. Lấy submission
            var submission = await _submissionRepository.GetById(submissionId);

            if (submission == null)
                throw new Exception("Không tìm thấy bài dự thi");

            var competitionId = submission.CompetitionId;

            // 2. Kiểm tra xem organizer này có được assign chấm không
            var assignment = await _context.CompetitionOrganizerJudges
                .AsNoTracking()
                .FirstOrDefaultAsync(cj =>
                    cj.CompetitionId == competitionId &&
                    cj.OrganizerUserId == organizerUserId);

            if (assignment == null)
                throw new Exception("Bạn không được phân công làm giám khảo cho cuộc thi này");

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
                throw new Exception("Không tìm thấy bài dự thi");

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

        public async Task<List<JudgeGradingStatusDto>> GetJudgeGradingStatus(Guid submissionId)
        {
            var submission = await _context.Submissions
                .FirstOrDefaultAsync(x => x.SubmissionId == submissionId);

            if (submission == null)
                throw new Exception("Submission not found");

            return await _scoreRepository.GetJudgeGradingStatus(
                submission.SubmissionId,
                submission.CompetitionId
            );
        }

        public async Task<Guid> GetCompetitionIdBySubmission(Guid submissionId)
        {
            return await _context.Submissions
                .Where(x => x.SubmissionId == submissionId)
                .Select(x => x.CompetitionId)
                .FirstAsync();
        }
        // =============================
        //  3. UC-38: GRADE SUBMISSION
        // =============================     
        public async Task<string> GradeSubmission(Guid submissionId, Guid judgeId, ScoreRequestDto request)
        {        

            var submission = await _submissionRepository.GetById(submissionId);
            if (submission == null)
                throw new Exception("Không tìm thấy bài dự thi");

            var isBlocked = await _context.CompetitionParticipants
                 .AnyAsync(p =>
                     p.CompetitionId == submission.CompetitionId &&
                     (
                         p.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified ||
                         p.RegistrationStatusCode == ParticipantRegistrationStatus.Withdrawn
                     ) &&
                     (
                         // CASE 1: Individual
                         p.UserId == submission.CreatedByUserId ||

                         // CASE 2: Team → match qua TeamMembers
                         (submission.TeamId != null &&
                          _context.TeamMembers
                             .Any(tm =>
                                 tm.TeamId == submission.TeamId &&
                                 tm.State &&
                                 tm.UserId == p.UserId))
                     )
                 );

            if (isBlocked)
            {
                throw new InvalidOperationException(
                    "Bài thi thuộc đội đã bị loại hoặc đã rút khỏi cuộc thi, không thể chấm điểm"
                );
            }

            var competition = await _context.Competitions
                .FirstOrDefaultAsync(x => x.CompetitionId == submission.CompetitionId);

            if (competition == null)
                throw new Exception("Không tìm thấy cuộc thi");
            if (competition.EvaluationModeCode == "LIKE_ONLY")
            {
                throw new InvalidOperationException("Cuộc thi này chỉ cho phép bình chọn (LIKE), không thể chấm điểm");
            }

            if (competition.StatusCode == CompetitionStatusCode.StatusResultsPublished)
                throw new InvalidOperationException("Kết quả đã được công bố, không thể chấm điểm thêm");

            if (competition.SubmissionCloseAt == default)
                throw new Exception("Thời gian kết thúc nộp bài chưa được đặt");

            if (DateTime.UtcNow < competition.SubmissionCloseAt)
                throw new InvalidOperationException("Bạn chỉ có thể chấm điểm sau khi kết thúc nộp bài");

            if (competition.StatusCode == CompetitionStatusCode.Closed)
                throw new InvalidOperationException("Cuộc thi đã đóng");          

            var isJudge = await _context.CompetitionOrganizerJudges
                .AnyAsync(x =>
                    x.CompetitionId == competition.CompetitionId &&
                    x.OrganizerUserId == judgeId);

            if (!isJudge)
                throw new Exception("Bạn không được phân công làm giám khảo cho cuộc thi này");

            if (request?.Scores == null || request.Scores.Count == 0)
                throw new Exception("Danh sách điểm không được để trống");

            var existing = await _context.JudgeScoreSheets
                .AnyAsync(x =>
                    x.SubmissionId == submissionId &&
                    x.JudgeUserId == judgeId);

            if (existing)
                throw new Exception("Bạn đã chấm điểm bài dự thi này");

            var latestVersion = submission.SubmissionVersions
                .OrderByDescending(v => v.VersionNumber)
                .FirstOrDefault();

            if (latestVersion == null)
                throw new Exception("Không tìm thấy phiên bản nào");

            var criteria = await _scoreRepository.GetCriteriaByCompetition(submission.CompetitionId);
            if (criteria == null || criteria.Count == 0)
                throw new Exception("Chưa có tiêu chí chấm điểm nào");
            if (request.Scores.Count != criteria.Count)
                throw new Exception("Bạn phải chấm điểm tất cả các tiêu chí");
            if (request.Scores.Any(s => s.RawScore == null))
                throw new Exception("Bạn phải chấm điểm tất cả các tiêu chí");

            if (request.Scores.Select(x => x.CriterionId).Distinct().Count() != request.Scores.Count)
                throw new Exception("Phát hiện tiêu chí trùng lặp");

            var criteriaDict = criteria.ToDictionary(x => x.CriterionId);

            using var transaction = await _scoreRepository.BeginTransactionAsync();

            try
            {
                decimal rawTotal = 0;
                decimal normalizedTotal = 0;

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
                    FinalizedAt = DateTime.UtcNow
                };             

                var items = new List<JudgeScoreItem>();

   
                foreach (var s in request.Scores)
                {
                    if (!criteriaDict.TryGetValue(s.CriterionId, out var c))
                        throw new Exception("Không tìm thấy tiêu chí");

                    if (c.MaxScore <= 0)
                        throw new Exception($"Giá trị MaxScore không hợp lệ cho {c.CriterionName}");

                    var score = s.RawScore ?? throw new Exception("Bạn phải chấm điểm tất cả các tiêu chí");

                    if (score < 0 || score > c.MaxScore)
                        throw new Exception($"{c.CriterionName} không hợp lệ");

                    rawTotal += score;
                    normalizedTotal += (score / c.MaxScore) * c.WeightPct;

                    items.Add(new JudgeScoreItem
                    {
                        JudgeScoreItemId = Guid.NewGuid(),
                        JudgeScoreSheetId = sheet.JudgeScoreSheetId,
                        CriterionId = s.CriterionId,
                        RawScore = score,
                        Comment = s.Comment,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                await _context.JudgeScoreSheets.AddAsync(sheet);
                await _context.JudgeScoreItems.AddRangeAsync(items);               

                sheet.RawTotalScore = rawTotal;
                sheet.NormalizedScore = normalizedTotal;

                await _context.SaveChangesAsync();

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

                await transaction.CommitAsync();

                return "Gửi điểm thành công";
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
                throw new Exception("Danh sách điểm không được để trống");

            var submission = await _submissionRepository.GetById(submissionId);
            if (submission == null)
                throw new Exception("Không tìm thấy bài dự thi");
            var competition = await _context.Competitions
                .FirstOrDefaultAsync(x => x.CompetitionId == submission.CompetitionId);

            if (competition == null)
                throw new Exception("Không tìm thấy cuộc thi");

            if (competition.StatusCode == CompetitionStatusCode.Closed)
                throw new InvalidOperationException("Cuộc thi đã đóng");

            var isJudge = await _context.CompetitionOrganizerJudges
                .AnyAsync(x =>
                    x.CompetitionId == competition.CompetitionId &&
                    x.OrganizerUserId == judgeId);

            if (!isJudge)
                throw new Exception("Bạn không được phân công làm giám khảo");

            ValidateEvaluationMode(competition);

            var sheet = await _context.JudgeScoreSheets
                .FirstOrDefaultAsync(x =>
                    x.SubmissionId == submissionId &&
                    x.JudgeUserId == judgeId &&
                    x.IsFinalized);

            if (sheet == null)
                throw new Exception("Không tìm thấy bảng điểm");

            var criteria = await _scoreRepository.GetCriteriaByCompetition(submission.CompetitionId);

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                decimal rawTotal = 0;
                decimal normalizedTotal = 0;
                var oldItems = await _context.JudgeScoreItems
                    .Where(x => x.JudgeScoreSheetId == sheet.JudgeScoreSheetId)
                    .ToListAsync();

                var previousTotalScore = sheet.RawTotalScore;
                var previousScoreByCriterion = oldItems
                    .GroupBy(x => x.CriterionId)
                    .ToDictionary(g => g.Key, g => g.Last().RawScore);

                var hasScoreChanged = request.Scores.Any(s =>
                    !s.RawScore.HasValue ||
                    !previousScoreByCriterion.TryGetValue(s.CriterionId, out var previousScore) ||
                    previousScore != s.RawScore.Value);

                _context.JudgeScoreItems.RemoveRange(oldItems);

                var newItems = new List<JudgeScoreItem>();

                foreach (var s in request.Scores)
                {
                    var c = criteria.FirstOrDefault(x => x.CriterionId == s.CriterionId);
                    if (c == null)
                        throw new Exception("Không tìm thấy tiêu chí");

                    var score = s.RawScore ?? throw new Exception("Bạn phải chấm điểm tất cả các tiêu chí");

                    if (score < 0 || score > c.MaxScore)
                        throw new Exception($"{c.CriterionName} không hợp lệ");

                    rawTotal += score;
                    normalizedTotal += (score / c.MaxScore) * c.WeightPct;

                    newItems.Add(new JudgeScoreItem
                    {
                        JudgeScoreItemId = Guid.NewGuid(),
                        JudgeScoreSheetId = sheet.JudgeScoreSheetId,
                        CriterionId = s.CriterionId,
                        RawScore = score,
                        Comment = s.Comment,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                await _context.JudgeScoreItems.AddRangeAsync(newItems);

                sheet.RawTotalScore = rawTotal;
                sheet.NormalizedScore = normalizedTotal;
                sheet.UpdatedAt = DateTime.UtcNow;

                _context.JudgeScoreSheets.Update(sheet);

                await _context.SaveChangesAsync();
                await RecalculateOfficialScores(competition.CompetitionId, judgeId);

                await transaction.CommitAsync();

                if (hasScoreChanged)
                {
                    var updatedBy = await _userRepository.GetUserByIdAsync(judgeId);
                    var receiverIds = new List<Guid>();

                    if (submission.TeamId.HasValue)
                    {
                        receiverIds = await _context.TeamMembers
                            .Where(x => x.TeamId == submission.TeamId.Value && x.State)
                            .Select(x => x.UserId)
                            .Distinct()
                            .ToListAsync();
                    }

                    if (receiverIds.Count == 0)
                    {
                        receiverIds.Add(submission.CreatedByUserId);
                    }

                    var payloads = new List<(Guid userId, Dictionary<string, string> data)>();

                    foreach (var receiverId in receiverIds.Distinct())
                    {
                        var receiver = await _userRepository.GetUserByIdAsync(receiverId);
                        if (receiver == null)
                            continue;

                        payloads.Add((
                            receiver.UserId,
                            new Dictionary<string, string>
                            {
                                ["UserName"] = receiver.FullName ?? "Người dùng",
                                ["CompetitionName"] = competition.Title,
                                ["SubmissionId"] = submission.SubmissionId.ToString(),
                                ["PreviousScore"] = previousTotalScore.ToString("0.##"),
                                ["Score"] = rawTotal.ToString("0.##"),
                                ["UpdatedBy"] = updatedBy?.FullName ?? "Giám khảo",
                                ["UpdatedAt"] = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm UTC"),
                                ["title"] = "Điểm số đã được cập nhật",
                                ["message"] = $"Điểm số của bạn cho {competition.Title} đã được cập nhật."
                            }
                        ));
                    }

                    if (payloads.Count > 0)
                    {
                        await _notificationService.NotifyBulkAsync(payloads, NotificationTypes.ScoreChanged);
                    }

                }
                return "Cập nhật thành công & bảng xếp hạng đã được tính lại";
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
                    .Any(cp => cp.UserId == userId
                    && cp.RegistrationStatusCode != ParticipantRegistrationStatus.Disqualified
                    && cp.RegistrationStatusCode != ParticipantRegistrationStatus.Withdrawn))
                .Select(c => new
                {
                    Competition = c,
                    BestScore = _context.OfficialScores
                        .Where(os => os.CompetitionId == c.CompetitionId
                                  && os.IsPublished
                                  && (
                                      os.Submission.CreatedByUserId == userId
                                      || (os.Submission.TeamId != null
                                          && os.Submission.Team.TeamMembers.Any(tm =>
                                              tm.UserId == userId && tm.State))
                                  ))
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
                throw new Exception("Không tìm thấy cuộc thi");

            if (competition.StatusCode == CompetitionStatusCode.Closed)
                return; 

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
                        throw new Exception("Tổng trọng số phải bằng 100");
                    break;

                case EvaluationMode.ORGANIZER_ONLY:
                    if (competition.OrganizerWeightPct != 100)
                        throw new Exception("Trọng số của tổ chức không hợp lệ");
                    break;

                case EvaluationMode.LIKE_ONLY:
                    if (competition.LikeWeightPct != 100)
                        throw new Exception("Trọng số của lượt thích không hợp lệ");
                    break;

                default:
                    throw new Exception("Chế độ đánh giá không hợp lệ");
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

                _ => throw new Exception("Chế độ đánh giá không hợp lệ")
            };

            return Math.Round(result, 2);
        }
    }
}
