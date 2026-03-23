using licos_be.Models;

namespace licos_be.Interfaces.IRepositories
{
    public interface IFinalizeRepository
    {
        Task<Competition?> GetByIdAsync(Guid competitionId);

        Task UpdateAsync(Competition competition);
    }
}
