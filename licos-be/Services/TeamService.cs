using licos_be.DTOs;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Services;

public class TeamService : ITeamService
{
    private enum InviteState:byte
    {
        Pending = 0,
        Accepted = 1,
        Declined = 2,
        Voided = 3
    }

    private enum TeamStatus : byte
    {
        Draft = 0,
        Participating = 1
    }

    private readonly ITeamRepository _teamRepo;
    private readonly INotificationRepository _notificationRepo;
    private readonly IUserRepository _userRepo;

    public TeamService(ITeamRepository teamRepo, INotificationRepository notificationRepo, IUserRepository userRepo)
    {
        _teamRepo = teamRepo;
        _notificationRepo = notificationRepo;
        _userRepo = userRepo;
    }

    public async Task<TeamDto?> GetTeamAsync(Guid teamId)
    {
        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) return null;

        return MapToDto(team);
    }

    public async Task<TeamDto> CreateTeamAsync(Guid leaderId, TeamCreateDto dto)
    {
        var competition = await _teamRepo.GetCompetitionByIdAsync(dto.CompetitionId);
        if (competition == null) throw new KeyNotFoundException("Competition not found.");

        if (competition.IsTeamOnly == false && string.IsNullOrWhiteSpace(dto.TeamName))
        {
            dto.TeamName = "Individual Entry";
        }
        else if (string.IsNullOrWhiteSpace(dto.TeamName))
        {
            throw new InvalidOperationException("TeamName cannot be null or empty.");
        }

        if (DateTime.Now > competition.RegistrationDeadline)
            throw new InvalidOperationException("Registration deadline has passed.");

        var activeTeamCount = await _teamRepo.GetActiveTeamCountByCompetitionIdAsync(dto.CompetitionId);
        if (competition.MaxTeams.HasValue && activeTeamCount >= competition.MaxTeams.Value)
            throw new InvalidOperationException("Competition team quota reached.");

        bool isTeamNameUnique = await _teamRepo.IsTeamNameUniqueAsync(dto.CompetitionId, dto.TeamName);
        if (!isTeamNameUnique)
            throw new InvalidOperationException("TeamName must be unique within the competition.");


        // Uniqueness check: User cannot be in another team for this competition
        var userTeams = await _teamRepo.GetTeamMembersByCompetitionAsync(leaderId, dto.CompetitionId);
        if (userTeams.Any(tm => tm.State == 1))
            throw new InvalidOperationException("User is already in another team for this competition.");

        var team = new Team
        {
            CompetitionId = dto.CompetitionId,
            TeamName = dto.TeamName,
            Description = dto.Description,
            Status = (byte)TeamStatus.Draft, // Draft
            CreatedAt = DateTime.Now,
            IsDeleted = false
        };

        await _teamRepo.AddTeamAsync(team);

        var leaderMember = new TeamMember
        {
            Team = team,
            UserId = leaderId,
            IsLeader = true,
            State = 1, // Accepted
            JoinedAt = DateTime.Now
        };

        await _teamRepo.AddTeamMemberAsync(leaderMember);

        // Promotion check (in case MinTeamSize is 1)
        if (competition.MinTeamSize.HasValue && 1 >= competition.MinTeamSize.Value)
        {
            team.Status = 1; // Participating
        }

        await _teamRepo.SaveChangesAsync();
        return MapToDto(team);
    }

    public async Task UpdateTeamAsync(Guid leaderId, Guid teamId, TeamUpdateDto dto)
    {
        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) throw new KeyNotFoundException("Team not found.");

        var leader = team.TeamMembers.FirstOrDefault(tm => tm.UserId == leaderId && tm.IsLeader == true);
        if (leader == null) throw new UnauthorizedAccessException("Only the leader can update the team.");

        if (team.Competition?.IsTeamOnly == false)
            throw new InvalidOperationException("Cannot update team details in an individual competition.");

        if (DateTime.Now > team.Competition?.RegistrationDeadline)
            throw new InvalidOperationException("Cannot update team info after the registration deadline.");

        if (string.IsNullOrWhiteSpace(dto.TeamName))
            throw new InvalidOperationException("TeamName cannot be null or empty.");

        if (dto.TeamName != null)
        {
            if (dto.TeamName != team.TeamName)
            {
                if (team.CompetitionId == null) throw new InvalidOperationException("Team is not associated with a competition.");
                bool isTeamNameUnique = await _teamRepo.IsTeamNameUniqueAsync(team.CompetitionId.Value, dto.TeamName);
                if (!isTeamNameUnique)
                    throw new InvalidOperationException("TeamName must be unique within the competition.");
            }
            team.TeamName = dto.TeamName;
        }
        if (dto.Description != null) team.Description = dto.Description;

        await _teamRepo.UpdateTeamAsync(team);
        await _teamRepo.SaveChangesAsync();
    }

    public async Task DeleteTeamAsync(Guid leaderId, Guid teamId)
    {
        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) throw new KeyNotFoundException("Team not found.");

        var leader = team.TeamMembers.FirstOrDefault(tm => tm.UserId == leaderId && tm.IsLeader == true);
        if (leader == null) throw new UnauthorizedAccessException("Only the leader can delete the team.");

        if (DateTime.Now > team.Competition?.RegistrationDeadline)
            throw new InvalidOperationException("Cannot delete team after the registration deadline.");

        team.IsDeleted = true;
        foreach (var member in team.TeamMembers)
        {
            member.State = (byte)InviteState.Voided;
        }

        await _teamRepo.UpdateTeamAsync(team);
        await _teamRepo.SaveChangesAsync();
    }

    public async Task InviteMemberAsync(Guid leaderId, Guid teamId, InviteMemberDto dto)
    {
        var targetUser = await _userRepo.GetUserByIdAsync(dto.UserId);
        if (targetUser == null) throw new KeyNotFoundException("Target user not found.");

        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) throw new KeyNotFoundException("Team not found.");

        var leader = team.TeamMembers.FirstOrDefault(tm => tm.UserId == leaderId && tm.IsLeader == true);
        if (leader == null) throw new UnauthorizedAccessException("Only the leader can invite members.");

        var competition = team.Competition;
        if (competition == null) throw new InvalidOperationException("Competition not found.");

        if (competition.IsTeamOnly == false)
            throw new InvalidOperationException("Cannot invite members to an individual competition.");

        if (DateTime.Now > competition.RegistrationDeadline)
            throw new InvalidOperationException("Registration deadline has passed.");

        // Strict Slot rule: Pending and Accepted count
        int currentSlots = team.TeamMembers.Count(tm => tm.State == (byte)InviteState.Pending || tm.State == (byte)InviteState.Accepted);
        if (competition.MaxTeamSize.HasValue && currentSlots >= competition.MaxTeamSize.Value)
            throw new InvalidOperationException("Team roster is full (including pending invites).");

        // Uniqueness check: User already in a team for this competition
        if (team.CompetitionId == null) throw new InvalidOperationException("Team is not associated with a competition.");
        var existingInCompetition = await _teamRepo.GetTeamMembersByCompetitionAsync(dto.UserId, team.CompetitionId.Value);
        if (existingInCompetition.Any(tm => tm.State == (byte)InviteState.Accepted && tm.TeamId != teamId))
            throw new InvalidOperationException("User is already participating in another team.");

        var existingMember = await _teamRepo.GetTeamMemberAsync(teamId, dto.UserId);
        if (existingMember != null)
        {
            if (existingMember.State == (byte)InviteState.Declined || existingMember.State == (byte)InviteState.Voided)
            {
                if (!dto.Force)
                    throw new DbUpdateConcurrencyException("User previously declined or was voided. Use Force=true to re-invite."); // 409 Conflict logic in controller

                existingMember.State = (byte)InviteState.Pending;
                existingMember.InvitedAt = DateTime.Now;
            }
            else
            {
                throw new InvalidOperationException("User is already a member or pending.");
            }
        }
        else
        {
            var newMember = new TeamMember
            {
                TeamId = teamId,
                UserId = dto.UserId,
                IsLeader = false,
                State = (byte)InviteState.Pending,
                InvitedAt = DateTime.Now
            };
            await _teamRepo.AddTeamMemberAsync(newMember);
        }

        // Optimistic Concurrency: Force update RowVersion
        _teamRepo.MarkTeamRowVersionAsModified(team);

        // Notification
        var notification = new Notification
        {
            ReceiverId = dto.UserId,
            Title = "Team Invitation",
            Message = $"You have been invited to join team '{team.TeamName}' for competition '{competition.Title}'.",
            Type = "TeamInvite",
            IsRead = false,
            CreatedAt = DateTime.Now
        };
        await _notificationRepo.AddNotificationAsync(notification);

        await _teamRepo.SaveChangesAsync();
    }

    public async Task RemoveMemberAsync(Guid leaderId, Guid teamId, Guid userId)
    {
        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) throw new KeyNotFoundException("Team not found.");

        var leader = team.TeamMembers.FirstOrDefault(tm => tm.UserId == leaderId && tm.IsLeader == true);
        if (leader == null) throw new UnauthorizedAccessException("Only the leader can remove members.");

        if (userId == leaderId) throw new InvalidOperationException("Leader cannot remove themselves.");

        var member = team.TeamMembers.FirstOrDefault(tm => tm.UserId == userId);
        if (member == null) throw new KeyNotFoundException("Member not found in team.");

        if (team.Competition?.IsTeamOnly == false)
            throw new InvalidOperationException("Cannot remove members in an individual competition.");

        if (DateTime.Now > team.Competition?.RegistrationDeadline)
            throw new InvalidOperationException("Cannot remove member after registration deadline.");

        member.State = (byte)InviteState.Voided;
        await _teamRepo.UpdateTeamMemberAsync(member);

        // Status Demotion
        int acceptedCount = team.TeamMembers.Count(tm => tm.State == 1 && tm.UserId != userId);
        if (team.Competition?.MinTeamSize.HasValue == true && acceptedCount < team.Competition.MinTeamSize.Value)
        {
            team.Status = 0; // Draft
        }

        await _teamRepo.SaveChangesAsync();
    }

    public async Task RespondInviteAsync(Guid userId, Guid teamId, RespondInviteDto dto)
    {
        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) throw new KeyNotFoundException("Team not found.");

        var member = team.TeamMembers.FirstOrDefault(tm => tm.UserId == userId);
        if (member == null || member.State != (byte)InviteState.Pending) throw new InvalidOperationException("No pending invite found.");

        if (dto.State == (byte)InviteState.Accepted) // Accept
        {
            if (DateTime.Now > team.Competition?.RegistrationDeadline)
                throw new InvalidOperationException("Registration deadline has passed.");

            // Uniqueness check
            if (team.CompetitionId == null) throw new InvalidOperationException("Team is not associated with a competition.");
            var otherParticipating = await _teamRepo.GetTeamMembersByCompetitionAsync(userId, team.CompetitionId.Value);
            if (otherParticipating.Any(tm => tm.State == (byte)InviteState.Accepted && tm.TeamId != teamId))
                throw new InvalidOperationException("You are already a member of another team.");

            member.State = (byte)InviteState.Accepted;
            member.JoinedAt = DateTime.Now;

            // Auto-Cleanup: Void other pending invites for same competition
            var pendingInvites = await _teamRepo.GetPendingInvitesForUserAsync(userId);
            foreach (var invite in pendingInvites.Where(i => i.Team.CompetitionId == team.CompetitionId && i.TeamId != teamId))
            {
                invite.State = (byte)InviteState.Voided; // Voided
            }

            // Status Promotion
            int newAcceptedCount = otherParticipating.Count(tm => tm.TeamId == teamId && tm.State == (byte)InviteState.Accepted) + 1; // + 1 for the member just accepted
            if (team.Competition?.MinTeamSize.HasValue == true && newAcceptedCount >= team.Competition.MinTeamSize.Value)
            {
                team.Status = (byte)TeamStatus.Participating; // Participating
            }
        }
        else if (dto.State == (byte)InviteState.Declined) // Decline
        {
            member.State = (byte)InviteState.Declined;
        }
        else
        {
            throw new ArgumentException("Invalid response state.");
        }

        await _teamRepo.SaveChangesAsync();
    }

    public async Task LeaveTeamAsync(Guid userId, Guid teamId)
    {
        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) throw new KeyNotFoundException("Team not found.");

        var member = team.TeamMembers.FirstOrDefault(tm => tm.UserId == userId);
        if (member == null || member.State != (byte)InviteState.Accepted) throw new InvalidOperationException("You are not an active member of this team.");

        if (member.IsLeader == true)
        {
            if (team.Competition?.IsTeamOnly == false)
            {
                // For individual competitions, leaving means soft-deleting the abstract team
                team.IsDeleted = true;
            }
            else
            {
                throw new InvalidOperationException("The leader cannot leave the team. Transfer leadership or delete the team.");
            }
        }

        if (DateTime.Now > team.Competition?.RegistrationDeadline)
            throw new InvalidOperationException("Cannot leave team after registration deadline.");

        member.State = (byte)InviteState.Voided;
        await _teamRepo.UpdateTeamMemberAsync(member);

        // Status Demotion
        int acceptedCount = team.TeamMembers.Count(tm => tm.State == (byte)InviteState.Accepted && tm.UserId != userId);
        if (team.Competition?.MinTeamSize.HasValue == true && acceptedCount < team.Competition.MinTeamSize.Value)
        {
            team.Status = (byte)TeamStatus.Draft; // Draft
        }

        await _teamRepo.SaveChangesAsync();
    }

    public async Task<IEnumerable<UserSearchDto>> SearchUsersToInviteAsync(Guid leaderId, Guid competitionId, string query)
    {
        // Simple search for users and their status in the competition
        // In a real app, this would be more complex and join with User table properly
        var users = await _userRepo.SearchUsersAsync(query, 20);

        var teamMembersInCompetition = await _teamRepo.GetTeamMembersInCompetitionAsync(competitionId);

        var result = new List<UserSearchDto>();
        foreach (var user in users)
        {
            var memberRecord = teamMembersInCompetition.FirstOrDefault(tm => tm.UserId == user.UserId);
            string status = "Available";
            if (memberRecord != null)
            {
                status = memberRecord.State switch
                {
                    (byte)InviteState.Pending => "Invited",
                    (byte)InviteState.Accepted => "Joined",
                    (byte)InviteState.Declined => "Declined",
                    (byte)InviteState.Voided => "Available",
                    _ => "Available"
                };
            }

            result.Add(new UserSearchDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                AvatarUrl = user.AvatarUrl,
                Status = status
            });
        }

        return result;
    }

    public async Task<IEnumerable<TeamMemberDto>> GetMyPendingInvitesAsync(Guid userId)
    {
        var invites = await _teamRepo.GetPendingInvitesForUserAsync(userId);
        return invites.Select(tm => new TeamMemberDto
        {
            UserId = tm.UserId,
            FullName = tm.User?.FullName ?? "Unknown",
            AvatarUrl = tm.User?.AvatarUrl,
            IsLeader = tm.IsLeader ?? false,
            State = tm.State,
            JoinedAt = tm.JoinedAt
        });
    }

    public async Task TransferLeadershipAsync(Guid leaderId, Guid teamId, TransferLeadershipDto dto)
    {
        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) throw new KeyNotFoundException("Team not found.");

        var currentLeader = team.TeamMembers.FirstOrDefault(tm => tm.UserId == leaderId && tm.IsLeader == true);
        if (currentLeader == null) throw new UnauthorizedAccessException("Only the leader can transfer leadership.");

        if (team.Competition?.IsTeamOnly == false)
            throw new InvalidOperationException("Cannot transfer leadership in an individual competition.");

        var newLeader = team.TeamMembers.FirstOrDefault(tm => tm.UserId == dto.NewUserId);
        if (newLeader == null)
            throw new KeyNotFoundException("Target user not found in team.");
        
        if (newLeader.State != (byte)InviteState.Accepted)
            throw new InvalidOperationException("New leader must be an accepted member of the team.");

        currentLeader.IsLeader = false;
        newLeader.IsLeader = true;

        await _teamRepo.SaveChangesAsync();
    }

    private TeamDto MapToDto(Team team)
    {
        return new TeamDto
        {
            TeamId = team.TeamId,
            CompetitionId = team.CompetitionId ?? Guid.Empty,
            TeamName = team.TeamName,
            Description = team.Description,
            Status = team.Status,
            Members = team.TeamMembers.Select(tm => new TeamMemberDto
            {
                UserId = tm.UserId,
                FullName = tm.User?.FullName ?? "Unknown",
                AvatarUrl = tm.User?.AvatarUrl,
                IsLeader = tm.IsLeader ?? false,
                State = tm.State,
                JoinedAt = tm.JoinedAt
            }).ToList()
        };
    }
}
