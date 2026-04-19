using licos_be.DTOs.Leaderboard;

namespace licos_be.Interfaces.IServices
{
    public interface IPublishResultService
    {
        // =========================
        // PUBLISH RESULT FLOW (Organizer)
        // =========================
        Task PublishResultsAsync(Guid competitionId, Guid userId);

        // =========================
        // PUBLIC (User)
        // =========================
        Task<PublicLeaderboardResponseDto> GetPublicLeaderboardAsync(Guid competitionId, string? search, int page = 1, int pageSize = 10);
    }
}
