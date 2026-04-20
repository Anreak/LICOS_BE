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

    // Prize Awards
    Task<IEnumerable<PrizeAward>> GetPrizeAwardsByCompetitionIdAsync(Guid competitionId);
    Task AddPrizeAwardBatchAsync(IEnumerable<PrizeAward> awards);
    Task DeletePrizeAwardsByCompetitionIdAsync(Guid competitionId);
    Task UpdatePrizeAwardsMediaAsync(Guid competitionId, Guid? mediaId, Guid awardedByUserId);
    Task ConfirmPrizeAwardsAsync(Guid competitionId, Guid awardedByUserId);
    Task<PrizeAward?> GetPrizeAwardByIdAsync(Guid prizeAwardId);
    Task UpdateSinglePrizeAwardMediaAsync(Guid prizeAwardId, Guid? mediaId);

    Task SaveChangesAsync();
}