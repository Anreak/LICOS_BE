using licos_be.DTOs;

namespace licos_be.Interfaces.Services;

public interface IPrizeService
{
    Task<IEnumerable<PrizeDto>> GetPrizesForCompetitionAsync(Guid competitionId);
    Task<BaseResponse<PrizeDto>> AddPrizeAsync(CreatePrizeDto dto);
    Task<BaseResponse<PrizeDto>> UpdatePrizeAsync(Guid prizeId, UpdatePrizeDto dto);
    Task<BaseResponse<bool>> DeletePrizeAsync(Guid prizeId);
    Task AwardPrizesAsync(Guid competitionId);
    Task<IEnumerable<PrizeAwardDto>> GetPrizeAwardsForCompetitionAsync(Guid competitionId);
    Task<IEnumerable<ParticipantSubmissionDto>> GetParticipantsFromOfficialScoreAsync(Guid competitionId);
    Task<BaseResponse<bool>> ConfirmAwardAsync(ConfirmAwardDto dto);
    Task<BaseResponse<bool>> UpdatePrizeAwardMediaAsync(Guid prizeAwardId, Guid? mediaId);
}