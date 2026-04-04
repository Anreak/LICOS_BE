using licos_be.DTOs;

namespace licos_be.Interfaces.Services;

public interface IPrizeService
{
    Task<IEnumerable<PrizeDto>> GetPrizesForCompetitionAsync(Guid competitionId);
    Task<BaseResponse<PrizeDto>> AddPrizeAsync(CreatePrizeDto dto);
    Task<BaseResponse<PrizeDto>> UpdatePrizeAsync(Guid prizeId, UpdatePrizeDto dto);
    Task<BaseResponse<bool>> DeletePrizeAsync(Guid prizeId);
    Task AwardPrizesAsync(Guid competitionId);
}