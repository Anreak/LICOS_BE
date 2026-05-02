using licos_be.Models;

namespace licos_be.Interfaces.Repositories;

public interface IParticipantRepository
{
    Task<CompetitionParticipant?> GetParticipantAsync(Guid competitionId, Guid userId);
    Task<IEnumerable<CompetitionParticipant>> GetParticipantsByCompetitionAsync(Guid competitionId);
    Task AddParticipantAsync(CompetitionParticipant participant);
    Task UpdateParticipantAsync(CompetitionParticipant participant);
    Task RemoveParticipantAsync(CompetitionParticipant participant);
    Task<int> CountApprovedParticipantsAsync(Guid competitionId);
    Task<int> CountTotalRegisteredParticipantsAsync(Guid competitionId);
    Task<CompetitionParticipant?> GetNextWaitlistedParticipantAsync(Guid competitionId);
    Task SaveChangesAsync();
}
