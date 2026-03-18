using licos_be.Models;

namespace licos_be.Interfaces.IRepositories
{
    public interface ICompetitionRepository
    {
        Task<Competition?> GetByIdAsync(Guid competitionId);

        Task UpdateAsync(Competition competition);
    }
}
