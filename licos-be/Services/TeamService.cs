using licos_be.Constants;
using licos_be.DTOs;
using licos_be.Interfaces.IServices;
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
    private readonly INotificationService _notificationService;
    private readonly IUserRepository _userRepo;
    private readonly IParticipantService _participantService;
    private readonly IParticipantRepository _participantRepo;
    private readonly IChatService _chatService;

    public TeamService(ITeamRepository teamRepo, INotificationService notificationService, IUserRepository userRepo, IParticipantService participantService, IParticipantRepository participantRepo, IChatService chatService)
    {
        _teamRepo = teamRepo;
        _notificationService = notificationService;
        _userRepo = userRepo;
        _participantService = participantService;
        _participantRepo = participantRepo;
        _chatService = chatService;
    }

    public async Task<TeamDto?> GetTeamAsync(Guid viewerId, Guid teamId)
    {
        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) return null;

        var isMember = team.TeamMembers.Any(tm => tm.UserId == viewerId);
        var hasPendingInvite = team.TeamInvites.Any(ti => ti.ReceiverId == viewerId && ti.State == (byte)InviteState.Pending);

        if (!isMember && !hasPendingInvite)
        {
            throw new UnauthorizedAccessException("You are not authorized to view this team.");
        }

        // Rule Enforcement: Check for disqualification
        var participant = await _participantRepo.GetParticipantAsync(team.CompetitionId, viewerId);
        if (participant != null && participant.RegistrationStatusCode == "DISQUALIFIED")
        {
            throw new UnauthorizedAccessException("You have been disqualified from this competition and cannot access team features.");
        }

        var dto = MapToDto(team);
        dto.HasPendingInvite = hasPendingInvite;
        return dto;
    }

    public async Task<TeamDto> CreateTeamAsync(Guid leaderId, TeamCreateDto dto)
    {
        var competition = await _teamRepo.GetCompetitionByIdAsync(dto.CompetitionId);
        if (competition == null) throw new KeyNotFoundException("Competition not found.");

        if (competition.ParticipationModeCode != ParticipationMode.Team)
        {
            throw new InvalidOperationException("Cannot create a team in an individual competition.");
        }

        if (string.IsNullOrWhiteSpace(dto.TeamName))
        {
            throw new InvalidOperationException("TeamName cannot be null or empty.");
        }

        if (dto.TeamName.Length > 150)
            throw new InvalidOperationException("TeamName cannot exceed 150 characters.");

        if (dto.Description?.Length > 1000)
            throw new InvalidOperationException("Description cannot exceed 1000 characters.");

        if (DateTime.Now > competition.RegistrationCloseAt)
            throw new InvalidOperationException("Registration deadline has passed.");

        var leaderUser = await _userRepo.GetUserByIdAsync(leaderId);
        if (leaderUser != null && leaderUser.Status == UserStatus.Prohibited)
            throw new InvalidOperationException("You are prohibited from participating in any competition.");

        var activeTeamCount = await _teamRepo.GetActiveTeamCountByCompetitionIdAsync(dto.CompetitionId);
        // MaxTeams not in schema  Eskip
        // if (competition.MaxTeams.HasValue && activeTeamCount >= competition.MaxTeams.Value)

        bool isTeamNameUnique = await _teamRepo.IsTeamNameUniqueAsync(dto.CompetitionId, dto.TeamName);
        if (!isTeamNameUnique)
            throw new InvalidOperationException("TeamName must be unique within the competition.");


        // Uniqueness check: User cannot be in another team for this competition
        var userTeams = await _teamRepo.GetTeamMembersByCompetitionAsync(leaderId, dto.CompetitionId);
        if (userTeams.Any())
            throw new InvalidOperationException("User is already in another team for this competition.");

        var team = new Team
        {
            CompetitionId = dto.CompetitionId,
            TeamName = dto.TeamName,
            TeamDescription = dto.Description,
            Status = TeamStatusCode.Draft, // Draft
            CreatedAt = DateTime.Now
        };

        await _teamRepo.AddTeamAsync(team);

        var leaderMember = new TeamMember
        {
            Team = team,
            UserId = leaderId,
            IsLeader = true,
            JoinedAt = DateTime.Now
        };

        await _teamRepo.AddTeamMemberAsync(leaderMember);

        await _participantService.EnrollTeamMemberAsync(dto.CompetitionId, leaderId);
        // JOIN CHAT
        await _chatService.AutoJoinCompetitionChatAsync(dto.CompetitionId, leaderId);

        // Auto-Cleanup: Void other pending invites for same competition
        var pendingInvites = await _teamRepo.GetPendingInvitesForUserAsync(leaderId);
        foreach (var existingInvite in pendingInvites.Where(i => i.Team.CompetitionId == dto.CompetitionId))
        {
            existingInvite.State = (byte)InviteState.Voided; // Voided
            await _teamRepo.UpdateTeamInviteAsync(existingInvite);
        }

        // Promotion check (in case MinTeamMembers is 1)
        if (competition.MinTeamMembers.HasValue && 1 >= competition.MinTeamMembers.Value)
        {
            team.Status = TeamStatusCode.Participating; // Participating
            var participant = await _participantRepo.GetParticipantAsync(dto.CompetitionId, leaderId);
            if (participant != null)
            {
                participant.RegistrationStatusCode = "APPROVED";
                await _participantRepo.UpdateParticipantAsync(participant);
            }
        }

        try
        {
            await _teamRepo.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new InvalidOperationException("Team name already exists in this competition.");
        }
        return MapToDto(team);
    }

    public async Task UpdateTeamAsync(Guid leaderId, Guid teamId, TeamUpdateDto dto)
    {
        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) throw new KeyNotFoundException("Team not found.");

        var leader = team.TeamMembers.FirstOrDefault(tm => tm.UserId == leaderId && tm.IsLeader == true);
        if (leader == null) throw new UnauthorizedAccessException("Only the leader can update the team.");

        if (team.Competition?.ParticipationModeCode != ParticipationMode.Team)
            throw new InvalidOperationException("Cannot update team details in an individual competition.");

        if (DateTime.Now > team.Competition?.RegistrationCloseAt)
            throw new InvalidOperationException("Cannot update team info after the registration deadline.");

        if (dto.TeamName != null)
        {
            if (string.IsNullOrWhiteSpace(dto.TeamName))
                throw new InvalidOperationException("TeamName cannot be empty.");

            if (dto.TeamName.Length > 150)
                throw new InvalidOperationException("TeamName cannot exceed 150 characters.");

            if (dto.TeamName != team.TeamName)
            {
                if (team.CompetitionId == Guid.Empty) throw new InvalidOperationException("Team is not associated with a competition.");
                bool isTeamNameUnique = await _teamRepo.IsTeamNameUniqueAsync(team.CompetitionId, dto.TeamName);
                if (!isTeamNameUnique)
                    throw new InvalidOperationException("TeamName must be unique within the competition.");
            }
            team.TeamName = dto.TeamName;
        }

        if (dto.Description != null)
        {
            if (dto.Description.Length > 1000)
                throw new InvalidOperationException("Description cannot exceed 1000 characters.");

            team.TeamDescription = dto.Description;
        }

        await _teamRepo.UpdateTeamAsync(team);
        await _teamRepo.SaveChangesAsync();
    }

    public async Task DeleteTeamAsync(Guid leaderId, Guid teamId)
    {
        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) throw new KeyNotFoundException("Team not found.");

        var leader = team.TeamMembers.FirstOrDefault(tm => tm.UserId == leaderId && tm.IsLeader == true);
        if (leader == null) throw new UnauthorizedAccessException("Only the leader can delete the team.");

        if (DateTime.Now > team.Competition?.RegistrationCloseAt)
            throw new InvalidOperationException("Cannot delete team after the registration deadline.");        // Hard-delete team
        foreach (var member in team.TeamMembers.ToList())
        {
            if (team.CompetitionId != Guid.Empty)
            {
                await _participantService.UnenrollTeamMemberAsync(team.CompetitionId, member.UserId);
            }
            await _teamRepo.RemoveTeamMemberAsync(member);
        }

        await _teamRepo.RemoveTeamAsync(team);
        await _teamRepo.SaveChangesAsync();

    }

    public async Task InviteMemberAsync(Guid leaderId, Guid teamId, InviteMemberDto dto)
    {
        var targetUser = await _userRepo.GetUserByIdAsync(dto.UserId);
        if (targetUser == null) throw new KeyNotFoundException("Target user not found.");
        if (targetUser.Status == UserStatus.Prohibited)
            throw new InvalidOperationException("Target user is prohibited from participating in any competition.");

        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) throw new KeyNotFoundException("Team not found.");

        var leader = team.TeamMembers.FirstOrDefault(tm => tm.UserId == leaderId && tm.IsLeader == true);
        if (leader == null) throw new UnauthorizedAccessException("Only the leader can invite members.");

        var competition = team.Competition;
        if (competition == null) throw new InvalidOperationException("Competition not found.");

        if (competition.ParticipationModeCode != ParticipationMode.Team)
            throw new InvalidOperationException("Cannot invite members to an individual competition.");

        if (DateTime.Now > competition.RegistrationCloseAt)
            throw new InvalidOperationException("Registration deadline has passed.");

        // Rule Enforcement: Check if target user is disqualified
        var targetParticipant = await _participantRepo.GetParticipantAsync(team.CompetitionId, dto.UserId);
        if (targetParticipant != null && targetParticipant.RegistrationStatusCode == "DISQUALIFIED")
        {
            throw new InvalidOperationException("Target user is disqualified from this competition and cannot be invited.");
        }

        // Strict Slot rule: Pending and Accepted count
        int currentSlots = team.TeamMembers.Count + team.TeamInvites.Count(ti => ti.State == (byte)InviteState.Pending);
        if (competition.MaxTeamMembers.HasValue && currentSlots >= competition.MaxTeamMembers.Value)
            throw new InvalidOperationException("Team roster is full (including pending invites).");

        // Uniqueness check: User already in a team for this competition
        if (team.CompetitionId == Guid.Empty) throw new InvalidOperationException("Team is not associated with a competition.");
        var existingInCompetition = await _teamRepo.GetTeamMembersByCompetitionAsync(dto.UserId, team.CompetitionId);
        if (existingInCompetition.Any(tm => tm.TeamId != teamId))
            throw new InvalidOperationException("User is already participating in another team.");

        var existingMember = await _teamRepo.GetTeamMemberAsync(teamId, dto.UserId);
        if (existingMember != null)
            throw new InvalidOperationException("User is already a member of this team.");

        var existingInvite = await _teamRepo.GetTeamInviteAsync(teamId, dto.UserId);
        if (existingInvite != null && existingInvite.State != (byte)InviteState.Voided)
        {
            if (existingInvite.State == (byte)InviteState.Declined)
            {
                if (!dto.Force)
                    throw new DbUpdateConcurrencyException("User previously declined or was voided. Use Force=true to re-invite.");

                existingInvite.State = (byte)InviteState.Pending;
                existingInvite.InvitedAt = DateTime.Now;
                await _teamRepo.UpdateTeamInviteAsync(existingInvite);
            }
            else if (existingInvite.State == (byte)InviteState.Pending)
            {
                throw new InvalidOperationException("User already has a pending invite to this team.");
            }
        }
        else
        {
            var newInvite = new TeamInvite
            {
                TeamId = teamId,
                ReceiverId = dto.UserId,
                State = (byte)InviteState.Pending,
                InvitedAt = DateTime.Now
            };
            await _teamRepo.AddTeamInviteAsync(newInvite);
        }

        // Optimistic Concurrency: Force update RowVersion
        _teamRepo.MarkTeamRowVersionAsModified(team);

        // Notification
        //var notification = new Notification
        //{
        //    ReceiverId = dto.UserId,
        //    Title = "Team Invitation",
        //    Message = $"You have been invited to join team '{team.TeamName}' for competition '{competition.Title}'.",
        //    Type = "TeamInvite",
        //    IsRead = false,
        //    CreatedAt = DateTime.Now
        //};
        //await _notificationRepo.AddNotificationAsync(notification);

        await _notificationService.NotifyTeamInviteAsync(
            dto.UserId,
            targetUser.FullName ?? "User",
            team.TeamName,
            competition.Title
        );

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
        if (member == null)
        {
            var pendingInvite = team.TeamInvites.FirstOrDefault(ti => ti.ReceiverId == userId && ti.State == (byte)InviteState.Pending);
            if (pendingInvite != null)
            {
                pendingInvite.State = (byte)InviteState.Voided;
                await _teamRepo.UpdateTeamInviteAsync(pendingInvite);
                await _teamRepo.SaveChangesAsync();
                return;
            }
            throw new KeyNotFoundException("Member or pending invite not found in team.");
        }

        if (team.Competition?.ParticipationModeCode != ParticipationMode.Team)
            throw new InvalidOperationException("Cannot remove members in an individual competition.");

        if (DateTime.Now > team.Competition?.RegistrationCloseAt)
            throw new InvalidOperationException("Cannot remove member after registration deadline.");

        await _teamRepo.RemoveTeamMemberAsync(member);

        if (team.CompetitionId != Guid.Empty)
        {
            await _participantService.UnenrollTeamMemberAsync(team.CompetitionId, userId);
        }

        // Status Demotion
        int acceptedCount = team.TeamMembers.Count(tm => tm.UserId != userId);
        if (team.Competition?.MinTeamMembers.HasValue == true && acceptedCount < team.Competition.MinTeamMembers.Value)
        {
            if (team.Status == TeamStatusCode.Participating && team.CompetitionId != Guid.Empty)
            {
                foreach (var tm in team.TeamMembers.Where(m => m.UserId != userId))
                {
                    var p = await _participantRepo.GetParticipantAsync(team.CompetitionId, tm.UserId);
                    if (p != null)
                    {
                        p.RegistrationStatusCode = "REGISTERED";
                        await _participantRepo.UpdateParticipantAsync(p);
                    }
                }
            }
            team.Status = TeamStatusCode.Draft; // Draft
        }

        await _teamRepo.SaveChangesAsync();
    }

    public async Task RespondInviteAsync(Guid userId, Guid teamId, RespondInviteDto dto)
    {
        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) throw new KeyNotFoundException("Team not found.");

        var invite = team.TeamInvites.FirstOrDefault(ti => ti.ReceiverId == userId);
        if (invite == null || invite.State != (byte)InviteState.Pending) throw new InvalidOperationException("No pending invite found.");

        if (dto.State == (byte)InviteState.Accepted) // Accept
        {
            if (DateTime.Now > team.Competition?.RegistrationCloseAt)
                throw new InvalidOperationException("Registration deadline has passed.");

            // Rule Enforcement: Check if user is disqualified
            var participant = await _participantRepo.GetParticipantAsync(team.CompetitionId, userId);
            if (participant != null && participant.RegistrationStatusCode == "DISQUALIFIED")
            {
                throw new InvalidOperationException("You have been disqualified from this competition and cannot join any team.");
            }

            var joiningUser = await _userRepo.GetUserByIdAsync(userId);
            if (joiningUser != null && joiningUser.Status == UserStatus.Prohibited)
                throw new InvalidOperationException("You are prohibited from participating in any competition.");

            // Uniqueness check
            if (team.CompetitionId == null) throw new InvalidOperationException("Team is not associated with a competition.");
            var otherParticipating = await _teamRepo.GetTeamMembersByCompetitionAsync(userId, team.CompetitionId);
            if (otherParticipating.Any(tm => tm.TeamId != teamId))
                throw new InvalidOperationException("You are already a member of another team.");

            invite.State = (byte)InviteState.Accepted;

            var newMember = new TeamMember
            {
                TeamId = teamId,
                UserId = userId,
                IsLeader = false,
                JoinedAt = DateTime.Now
            };
            await _teamRepo.AddTeamMemberAsync(newMember);

            if (team.CompetitionId != Guid.Empty) 
            {
                await _participantService.EnrollTeamMemberAsync(team.CompetitionId, userId);
                // Auto-Join Competition Chat
                await _chatService.AutoJoinCompetitionChatAsync(team.CompetitionId, userId);
            }

            // Auto-Cleanup: Void other pending invites for same competition
            var pendingInvites = await _teamRepo.GetPendingInvitesForUserAsync(userId);
            foreach (var existingInvite in pendingInvites.Where(i => i.Team.CompetitionId == team.CompetitionId && i.TeamId != teamId))
            {
                existingInvite.State = (byte)InviteState.Voided; // Voided
                await _teamRepo.UpdateTeamInviteAsync(existingInvite);
            }

            // Status Promotion
            int newAcceptedCount = team.TeamMembers.Count + 1; // +1 for the newly accepted member
            if (team.Competition?.MinTeamMembers.HasValue == true && newAcceptedCount >= team.Competition.MinTeamMembers.Value)
            {
                bool wasDraft = team.Status != TeamStatusCode.Participating;
                team.Status = TeamStatusCode.Participating; // Participating

                if (wasDraft)
                {
                    foreach (var tm in team.TeamMembers)
                    {
                        var p = await _participantRepo.GetParticipantAsync(team.CompetitionId, tm.UserId);
                        if (p != null)
                        {
                            p.RegistrationStatusCode = "APPROVED";
                            await _participantRepo.UpdateParticipantAsync(p);
                        }
                    }
                }

                if (team.CompetitionId != Guid.Empty)
                {
                    var newP = await _participantRepo.GetParticipantAsync(team.CompetitionId, userId);
                    if (newP != null)
                    {
                        newP.RegistrationStatusCode = "APPROVED";
                        await _participantRepo.UpdateParticipantAsync(newP);
                    }
                }
            }
        }
        else if (dto.State == (byte)InviteState.Declined) // Decline
        {
            invite.State = (byte)InviteState.Declined;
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
        if (member == null) throw new InvalidOperationException("You are not an active member of this team.");

        if (team.Competition?.ParticipationModeCode != ParticipationMode.Team)
        {
            throw new InvalidOperationException("Cannot leave team in an individual competition.");
        }

        if (member.IsLeader == true)
        {
            throw new InvalidOperationException("The leader cannot leave the team. Transfer leadership or delete the team.");
        }

        if (DateTime.Now > team.Competition?.RegistrationCloseAt)
            throw new InvalidOperationException("Cannot leave team after registration deadline.");

        var invite = team.TeamInvites.FirstOrDefault(ti => ti.ReceiverId == userId);
        if (invite != null)
        {
            invite.State = (byte)InviteState.Voided;
            await _teamRepo.UpdateTeamInviteAsync(invite);
        }
        await _teamRepo.RemoveTeamMemberAsync(member);

        if (team.CompetitionId != Guid.Empty)
        {
            await _participantService.UnenrollTeamMemberAsync(team.CompetitionId, userId);
        }

        // Status Demotion
        int acceptedCount = team.TeamMembers.Count(tm => tm.UserId != userId);
        if (team.Competition?.MinTeamMembers.HasValue == true && acceptedCount < team.Competition.MinTeamMembers.Value)
        {
            if (team.Status == TeamStatusCode.Participating && team.CompetitionId != Guid.Empty)
            {
                foreach (var tm in team.TeamMembers.Where(m => m.UserId != userId))
                {
                    var p = await _participantRepo.GetParticipantAsync(team.CompetitionId, tm.UserId);
                    if (p != null)
                    {
                        p.RegistrationStatusCode = "REGISTERED";
                        await _participantRepo.UpdateParticipantAsync(p);
                    }
                }
            }
            team.Status = TeamStatusCode.Draft; // Draft
        }

        await _teamRepo.SaveChangesAsync();
    }

    public async Task<IEnumerable<UserSearchDto>> SearchUsersToInviteAsync(Guid leaderId, Guid competitionId, string query)
    {
        var users = await _userRepo.SearchUsersAsync(query, 20);

        var teamMembersInCompetition = await _teamRepo.GetTeamMembersInCompetitionAsync(competitionId);
        var participantsInCompetition = await _participantRepo.GetParticipantsByCompetitionAsync(competitionId);

        // Assuming we need all invites for these users in this competition to check status
        // More efficient would be a specialized repo method, but we'll filter in memory for now
        var allInvites = new List<TeamInvite>();
        foreach (var user in users)
        {
            var userInvites = await _teamRepo.GetTeamInvitesByCompetitionAsync(user.UserId, competitionId);
            allInvites.AddRange(userInvites);
        }

        var result = new List<UserSearchDto>();
        foreach (var user in users)
        {
            var memberRecord = teamMembersInCompetition.FirstOrDefault(tm => tm.UserId == user.UserId);
            var inviteRecord = allInvites.FirstOrDefault(ti => ti.ReceiverId == user.UserId);
            var participantRecord = participantsInCompetition.FirstOrDefault(pc => pc.UserId == user.UserId);
            
            string status = "Available";
            if (participantRecord != null && participantRecord.RegistrationStatusCode == "DISQUALIFIED")
            {
                status = "Disqualified";
            }
            else if (memberRecord != null)
            {
                status = "Joined";
            }
            else if (inviteRecord != null)
            {
                if (inviteRecord.State == (byte)InviteState.Pending)
                    status = "Invited";
                else if (inviteRecord.State == (byte)InviteState.Declined)
                    status = "Declined";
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

    public async Task<IEnumerable<TeamInviteDto>> GetMyPendingInvitesAsync(Guid userId)
    {
        var invites = await _teamRepo.GetPendingInvitesForUserAsync(userId);
        return invites.Select(ti => new TeamInviteDto
        {
            InviteId = ti.InviteId,
            TeamId = ti.TeamId,
            TeamName = ti.Team?.TeamName ?? "Unknown",
            CompetitionId = ti.Team?.CompetitionId ?? Guid.Empty,
            CompetitionTitle = ti.Team?.Competition?.Title ?? "Unknown",
            State = ti.State,
            InvitedAt = ti.InvitedAt
        });
    }

    public async Task TransferLeadershipAsync(Guid leaderId, Guid teamId, TransferLeadershipDto dto)
    {
        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) throw new KeyNotFoundException("Team not found.");

        var currentLeader = team.TeamMembers.FirstOrDefault(tm => tm.UserId == leaderId && tm.IsLeader == true);
        if (currentLeader == null) throw new UnauthorizedAccessException("Only the leader can transfer leadership.");

        if (team.Competition?.ParticipationModeCode != ParticipationMode.Team)
            throw new InvalidOperationException("Cannot transfer leadership in an individual competition.");

        var newLeader = team.TeamMembers.FirstOrDefault(tm => tm.UserId == dto.NewUserId);
        if (newLeader == null)
            throw new KeyNotFoundException("Target user not found in team.");

        currentLeader.IsLeader = false;
        newLeader.IsLeader = true;

        await _teamRepo.SaveChangesAsync();
    }

    private TeamDto MapToDto(Team team)
    {
        return new TeamDto
        {
            TeamId = team.TeamId,
            CompetitionId = team.CompetitionId,
            TeamName = team.TeamName,
            Description = team.TeamDescription,
            Status = team.Status, 
            MaxTeamSize = (int?)team.Competition?.MaxTeamMembers,
            RegistrationDeadline = team.Competition?.RegistrationCloseAt,
            Members = team.TeamMembers.Select(tm => new TeamMemberDto
            {
                UserId = tm.UserId,
                FullName = tm.User?.FullName ?? "Unknown",
                AvatarUrl = tm.User?.AvatarUrl,
                IsLeader = tm.IsLeader,
                JoinedAt = tm.JoinedAt
            }).ToList(),
            PendingInvites = team.TeamInvites != null ? team.TeamInvites
                .Where(ti => ti.State == (byte)InviteState.Pending)
                .Select(ti => new TeamPendingInviteDto
                {
                    UserId = ti.ReceiverId,
                    FullName = ti.Receiver?.FullName ?? "Invited User",
                    AvatarUrl = ti.Receiver?.AvatarUrl
                }).ToList() : new List<TeamPendingInviteDto>()
        };
    }
}


