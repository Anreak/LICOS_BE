using licos_be.DTOs.Finalize;
using  licos_be.DTOs.Leaderboard;
namespace licos_be.Interfaces.IServices
{
    public interface IFinalizeCompetitionService
    {
        // =========================
        // PREVIEW (Organizer)
        // =========================
        Task<FinalizePreviewDto> GetFinalizePreviewAsync(Guid competitionId);
        Task<List<LeaderboardDto>> GetLeaderboardPreviewAsync(Guid competitionId, string? search);

        // =========================
        // FINALIZE FLOW
        // =========================
        Task FinalizeCompetitionAsync(Guid competitionId, Guid finalizedByUserId);
        Task PublishResultsAsync(Guid competitionId, Guid userId);

        // =========================
        // PUBLIC (User)
        // =========================
        Task<List<OfficialLeaderboardDto>> GetPublicLeaderboardAsync(Guid competitionId, string? search);
    }
}
