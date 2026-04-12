
using licos_be.DTOs.FinalizeCompetition;

namespace licos_be.Interfaces.IServices
{
    public interface IFinalizeCompetitionService
    {
        Task<FinalizeReportDto> GetFinalizeCompetitionPreviewAsync(Guid competitionId, Guid userId);

        Task<FinalizeCompetitionResultDto> FinalizeAsync(Guid competitionId, Guid userId);

    }
}
