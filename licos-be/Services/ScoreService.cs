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

        public async Task<string> GradeSubmission(Guid submissionId, Guid judgeId, ScoreRequestDto request)
        {
            var sheet = new JudgeScoreSheet
            {
                JudgeScoreSheetId = Guid.NewGuid(),
                SubmissionId = submissionId,
                JudgeUserId = judgeId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _scoreRepository.SaveScoreSheet(sheet);

            var items = request.Scores.Select(s => new JudgeScoreItem
            {
                JudgeScoreItemId = Guid.NewGuid(),
                JudgeScoreSheetId = sheet.JudgeScoreSheetId,
                CriterionId = s.CriterionId,
                RawScore = s.RawScore,
                Comment = s.Comment,
                CreatedAt = DateTime.UtcNow
            }).ToList();

            await _scoreRepository.SaveScoreItems(items);

            await _submissionRepository.UpdateSubmissionStatus(submissionId, "GRADED");

            return "Score saved successfully.";
        }
    }
}