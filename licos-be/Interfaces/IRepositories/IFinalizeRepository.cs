using licos_be.Models;

namespace licos_be.Interfaces.IRepositories
{
    public interface IFinalizeRepository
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
