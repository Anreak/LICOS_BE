using licos_be.DTOs;

namespace licos_be.Interfaces.Services;

public interface ITeamService
{
    Task<TeamDto?> GetTeamAsync(Guid viewerId, Guid teamId);
    Task<TeamDto> CreateTeamAsync(Guid leaderId, TeamCreateDto dto);
    Task UpdateTeamAsync(Guid leaderId, Guid teamId, TeamUpdateDto dto);
    Task DeleteTeamAsync(Guid leaderId, Guid teamId);
    
    Task InviteMemberAsync(Guid leaderId, Guid teamId, InviteMemberDto dto);
    Task RemoveMemberAsync(Guid leaderId, Guid teamId, Guid userId);
    Task RespondInviteAsync(Guid userId, Guid teamId, RespondInviteDto dto);
    Task LeaveTeamAsync(Guid userId, Guid teamId);
    
    Task<IEnumerable<UserSearchDto>> SearchUsersToInviteAsync(Guid leaderId, Guid competitionId, string query);
    Task<IEnumerable<TeamInviteDto>> GetMyPendingInvitesAsync(Guid userId);
    Task TransferLeadershipAsync(Guid leaderId, Guid teamId, TransferLeadershipDto dto);
    Task PromoteNextWaitlistedTeamAsync(Guid competitionId);
}
