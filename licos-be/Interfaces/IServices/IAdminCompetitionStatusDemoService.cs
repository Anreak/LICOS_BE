using licos_be.DTOs.Admin;

namespace licos_be.Interfaces.IServices;

public interface IAdminCompetitionStatusDemoService
{
    Task<AdminCompetitionStatusDemoListResponseDto> GetDemoCompetitionsAsync(
        string? search,
        string? status,
        CancellationToken cancellationToken);

    Task<AdminCompetitionStatusAdvanceResponseDto> AdvanceCompetitionToNextAutoStatusAsync(
        Guid competitionId,
        Guid adminUserId,
        CancellationToken cancellationToken);
}
