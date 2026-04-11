
using licos_be.DTOs.FinalizeCompetition;

namespace licos_be.Interfaces.IServices
{
    public interface IFinalizeCompetitionService
    {
        Task<FinalizeCompetitionResultDto> FinalizeAsync(Guid competitionId, Guid userId);

    }
}
