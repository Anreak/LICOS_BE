using licos_be.Models;

namespace licos_be.Interfaces.IRepositories
{
    public interface IOfficialScoreRepository
    {
        Task<List<OfficialScore>> GetByCompetitionIdAsync(Guid competitionId);
        Task UpdateRangeAsync(List<OfficialScore> scores);
    }
}
