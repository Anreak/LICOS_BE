using licos_be.Models;

namespace licos_be.Interfaces.Services;

public interface IParticipantService
{
    Task RegisterIndividualAsync(Guid competitionId, Guid userId);
    Task UnregisterIndividualAsync(Guid competitionId, Guid userId);
    Task<CompetitionParticipant?> EnrollTeamMemberAsync(Guid competitionId, Guid userId);
    Task UnenrollTeamMemberAsync(Guid competitionId, Guid userId);
    Task KickParticipantAsync(Guid competitionId, Guid userId);
    Task PromoteNextWaitlistedParticipantAsync(Guid competitionId);
}
