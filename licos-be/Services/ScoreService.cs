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

        //public async Task<string> GradeSubmission(Guid submissionId, Guid judgeId, ScoreRequestDto request)
        //{
        //    var sheet = new JudgeScoreSheet
        //    {
        //        JudgeScoreSheetId = Guid.NewGuid(),
        //        SubmissionId = submissionId,
        //        JudgeUserId = judgeId,
        //        CreatedAt = DateTime.UtcNow,
        //        UpdatedAt = DateTime.UtcNow
        //    };

        //    await _scoreRepository.SaveScoreSheet(sheet);

        //    var items = request.Scores.Select(s => new JudgeScoreItem
        //    {
        //        JudgeScoreItemId = Guid.NewGuid(),
        //        JudgeScoreSheetId = sheet.JudgeScoreSheetId,
        //        CriterionId = s.CriterionId,
        //        RawScore = s.RawScore,
        //        Comment = s.Comment,
        //        CreatedAt = DateTime.UtcNow
        //    }).ToList();

        //    await _scoreRepository.SaveScoreItems(items);

        //    await _submissionRepository.UpdateSubmissionStatus(submissionId, "GRADED");

        //    return "Score saved successfully.";
        //}

        public async Task<string> GradeSubmission(Guid submissionId, Guid judgeId, ScoreRequestDto request)
        {
            var criteria = await _scoreRepository.GetCriteriaByCompetition(request.CompetitionId);

            decimal rawTotal = 0;
            decimal normalizedTotal = 0;

            var sheet = new JudgeScoreSheet
            {
                JudgeScoreSheetId = Guid.NewGuid(),
                CompetitionId = request.CompetitionId,
                SubmissionId = submissionId,
                ScoredVersionId = request.ScoredVersionId,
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

                // cộng raw score
                rawTotal += s.RawScore;

                // tính weighted score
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