using licos_be.DTOs.Score;
using licos_be.Models;
using Microsoft.EntityFrameworkCore.Storage;

namespace licos_be.Interfaces.IRepositories
{
    public interface IScoreRepository
    {
        // =========================
        // TRANSACTION
        // =========================
        Task<IDbContextTransaction> BeginTransactionAsync();

        // =========================
        // SCORE SHEET (Judge)
        // =========================
        Task SaveScoreSheet(JudgeScoreSheet sheet);
        Task UpdateScoreSheet(JudgeScoreSheet sheet);

        Task<JudgeScoreSheet?> GetScoreSheet(Guid submissionId, Guid judgeId);
        Task<JudgeScoreSheet?> GetJudgeScoreSheet(Guid submissionId, Guid competitionId);

        // =========================
        // SCORE ITEMS
        // =========================
        Task SaveScoreItems(List<JudgeScoreItem> items);
        Task<List<JudgeScoreItem>> GetScoreItems(Guid sheetId);
        Task DeleteScoreItems(Guid sheetId);

        // =========================
        // CRITERIA
        // =========================
        Task<List<ScoringCriterion>> GetCriteriaByCompetition(Guid competitionId);

        // =========================
        // SUBMISSION DETAIL
        // =========================
        Task<ScoreSubmissionDetailDto?> GetScoreSubmissionDetail(Guid submissionId);
        Task<List<JudgeGradingStatusDto>> GetJudgeGradingStatus(Guid submissionId, Guid competitionId);

        // =========================
        // USER / COMPETITION SCORE
        // =========================
        Task<List<Competition>> GetMyCompetitions(Guid userId);
        Task<MyCompetitionScoreDto?> GetMyCompetitionScore(Guid competitionId, Guid userId);
    }
}
