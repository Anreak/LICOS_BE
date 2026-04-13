using licos_be.DTOs.ScoreFinalize;
using licos_be.DTOs.Leaderboard;

namespace licos_be.Interfaces.IServices
{
    public interface IScoreFinalizationService
    {
        // =========================
        // PREVIEW (Organizer)
        // =========================
        Task<FinalizePreviewDto> GetFinalizePreviewAsync(Guid competitionId);
        Task<List<LeaderboardDto>> GetLeaderboardPreviewAsync(Guid competitionId, string? search);
        Task<SubmissionDetailScoreDto?> GetSubmissionDetailScore(Guid submissionId);
        // =========================
        // SCORE FINALIZE FLOW
        // =========================
        Task<string> FinalizeScoreAndRankAsync(Guid competitionId, Guid finalizedByUserId);
        
    }
}
