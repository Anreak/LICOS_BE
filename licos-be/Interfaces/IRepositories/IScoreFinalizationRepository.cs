using licos_be.Models;

namespace licos_be.Interfaces.IRepositories
{
    public interface IScoreFinalizationRepository
    { 
        // =========================
        // QUERY
        // =========================
        Task<Competition?> GetByIdAsync(Guid competitionId);

        // =========================
        // COMMAND
        // =========================
        Task UpdateAsync(Competition competition);
    }
}
