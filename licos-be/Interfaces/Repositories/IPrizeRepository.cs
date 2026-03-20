using licos_be.Models;

namespace licos_be.Interfaces.Repositories;

public interface IPrizeRepository
{
    Task<IEnumerable<Prize>> GetPrizesByCompetitionIdAsync(Guid competitionId);
    Task<Prize?> GetPrizeByIdAsync(Guid prizeId);
    Task AddPrizeAsync(Prize prize);
    Task UpdatePrizeAsync(Prize prize);
    Task AttachPrizeAsync(Prize prize);
    Task RemovePrizeAsync(Prize prize);
    Task SaveChangesAsync();
}