using  licos_be.DTOs.Leaderboard;
namespace licos_be.Interfaces.IServices
{
    public interface IFinalizeCompetitionService
    {
        Task<object> GetFinalizePreview(Guid competitionId);
        Task FinalizeCompetitionAsync(Guid competitionId, Guid finalizedByUserId);

        Task<List<LeaderboardDto>> GetLeaderboardPreview(Guid competitionId, string? search);

        Task PublishResultsAsync(Guid competitionId, Guid userId);
        Task<List<OfficialLeaderboardDto>> GetPublicLeaderboardAsync(Guid competitionId, string? search);
    }
}
