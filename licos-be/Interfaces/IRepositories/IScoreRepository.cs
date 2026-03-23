using licos_be.DTOs.Score;
using licos_be.Models;

namespace licos_be.Interfaces.IRepositories
{
    public interface IScoreRepository
    {
        Task SaveScoreSheet(JudgeScoreSheet sheet);

        Task SaveScoreItems(List<JudgeScoreItem> items);

        Task UpdateScoreSheet(JudgeScoreSheet sheet);

        Task<List<ScoringCriterion>> GetCriteriaByCompetition(Guid competitionId);

        Task<JudgeScoreSheet?> GetScoreSheet(Guid submissionId, Guid judgeId);

        Task<List<JudgeScoreItem>> GetScoreItems(Guid sheetId);
        Task<ScoreSubmissionDetailDto?> GetScoreSubmissionDetail(Guid submissionId);

    }
}
