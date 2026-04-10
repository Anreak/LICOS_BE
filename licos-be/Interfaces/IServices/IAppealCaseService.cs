using licos_be.DTOs.Appeal;

namespace licos_be.Interfaces.IServices;

public interface IAppealCaseService
{
    Task<AppealCaseResponseDto> CreateAppealAsync(Guid userId, CreateAppealCaseDto dto);
    Task<List<AppealCaseResponseDto>> GetMyAppealsAsync(Guid userId, Guid competitionId);
    Task<AppealCaseResponseDto?> GetAppealByIdAsync(Guid userId, Guid appealCaseId);

    // ───────── Organizer ─────────
    Task<List<AppealCaseResponseDto>> GetAllAppealsForOrganizerAsync(Guid organizerUserId);
    Task<List<AppealCaseResponseDto>> GetAppealsByCompetitionAsync(Guid organizerUserId, Guid competitionId);
    Task<AppealCaseResponseDto> ResolveAppealAsync(Guid organizerUserId, Guid appealCaseId, ResolveAppealCaseDto dto);
    Task AutoRejectOverdueAppealsAsync();
}
