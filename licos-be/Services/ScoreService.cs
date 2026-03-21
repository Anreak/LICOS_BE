using licos_be.DTOs.Score;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Models;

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

        //    public async Task<string> GradeSubmission(Guid submissionId, Guid judgeId, ScoreRequestDto request)
        //    {
        //        var criteria = await _scoreRepository.GetCriteriaByCompetition(request.CompetitionId);

        //        decimal rawTotal = 0;
        //        decimal normalizedTotal = 0;

        //        var sheet = new JudgeScoreSheet
        //        {
        //            JudgeScoreSheetId = Guid.NewGuid(),
        //            CompetitionId = request.CompetitionId,
        //            SubmissionId = submissionId,
        //            ScoredVersionId = request.ScoredVersionId,
        //            JudgeUserId = judgeId,
        //            CreatedAt = DateTime.UtcNow,
        //            UpdatedAt = DateTime.UtcNow,
        //            IsFinalized = true
        //        };

        //        await _scoreRepository.SaveScoreSheet(sheet);

        //        var items = new List<JudgeScoreItem>();

        //        foreach (var s in request.Scores)
        //        {
        //            var criterion = criteria.FirstOrDefault(c => c.CriterionId == s.CriterionId);

        //            if (criterion == null)
        //                throw new Exception("Criterion not found");

        //            // Validate điểm không vượt max
        //            if (s.RawScore > criterion.MaxScore)
        //            {
        //                throw new Exception($"{criterion.CriterionName} cannot exceed {criterion.MaxScore}");
        //            }

        //            // cộng raw score
        //            rawTotal += s.RawScore;

        //            // tính weighted score
        //            var weightedScore = (s.RawScore / criterion.MaxScore) * criterion.WeightPct;

        //            normalizedTotal += weightedScore;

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
        //        sheet.FinalizedAt = DateTime.UtcNow;

        //        await _scoreRepository.SaveScoreItems(items);
        //        await _scoreRepository.UpdateScoreSheet(sheet);

        //        await _submissionRepository.UpdateSubmissionStatus(submissionId, "GRADED");

        //        return "Score saved successfully.";
        //    }
        //}
        public async Task<string> GradeSubmission(Guid submissionId, Guid judgeId, ScoreRequestDto request)
        {
            // Lấy submission từ repository
            var submission = await _submissionRepository.GetById(submissionId);
            if (submission == null)
                throw new Exception("Submission not found");

            // Lấy phiên bản mới nhất của submission
            var latestVersion = submission.SubmissionVersions
                 .Where(v => v.SubmissionId == submissionId)
                .OrderByDescending(v => v.SubmissionVersionId)
                .FirstOrDefault();

            if (latestVersion == null)
                throw new Exception("No submission version found for this submission.");

            var criteria = await _scoreRepository.GetCriteriaByCompetition(submission.CompetitionId);

            decimal rawTotal = 0;
            decimal normalizedTotal = 0;

            // Tạo JudgeScoreSheet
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

                // Validate điểm không vượt max
                if (s.RawScore > criterion.MaxScore)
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

            await _submissionRepository.UpdateSubmissionStatus(submissionId, "GRADED");

            return "Score saved successfully.";
        }
    }
}