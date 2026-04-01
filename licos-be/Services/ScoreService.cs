using licos_be.DTOs.Score;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Models;
using licos_be.Constants;

namespace licos_be.Services
{
    public class ScoreService : IScoreService
    {
        private readonly IScoreRepository _scoreRepository;
        private readonly ISubmissionRepository _submissionRepository;

        public ScoreService(
            IScoreRepository scoreRepository,
            ISubmissionRepository submissionRepository)
        {
            _scoreRepository = scoreRepository;
            _submissionRepository = submissionRepository;
        }

        public async Task<List<CriterionScoreDto>> GetScoreSheet(Guid submissionId, Guid judgeId)
        {
            var submission = await _submissionRepository.GetById(submissionId);

            if (submission == null)
                throw new Exception("Submission not found");

            var competitionId = submission.CompetitionId;

            var criteria = await _scoreRepository.GetCriteriaByCompetition(competitionId);

            var sheet = await _scoreRepository.GetScoreSheet(submissionId, judgeId);

            var items = sheet != null
                ? await _scoreRepository.GetScoreItems(sheet.JudgeScoreSheetId)
                : new List<JudgeScoreItem>();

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
        public async Task<string> GradeSubmission(Guid submissionId, Guid judgeId, ScoreRequestDto request)
        {
            if (request.Scores == null || !request.Scores.Any())
                throw new Exception("Score list cannot be empty");

            // Lay submission tu repository
            var submission = await _submissionRepository.GetById(submissionId);
            if (submission == null)
                throw new Exception("Submission not found");

            var status = submission.StatusCode?.Trim();

            if (string.IsNullOrEmpty(status))
                throw new Exception("Submission has no status");

            if (status.Equals(SubmissionStatus.Graded.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                throw new Exception("Submission already graded");
            }

            // Version submission 
            var latestVersion = submission.SubmissionVersions
                 .Where(v => v.SubmissionId == submissionId)
                .OrderByDescending(v => v.VersionNumber)
                .FirstOrDefault();

            var criteria = await _scoreRepository.GetCriteriaByCompetition(submission.CompetitionId);

            using var transaction = await _scoreRepository.BeginTransactionAsync();

            try
            {
                decimal rawTotal = 0;
                decimal normalizedTotal = 0;

                // Create JudgeScoreSheet
                var sheet = new JudgeScoreSheet
                {
                    JudgeScoreSheetId = Guid.NewGuid(),
                    CompetitionId = submission.CompetitionId,
                    SubmissionId = submissionId,
                    ScoredVersionId = latestVersion.SubmissionVersionId, 
                    JudgeUserId = judgeId,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    IsFinalized = true
                };

                await _scoreRepository.SaveScoreSheet(sheet);

                var items = new List<JudgeScoreItem>();

                foreach (var s in request.Scores)
                {
                    var criterion = criteria.FirstOrDefault(c => c.CriterionId == s.CriterionId);
                    if (criterion == null)
                        throw new Exception("Criterion not found");

                    // Validate Score
                    if (s.RawScore < 0 || s.RawScore > criterion.MaxScore)
                    {
                        throw new Exception($"{criterion.CriterionName} cannot exceed {criterion.MaxScore}");
                    }

                    rawTotal += s.RawScore;
                    var weightedScore = (s.RawScore / criterion.MaxScore) * criterion.WeightPct;
                    normalizedTotal += weightedScore;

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
                sheet.FinalizedAt = DateTime.UtcNow;

                await _scoreRepository.SaveScoreItems(items);
                await _scoreRepository.UpdateScoreSheet(sheet);

                await _submissionRepository.UpdateSubmissionStatus(
                 submissionId,
                 SubmissionStatus.Graded.ToString()
                );

                await transaction.CommitAsync();
                return "Score saved successfully.";
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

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

        //UC-53:
        public async Task<List<MyCompetitionDto>> GetMyCompetitions(Guid userId)
        {
            var competitions = await _scoreRepository.GetMyCompetitions(userId);

            return competitions.Select(c => new MyCompetitionDto
            {
                CompetitionId = c.CompetitionId,
                CompetitionCode = c.CompetitionCode,
                Title = c.Title,
                StatusCode = c.StatusCode,
                ParticipationModeCode = c.ParticipationModeCode,
                OpenAt = c.RegistrationOpenAt,
                CloseAt = c.ClosedAt
            }).ToList();
        }

        public async Task<MyCompetitionScoreDto?> GetMyCompetitionScore(Guid competitionId, Guid userId)
        {
            return await _scoreRepository.GetMyCompetitionScore(competitionId, userId);
        }

        public async Task<string> UpdateScoreAsync(Guid submissionId, Guid judgeId, ScoreRequestDto request)
        {
            if (request.Scores == null || !request.Scores.Any())
                throw new Exception("Danh sách điểm không được để trống");

            var submission = await _submissionRepository.GetById(submissionId);
            if (submission == null)
                throw new Exception("Bài nộp không tồn tại");

            var latestVersion = submission.SubmissionVersions
                .OrderByDescending(v => v.VersionNumber)
                .FirstOrDefault();

            if (latestVersion == null)
                throw new Exception("Submission chưa có version");

            var criteria = await _scoreRepository.GetCriteriaByCompetition(submission.CompetitionId);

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
                    IsFinalized = true
                };

                await _scoreRepository.SaveScoreSheet(sheet);

                var items = new List<JudgeScoreItem>();

                foreach (var s in request.Scores)
                {
                    var criterion = criteria.FirstOrDefault(c => c.CriterionId == s.CriterionId);
                    if (criterion == null)
                        throw new Exception($"Tiêu chí {s.CriterionId} không tồn tại");

                    if (s.RawScore < 0 || s.RawScore > criterion.MaxScore)
                        throw new Exception($"{criterion.CriterionName} không hợp lệ");

                    rawTotal += s.RawScore;
                    normalizedTotal += (s.RawScore / criterion.MaxScore) * criterion.WeightPct;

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
                sheet.FinalizedAt = DateTime.UtcNow;

                await _scoreRepository.SaveScoreItems(items);
                await _scoreRepository.UpdateScoreSheet(sheet);

                await _submissionRepository.UpdateSubmissionStatus(
                 submissionId,
                 SubmissionStatus.Graded.ToString()
                );

                await transaction.CommitAsync();

                return "Score updated successfully";
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}