using licos_be.Models;
using Microsoft.EntityFrameworkCore.Storage;

namespace licos_be.Interfaces.IRepositories
{
    public interface IFinalizeRepository
    {
        Task<Competition?> GetByIdAsync(Guid competitionId);
        Task<IDbContextTransaction> BeginTransactionAsync();
        Task<int> FinalizeCompetitionAsync(Guid competitionId, Guid userId, DateTime now);
        Task SaveChangesAsync();
    }
}
