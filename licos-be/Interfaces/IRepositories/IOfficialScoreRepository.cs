using licos_be.Models;

namespace licos_be.Interfaces.IRepositories
{
    public interface IOfficialScoreRepository
    {
        // =========================
        // QUERY
        // =========================
        Task<List<OfficialScore>> GetByCompetitionIdAsync(Guid competitionId);

        // =========================
        // COMMAND
        // =========================
        Task UpdateRangeAsync(List<OfficialScore> scores);
    }
}
