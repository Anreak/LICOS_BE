using Microsoft.EntityFrameworkCore.Storage;
using licos_be.Models;

namespace licos_be.Interfaces.Repositories;

public interface ITeamRepository
{
    Task<IDbContextTransaction> BeginTransactionAsync();
    Task<Team?> GetTeamByIdAsync(Guid teamId);
    Task<Team?> GetTeamWithMembersAndCompetitionAsync(Guid teamId);
    Task<IEnumerable<Team>> GetActiveTeamsByCompetitionIdAsync(Guid competitionId);
    Task AddTeamAsync(Team team);
    Task UpdateTeamAsync(Team team);
    Task RemoveTeamAsync(Team team);
    
    Task<TeamMember?> GetTeamMemberAsync(Guid teamId, Guid userId);
    Task<IEnumerable<TeamMember>> GetTeamMembersByCompetitionAsync(Guid userId, Guid competitionId);
    Task AddTeamMemberAsync(TeamMember member);
    Task UpdateTeamMemberAsync(TeamMember member);
    Task RemoveTeamMemberAsync(TeamMember member);
    
    Task<int> GetActiveTeamCountByCompetitionIdAsync(Guid competitionId);
    Task<Competition?> GetCompetitionByIdAsync(Guid competitionId);
    
    Task<TeamInvite?> GetTeamInviteAsync(Guid teamId, Guid userId);
    Task<IEnumerable<TeamInvite>> GetTeamInvitesByCompetitionAsync(Guid userId, Guid competitionId);
    Task AddTeamInviteAsync(TeamInvite invite);
    Task UpdateTeamInviteAsync(TeamInvite invite);

    Task<IEnumerable<TeamInvite>> GetPendingInvitesForUserAsync(Guid userId);
    
    Task<bool> IsTeamNameUniqueAsync(Guid competitionId, string teamName);
    Task<IEnumerable<TeamMember>> GetTeamMembersInCompetitionAsync(Guid competitionId);
    Task<IEnumerable<TeamMember>> GetTeamMembersByTeamIdAsync(Guid teamId);
    void MarkTeamRowVersionAsModified(Team team);
    void MarkCompetitionRowVersionAsModified(Competition competition);
    void ClearTracking();
    Task<Team?> GetOldestWaitlistedTeamAsync(Guid competitionId);

    Task SaveChangesAsync();
}
