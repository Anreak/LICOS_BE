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
            throw new UnauthorizedAccessException("Bạn không có quyền xem thông tin đội này.");
        }

        // Rule Enforcement: Check for disqualification
        var participant = await _participantRepo.GetParticipantAsync(team.CompetitionId, viewerId);
        if (participant != null && participant.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified)
        {
            throw new UnauthorizedAccessException("Bạn đã bị loại khỏi cuộc thi này và không thể truy cập các tính năng của đội.");
        }

        var dto = await MapToDtoAsync(team);
        dto.HasPendingInvite = hasPendingInvite;
        return dto;
    }

    public async Task<TeamDto> CreateTeamAsync(Guid leaderId, TeamCreateDto dto)
    {
        var competition = await _teamRepo.GetCompetitionByIdAsync(dto.CompetitionId);
        if (competition == null) throw new KeyNotFoundException("Không tìm thấy cuộc thi.");

        if (competition.StatusCode == CompetitionStatusCode.Paused || competition.StatusCode == CompetitionStatusCode.Cancelled)
            throw new InvalidOperationException("Cuộc thi hiện tại không cho phép thực hiện thao tác này.");

        if (competition.ParticipationModeCode != ParticipationMode.Team)
        {
            throw new InvalidOperationException("Không thể tạo đội trong cuộc thi cá nhân.");
        }

        if (string.IsNullOrWhiteSpace(dto.TeamName))
        {
            throw new InvalidOperationException("Tên đội không được để trống.");
        }

        if (dto.TeamName.Length > 150)
            throw new InvalidOperationException("Tên đội không được vượt quá 150 ký tự.");

        if (dto.Description?.Length > 1000)
            throw new InvalidOperationException("Mô tả không được vượt quá 1000 ký tự.");

        if (DateTime.UtcNow > competition.RegistrationCloseAt)
            throw new InvalidOperationException("Đã hết hạn đăng ký.");

        var leaderUser = await _userRepo.GetUserByIdAsync(leaderId);
        if (leaderUser != null && leaderUser.Status == UserStatus.Prohibited)
            throw new InvalidOperationException("Bạn bị cấm tham gia vào bất kỳ cuộc thi nào.");

        var activeTeamCount = await _teamRepo.GetActiveTeamCountByCompetitionIdAsync(dto.CompetitionId);
        // MaxTeams not in schema  Eskip
        // if (competition.MaxTeams.HasValue && activeTeamCount >= competition.MaxTeams.Value)

        bool isTeamNameUnique = await _teamRepo.IsTeamNameUniqueAsync(dto.CompetitionId, dto.TeamName);
        if (!isTeamNameUnique)
            throw new InvalidOperationException("Tên đội phải là duy nhất trong cuộc thi này.");


        // Rule Enforcement: Check if user is disqualified
        var existingParticipant = await _participantRepo.GetParticipantAsync(dto.CompetitionId, leaderId);
        if (existingParticipant != null && existingParticipant.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified)
        {
            throw new InvalidOperationException("Bạn đã bị loại khỏi cuộc thi này và không thể tạo đội.");
        }

        // Uniqueness check: User cannot be in another team for this competition
        var userTeams = await _teamRepo.GetTeamMembersByCompetitionAsync(leaderId, dto.CompetitionId);
        if (userTeams.Any())
            throw new InvalidOperationException("Người dùng đã tham gia một đội khác trong cuộc thi này.");

        var team = new Team
        {
            CompetitionId = dto.CompetitionId,
            TeamName = dto.TeamName,
            TeamDescription = dto.Description,
            Status = TeamStatusCode.Draft, // Draft
            CreatedAt = DateTime.UtcNow
        };

        await _teamRepo.AddTeamAsync(team);

        var leaderMember = new TeamMember
        {
            Team = team,
            UserId = leaderId,
            IsLeader = true,
            State = true,
            JoinedAt = DateTime.UtcNow
        };

        await _teamRepo.AddTeamMemberAsync(leaderMember);

        var participant = await _participantService.EnrollTeamMemberAsync(dto.CompetitionId, leaderId);
        // JOIN CHAT
        await _chatService.AutoJoinCompetitionChatAsync(dto.CompetitionId, leaderId);

        // Auto-Cleanup: Void other pending invites for same competition
        var pendingInvites = await _teamRepo.GetPendingInvitesForUserAsync(leaderId);
        foreach (var existingInvite in pendingInvites.Where(i => i.Team.CompetitionId == dto.CompetitionId))
        {
            existingInvite.State = (byte)InviteState.Voided; // Voided
            await _teamRepo.UpdateTeamInviteAsync(existingInvite);
        }

        team.QualifiedAt = DateTime.UtcNow;

        // Promotion check (in case MinTeamMembers is 1)
        if (competition.MinTeamMembers.HasValue && 1 >= competition.MinTeamMembers.Value)
        {
            int retries = 3;
            bool saved = false;

            while (retries > 0 && !saved)
            {
                try
                {
                    var currentActiveTeamCount = await _teamRepo.GetActiveTeamCountByCompetitionIdAsync(dto.CompetitionId);
                    
                    if (competition.MaxTeams.HasValue && currentActiveTeamCount >= competition.MaxTeams.Value)
                    {
                        team.Status = TeamStatusCode.Waitlisted;
                        team.QualifiedAt = DateTime.UtcNow; 
                        if (participant != null && participant.RegistrationStatusCode == ParticipantRegistrationStatus.Approved)
                        {
                            participant.RegistrationStatusCode = ParticipantRegistrationStatus.Registered;
                        }
                    }
                    else
                    {
                        team.Status = TeamStatusCode.Participating;
                        _teamRepo.MarkCompetitionRowVersionAsModified(competition);
                        
                        if (participant != null)
                        {
                            participant.RegistrationStatusCode = ParticipantRegistrationStatus.Approved;
                            await _participantRepo.UpdateParticipantAsync(participant);
                        }
                    }

                    await _teamRepo.SaveChangesAsync();
                    saved = true;
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    retries--;
                    if (retries == 0) throw new InvalidOperationException("Hệ thống đang bận vì có quá nhiều lượt tham gia, vui lòng thử lại sau.");

                    var entry = ex.Entries.FirstOrDefault(e => e.Entity is Competition);
                    if (entry == null) throw;

                    await entry.ReloadAsync();
                }
                catch (DbUpdateException)
                {
                    throw new InvalidOperationException("Tên đội đã tồn tại trong cuộc thi này.");
                }
            }
        }
        else
        {
            try
            {
                await _teamRepo.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                throw new InvalidOperationException("Tên đội đã tồn tại trong cuộc thi này.");
            }
        }

        return await MapToDtoAsync(team);
    }

    public async Task UpdateTeamAsync(Guid leaderId, Guid teamId, TeamUpdateDto dto)
    {
        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) throw new KeyNotFoundException("Không tìm thấy đội.");

        if (team.Competition?.StatusCode == CompetitionStatusCode.Paused || team.Competition?.StatusCode == CompetitionStatusCode.Cancelled)
            throw new InvalidOperationException("Cuộc thi hiện tại không cho phép thực hiện thao tác này.");

        var leader = team.TeamMembers.FirstOrDefault(tm => tm.UserId == leaderId && tm.IsLeader == true);
        if (leader == null) throw new UnauthorizedAccessException("Chỉ trưởng đội mới có quyền cập nhật thông tin.");

        if (team.Competition?.ParticipationModeCode != ParticipationMode.Team)
            throw new InvalidOperationException("Không thể cập nhật thông tin đội trong cuộc thi cá nhân.");

        if (DateTime.UtcNow > team.Competition?.RegistrationCloseAt)
            throw new InvalidOperationException("Không thể cập nhật thông tin đội sau khi hết hạn đăng ký.");

        if (dto.TeamName != null)
        {
            if (string.IsNullOrWhiteSpace(dto.TeamName))
                throw new InvalidOperationException("Tên đội không được để trống.");

            if (dto.TeamName.Length > 150)
                throw new InvalidOperationException("Tên đội không được vượt quá 150 ký tự.");

            if (dto.TeamName != team.TeamName)
            {
                if (team.CompetitionId == Guid.Empty) throw new InvalidOperationException("Đội không thuộc về cuộc thi nào.");
                bool isTeamNameUnique = await _teamRepo.IsTeamNameUniqueAsync(team.CompetitionId, dto.TeamName);
                if (!isTeamNameUnique)
                    throw new InvalidOperationException("Tên đội phải là duy nhất trong cuộc thi này.");
            }
            team.TeamName = dto.TeamName;
        }

        if (dto.Description != null)
        {
            if (dto.Description.Length > 1000)
                throw new InvalidOperationException("Mô tả không được vượt quá 1000 ký tự.");

            team.TeamDescription = dto.Description;
        }

        await _teamRepo.UpdateTeamAsync(team);
        await _teamRepo.SaveChangesAsync();
        await BroadcastTeamUpdatedAsync(teamId, leaderId);
    }

    public async Task DeleteTeamAsync(Guid leaderId, Guid teamId)
    {
        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) throw new KeyNotFoundException("Không tìm thấy đội.");

        if (team.Competition?.StatusCode == CompetitionStatusCode.Paused || team.Competition?.StatusCode == CompetitionStatusCode.Cancelled)
            throw new InvalidOperationException("Cuộc thi hiện tại không cho phép thực hiện thao tác này.");

        var leader = team.TeamMembers.FirstOrDefault(tm => tm.UserId == leaderId && tm.IsLeader == true);
        if (leader == null) throw new UnauthorizedAccessException("Chỉ trưởng đội mới có quyền xóa đội.");

        if (DateTime.UtcNow > team.Competition?.RegistrationCloseAt)
            throw new InvalidOperationException("Không thể xóa đội sau khi hết hạn đăng ký.");        // Hard-delete team
        foreach (var member in team.TeamMembers.ToList())
        {
            if (team.CompetitionId != Guid.Empty)
            {
                await _participantService.UnenrollTeamMemberAsync(team.CompetitionId, member.UserId);
            }
            await _teamRepo.RemoveTeamMemberAsync(member);
        }

        bool wasParticipating = team.Status == TeamStatusCode.Participating;
        Guid? compId = team.CompetitionId;

        await _teamRepo.RemoveTeamAsync(team);
        await _teamRepo.SaveChangesAsync();

        if (wasParticipating && compId.HasValue && compId.Value != Guid.Empty)
        {
            await PromoteNextWaitlistedTeamAsync(compId.Value);
        }

        // 1. Notify original members (TEAM_KICKED) - triggers redirection to home for members
        var memberIds = team.TeamMembers
            .Where(tm => tm.UserId != leaderId)
            .Select(tm => tm.UserId)
            .Distinct()
            .ToList();

        var memberPayload = new
        {
            Type = "TEAM_KICKED",
            CompetitionId = team.CompetitionId,
            CreatedAt = DateTime.UtcNow
        };

        foreach (var uid in memberIds)
        {
            await _notificationService.SendToUser(uid, memberPayload);
        }

        // 2. Notify pending invitees (TEAM_INVITE_CANCELED) - triggers reload for invited users
        var inviteeIds = team.TeamInvites
            .Where(ti => ti.State == (byte)InviteState.Pending)
            .Select(ti => ti.ReceiverId)
            .Distinct()
            .ToList();

        var invitePayload = new
        {
            Type = "TEAM_INVITE_CANCELED",
            CompetitionId = team.CompetitionId,
            CreatedAt = DateTime.UtcNow
        };

        foreach (var uid in inviteeIds)
        {
            await _notificationService.SendToUser(uid, invitePayload);
        }
    }

    public async Task InviteMemberAsync(Guid leaderId, Guid teamId, InviteMemberDto dto)
    {
        var targetUser = await _userRepo.GetUserByIdAsync(dto.UserId);
        if (targetUser == null) throw new KeyNotFoundException("Không tìm thấy người dùng mục tiêu.");
        if (targetUser.Status == UserStatus.Prohibited)
            throw new InvalidOperationException("Người dùng mục tiêu bị cấm tham gia vào bất kỳ cuộc thi nào.");

        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) throw new KeyNotFoundException("Không tìm thấy đội.");

        var leader = team.TeamMembers.FirstOrDefault(tm => tm.UserId == leaderId && tm.IsLeader == true);
        if (leader == null) throw new UnauthorizedAccessException("Chỉ trưởng đội mới có quyền mời thành viên.");

        var competition = team.Competition;
        if (competition == null) throw new InvalidOperationException("Không tìm thấy cuộc thi.");

        if (competition.StatusCode == CompetitionStatusCode.Paused || competition.StatusCode == CompetitionStatusCode.Cancelled)
            throw new InvalidOperationException("Cuộc thi hiện tại không cho phép thực hiện thao tác này.");

        if (competition.ParticipationModeCode != ParticipationMode.Team)
            throw new InvalidOperationException("Không thể mời thành viên trong cuộc thi cá nhân.");

        if (DateTime.UtcNow > competition.RegistrationCloseAt)
            throw new InvalidOperationException("Đã hết hạn đăng ký.");

        // Rule Enforcement: Check if target user is disqualified
        var targetParticipant = await _participantRepo.GetParticipantAsync(team.CompetitionId, dto.UserId);
        if (targetParticipant != null && targetParticipant.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified)
        {
            throw new InvalidOperationException("Người dùng mục tiêu đã bị loại khỏi cuộc thi này và không thể được mời.");
        }

        // Strict Slot rule: Pending and Accepted count
        int currentSlots = team.TeamMembers.Count + team.TeamInvites.Count(ti => ti.State == (byte)InviteState.Pending);
        if (competition.MaxTeamMembers.HasValue && currentSlots >= competition.MaxTeamMembers.Value)
            throw new InvalidOperationException("Danh sách đội đã đầy (bao gồm các lời mời đang chờ).");

        // Uniqueness check: User already in a team for this competition
        if (team.CompetitionId == Guid.Empty) throw new InvalidOperationException("Đội không thuộc về cuộc thi nào.");
        var existingInCompetition = await _teamRepo.GetTeamMembersByCompetitionAsync(dto.UserId, team.CompetitionId);
        if (existingInCompetition.Any(tm => tm.TeamId != teamId))
            throw new InvalidOperationException("Người dùng này đã tham gia một đội khác.");

        var existingMember = await _teamRepo.GetTeamMemberAsync(teamId, dto.UserId);
        if (existingMember != null)
            throw new InvalidOperationException("Người dùng đã là thành viên của đội này.");

        var existingInvite = await _teamRepo.GetTeamInviteAsync(teamId, dto.UserId);
        if (existingInvite != null)
        {
            if (existingInvite.State == (byte)InviteState.Pending)
            {
                throw new InvalidOperationException("Người dùng đã có một lời mời đang chờ gia nhập đội này.");
            }
            else if (existingInvite.State == (byte)InviteState.Declined)
            {
                if (!dto.Force)
                    throw new DbUpdateConcurrencyException("Người dùng trước đó đã từ chối hoặc lời mời bị hủy. Sử dụng Force=true để mời lại.");

                existingInvite.State = (byte)InviteState.Pending;
                existingInvite.InvitedAt = DateTime.UtcNow;
                await _teamRepo.UpdateTeamInviteAsync(existingInvite);
            }
            else
            {
                // If the latest invite is Accepted or Voided, create a new one to keep history
                var newInvite = new TeamInvite
                {
                    TeamId = teamId,
                    ReceiverId = dto.UserId,
                    State = (byte)InviteState.Pending,
                    InvitedAt = DateTime.UtcNow
                };
                await _teamRepo.AddTeamInviteAsync(newInvite);
            }
        }
        else
        {
            var newInvite = new TeamInvite
            {
                TeamId = teamId,
                ReceiverId = dto.UserId,
                State = (byte)InviteState.Pending,
                InvitedAt = DateTime.UtcNow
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
        //    CreatedAt = DateTime.UtcNow
        //};
        //await _notificationRepo.AddNotificationAsync(notification);

        await _notificationService.NotifyTeamInviteAsync(
            dto.UserId,
            targetUser.FullName ?? "User",
            team.TeamName,
            competition.Title
        );

        await _teamRepo.SaveChangesAsync();
        await BroadcastTeamUpdatedAsync(teamId, leaderId);
    }

    public async Task RemoveMemberAsync(Guid leaderId, Guid teamId, Guid userId)
    {
        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) throw new KeyNotFoundException("Không tìm thấy đội.");

        if (team.Competition?.StatusCode == CompetitionStatusCode.Paused || team.Competition?.StatusCode == CompetitionStatusCode.Cancelled)
            throw new InvalidOperationException("Cuộc thi hiện tại không cho phép thực hiện thao tác này.");

        var leader = team.TeamMembers.FirstOrDefault(tm => tm.UserId == leaderId && tm.IsLeader == true);
        if (leader == null) throw new UnauthorizedAccessException("Chỉ trưởng đội mới có quyền xóa thành viên.");

        if (userId == leaderId) throw new InvalidOperationException("Trưởng đội không thể tự xóa chính mình.");

        var member = team.TeamMembers.FirstOrDefault(tm => tm.UserId == userId);
        if (member == null)
        {
            var pendingInvite = team.TeamInvites.FirstOrDefault(ti => ti.ReceiverId == userId && ti.State == (byte)InviteState.Pending);
            if (pendingInvite != null)
            {
                pendingInvite.State = (byte)InviteState.Voided;
                await _teamRepo.UpdateTeamInviteAsync(pendingInvite);
                await _teamRepo.SaveChangesAsync();

                // Trigger redirection for the invited user (Real-time only, no DB insert)
                await _notificationService.SendToUser(userId, new { 
                    Type = "TEAM_INVITE_CANCELED", 
                    CompetitionId = team.CompetitionId,
                    CreatedAt = DateTime.UtcNow 
                });

                await BroadcastTeamUpdatedAsync(teamId, leaderId, userId);
                return;
            }
            throw new KeyNotFoundException("Không tìm thấy thành viên hoặc lời mời đang chờ trong đội.");
        }

        if (team.Competition?.ParticipationModeCode != ParticipationMode.Team)
            throw new InvalidOperationException("Không thể xóa thành viên trong cuộc thi cá nhân.");

        if (DateTime.UtcNow > team.Competition?.RegistrationCloseAt)
        {
            throw new InvalidOperationException("Không thể xóa thành viên sau khi hết hạn đăng ký.");
        }

        await _teamRepo.RemoveTeamMemberAsync(member);

        if (team.CompetitionId != Guid.Empty)
        {
            await _participantService.UnenrollTeamMemberAsync(team.CompetitionId, userId);
        }

        // Status Demotion
        // Only count APPROVED or REGISTERED participants who are NOT disqualified
        var participants = await _participantRepo.GetParticipantsByCompetitionAsync(team.CompetitionId);
        int acceptedCount = team.TeamMembers
            .Where(tm => tm.UserId != userId)
            .Count(tm => {
                var p = participants.FirstOrDefault(pc => pc.UserId == tm.UserId);
                return p != null && p.RegistrationStatusCode != ParticipantRegistrationStatus.Disqualified && p.RegistrationStatusCode != ParticipantRegistrationStatus.Withdrawn;
            });

        bool wasParticipating = team.Status == TeamStatusCode.Participating;

        // RULE: Only demote if BEFORE registration deadline
        if (team.Competition?.MinTeamMembers.HasValue == true && acceptedCount < team.Competition.MinTeamMembers.Value)
        {
            if (DateTime.UtcNow <= team.Competition.RegistrationCloseAt)
            {
                if (wasParticipating && team.CompetitionId != Guid.Empty)
                {
                    foreach (var tm in team.TeamMembers.Where(m => m.UserId != userId))
                    {
                        var p = await _participantRepo.GetParticipantAsync(team.CompetitionId, tm.UserId);
                        if (p != null)
                        {
                            p.RegistrationStatusCode = ParticipantRegistrationStatus.Registered;
                            await _participantRepo.UpdateParticipantAsync(p);
                        }
                    }
                }
                team.Status = TeamStatusCode.Draft; // Draft
                team.QualifiedAt = null;
            }
        }

        await _teamRepo.SaveChangesAsync();

        if (team.Competition?.MinTeamMembers.HasValue == true && acceptedCount < team.Competition.MinTeamMembers.Value && wasParticipating && team.CompetitionId != Guid.Empty && DateTime.UtcNow <= team.Competition.RegistrationCloseAt)
        {
            await PromoteNextWaitlistedTeamAsync(team.CompetitionId);
        }
        
        // Notify the removed member separately to trigger redirection
        await _notificationService.SendToUser(userId, new { 
            Type = "TEAM_KICKED", 
            CompetitionId = team.CompetitionId,
            CreatedAt = DateTime.UtcNow 
        });

        await BroadcastTeamUpdatedAsync(teamId, leaderId, userId);
    }

    public async Task RespondInviteAsync(Guid userId, Guid teamId, RespondInviteDto dto)
    {
        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) throw new KeyNotFoundException("Không tìm thấy đội.");

        var invite = team.TeamInvites
            .Where(ti => ti.ReceiverId == userId && ti.State == (byte)InviteState.Pending)
            .FirstOrDefault();
        if (invite == null || (invite.State != (byte)InviteState.Pending)) throw new InvalidOperationException("Không tìm thấy lời mời đang chờ.");

        if (team.Competition?.StatusCode == CompetitionStatusCode.Paused || team.Competition?.StatusCode == CompetitionStatusCode.Cancelled)
            throw new InvalidOperationException("Cuộc thi hiện tại không cho phép thực hiện thao tác này.");

        if (dto.State == (byte)InviteState.Accepted) // Accept
        {
            if (DateTime.UtcNow > team.Competition?.RegistrationCloseAt)
                throw new InvalidOperationException("Hạn đăng ký đã kết thúc.");

            // Rule Enforcement: Check if user is disqualified
            var participant = await _participantRepo.GetParticipantAsync(team.CompetitionId, userId);
            if (participant != null && participant.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified)
            {
                throw new InvalidOperationException("Bạn đã bị loại khỏi cuộc thi này và không thể gia nhập bất kỳ đội nào.");
            }

            var joiningUser = await _userRepo.GetUserByIdAsync(userId);
            if (joiningUser != null && joiningUser.Status == UserStatus.Prohibited)
                throw new InvalidOperationException("Bạn bị cấm tham gia vào bất kỳ cuộc thi nào.");

            // Uniqueness check
            if (team.CompetitionId == null) throw new InvalidOperationException("Đội không thuộc về cuộc thi nào.");
            var otherParticipating = await _teamRepo.GetTeamMembersByCompetitionAsync(userId, team.CompetitionId);
            if (otherParticipating.Any(tm => tm.TeamId != teamId))
                throw new InvalidOperationException("Bạn đã là thành viên của một đội khác.");

            invite.State = (byte)InviteState.Accepted;

            var newMember = new TeamMember
            {
                TeamId = teamId,
                UserId = userId,
                IsLeader = false,
                State = true,
                JoinedAt = DateTime.UtcNow
            };
            await _teamRepo.AddTeamMemberAsync(newMember);

            CompetitionParticipant? newlyEnrolled = null;
            if (team.CompetitionId != Guid.Empty) 
            {
                newlyEnrolled = await _participantService.EnrollTeamMemberAsync(team.CompetitionId, userId);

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
            var participants = await _participantRepo.GetParticipantsByCompetitionAsync(team.CompetitionId);
            int newAcceptedCount = team.TeamMembers.Count(tm => {
                 var p = participants.FirstOrDefault(pc => pc.UserId == tm.UserId);
                 return p != null && p.RegistrationStatusCode != ParticipantRegistrationStatus.Disqualified && p.RegistrationStatusCode != ParticipantRegistrationStatus.Withdrawn;
            }) + 1; // +1 for the newly accepted member

            if (team.Competition?.MinTeamMembers.HasValue == true && newAcceptedCount >= team.Competition.MinTeamMembers.Value)
            {
                bool wasDraft = team.Status != TeamStatusCode.Participating && team.Status != TeamStatusCode.Waitlisted;

                if (wasDraft)
                {
                    int retries = 3;
                    bool saved = false;

                    while (retries > 0 && !saved)
                    {
                        try
                        {
                            var currentActiveTeamCount = await _teamRepo.GetActiveTeamCountByCompetitionIdAsync(team.CompetitionId);
                            
                            if (team.Competition.MaxTeams.HasValue && currentActiveTeamCount >= team.Competition.MaxTeams.Value)
                            {
                                team.Status = TeamStatusCode.Waitlisted;
                                team.QualifiedAt = DateTime.UtcNow;

                                if (newlyEnrolled != null && newlyEnrolled.RegistrationStatusCode == ParticipantRegistrationStatus.Approved)
                                {
                                    newlyEnrolled.RegistrationStatusCode = ParticipantRegistrationStatus.Registered;
                                }
                            }
                            else
                            {
                                team.Status = TeamStatusCode.Participating;
                                team.QualifiedAt = DateTime.UtcNow;
                                _teamRepo.MarkCompetitionRowVersionAsModified(team.Competition);

                                foreach (var tm in team.TeamMembers)
                                {
                                    var p = await _participantRepo.GetParticipantAsync(team.CompetitionId, tm.UserId);
                                    if (p != null)
                                    {
                                        p.RegistrationStatusCode = ParticipantRegistrationStatus.Approved;
                                        await _participantRepo.UpdateParticipantAsync(p);
                                    }
                                }

                                if (newlyEnrolled != null)
                                {
                                    newlyEnrolled.RegistrationStatusCode = ParticipantRegistrationStatus.Approved;
                                    await _participantRepo.UpdateParticipantAsync(newlyEnrolled);
                                }
                            }

                            await _teamRepo.SaveChangesAsync();
                            saved = true;
                        }
                        catch (DbUpdateConcurrencyException ex)
                        {
                            retries--;
                            if (retries == 0) throw new InvalidOperationException("Hệ thống đang bận vì có quá nhiều lượt tham gia, vui lòng thử lại sau.");

                            var entry = ex.Entries.FirstOrDefault(e => e.Entity is Competition);
                            if (entry == null) throw;

                            await entry.ReloadAsync();
                        }
                    }
                }
                else
                {
                    await _teamRepo.SaveChangesAsync();
                }
            }
            else
            {
                await _teamRepo.SaveChangesAsync();
            }
        }
        else if (dto.State == (byte)InviteState.Declined) // Decline
        {
            invite.State = (byte)InviteState.Declined;
        }
        else
        {
            throw new ArgumentException("Trạng thái phản hồi không hợp lệ.");
        }

        await _teamRepo.SaveChangesAsync();
        await BroadcastTeamUpdatedAsync(teamId, userId);
    }

    public async Task LeaveTeamAsync(Guid userId, Guid teamId)
    {
        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) throw new KeyNotFoundException("Không tìm thấy đội.");

        if (team.Competition?.StatusCode == CompetitionStatusCode.Paused || team.Competition?.StatusCode == CompetitionStatusCode.Cancelled)
            throw new InvalidOperationException("Cuộc thi hiện tại không cho phép thực hiện thao tác này.");

        var member = team.TeamMembers.FirstOrDefault(tm => tm.UserId == userId);
        if (member == null) throw new InvalidOperationException("Bạn không phải là thành viên chính thức của đội này.");

        if (team.Competition?.ParticipationModeCode != ParticipationMode.Team)
        {
            throw new InvalidOperationException("Không thể rời đội trong cuộc thi cá nhân.");
        }

        if (member.IsLeader == true)
        {
            throw new InvalidOperationException("Trưởng đội không thể rời đội. Hãy chuyển nhượng quyền đội trưởng hoặc xóa đội.");
        }

        if (DateTime.UtcNow > team.Competition?.RegistrationCloseAt)
            throw new InvalidOperationException("Không thể rời đội sau khi hết hạn đăng ký.");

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
        var participants = await _participantRepo.GetParticipantsByCompetitionAsync(team.CompetitionId);
        int acceptedCount = team.TeamMembers
            .Where(tm => tm.UserId != userId)
            .Count(tm => {
                var p = participants.FirstOrDefault(pc => pc.UserId == tm.UserId);
                return p != null && p.RegistrationStatusCode != ParticipantRegistrationStatus.Disqualified;
            });
            
        bool wasParticipating = team.Status == TeamStatusCode.Participating;

        if (team.Competition?.MinTeamMembers.HasValue == true && acceptedCount < team.Competition.MinTeamMembers.Value)
        {
            // RULE: Only demote if BEFORE registration deadline
            if (DateTime.UtcNow <= team.Competition.RegistrationCloseAt)
            {
                if (wasParticipating && team.CompetitionId != Guid.Empty)
                {
                    foreach (var tm in team.TeamMembers.Where(m => m.UserId != userId))
                    {
                        var p = await _participantRepo.GetParticipantAsync(team.CompetitionId, tm.UserId);
                        if (p != null)
                        {
                            p.RegistrationStatusCode = ParticipantRegistrationStatus.Registered;
                            await _participantRepo.UpdateParticipantAsync(p);
                        }
                    }
                }
                team.Status = TeamStatusCode.Draft; // Draft
                team.QualifiedAt = null;
            }
        }

        await _teamRepo.SaveChangesAsync();

        if (team.Competition?.MinTeamMembers.HasValue == true && acceptedCount < team.Competition.MinTeamMembers.Value && wasParticipating && team.CompetitionId != Guid.Empty && DateTime.UtcNow <= team.Competition.RegistrationCloseAt)
        {
            await PromoteNextWaitlistedTeamAsync(team.CompetitionId);
        }
        await BroadcastTeamUpdatedAsync(teamId, userId);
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
            var inviteRecord = allInvites
                .Where(ti => ti.ReceiverId == user.UserId)
                .OrderByDescending(ti => ti.InvitedAt)
                .FirstOrDefault();
            var participantRecord = participantsInCompetition.FirstOrDefault(pc => pc.UserId == user.UserId);
            
            string status = "Sẵn sàng";
            if (participantRecord != null && participantRecord.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified)
            {
                status = "Đã bị loại";
            }
            else if (memberRecord != null)
            {
                status = "Đã tham gia";
            }
            else if (inviteRecord != null)
            {
                if (inviteRecord.State == (byte)InviteState.Pending)
                    status = "Đã mời";
                else if (inviteRecord.State == (byte)InviteState.Declined)
                    status = "Đã từ chối";
            }

            result.Add(new UserSearchDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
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
            TeamName = ti.Team?.TeamName ?? "Không xác định",
            CompetitionId = ti.Team?.CompetitionId ?? Guid.Empty,
            CompetitionTitle = ti.Team?.Competition?.Title ?? "Không xác định",
            State = ti.State,
            InvitedAt = ti.InvitedAt
        });
    }

    public async Task TransferLeadershipAsync(Guid leaderId, Guid teamId, TransferLeadershipDto dto)
    {
        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) throw new KeyNotFoundException("Không tìm thấy đội.");

        if (team.Competition?.StatusCode == CompetitionStatusCode.Paused || team.Competition?.StatusCode == CompetitionStatusCode.Cancelled)
            throw new InvalidOperationException("Cuộc thi hiện tại không cho phép thực hiện thao tác này.");

        var currentLeader = team.TeamMembers.FirstOrDefault(tm => tm.UserId == leaderId && tm.IsLeader == true);
        if (currentLeader == null) throw new UnauthorizedAccessException("Chỉ đội trưởng mới có quyền chuyển nhượng quyền đội trưởng.");

        if (team.Competition?.ParticipationModeCode != ParticipationMode.Team)
            throw new InvalidOperationException("Không thể chuyển nhượng quyền đội trưởng trong cuộc thi cá nhân.");

        var newLeader = team.TeamMembers.FirstOrDefault(tm => tm.UserId == dto.NewUserId);
        if (newLeader == null)
            throw new KeyNotFoundException("Không tìm thấy người dùng mục tiêu trong đội.");

        using var transaction = await _teamRepo.BeginTransactionAsync();
        try
        {
            // 1. Remove leadership from current leader and save 
            // (Intermediate state with 0 leaders is allowed by the unique index)
            currentLeader.IsLeader = false;
            await _teamRepo.SaveChangesAsync();

            // 2. Assign leadership to new leader and save
            newLeader.IsLeader = true;
            await _teamRepo.SaveChangesAsync();

            await transaction.CommitAsync();
            
            await BroadcastTeamUpdatedAsync(teamId, leaderId);
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();
            throw; // Re-throw to be handled by controller/global handler
        }
    }

    private async Task BroadcastTeamUpdatedAsync(Guid teamId, Guid? excludeUserId = null, params Guid[] extraUserIds)
    {
        var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(teamId);
        if (team == null) return;
        
        var members = team.TeamMembers.Select(tm => tm.UserId).ToList();
        foreach (var id in extraUserIds)
        {
            members.Add(id);
        }
        
        var uniqueSubscribers = members.Distinct().ToList();
        if (excludeUserId.HasValue)
        {
            uniqueSubscribers.Remove(excludeUserId.Value);
        }

        var payload = new { Type = "TEAM_UPDATED", CreatedAt = DateTime.UtcNow };

        foreach (var uid in uniqueSubscribers)
        {
            await _notificationService.SendToUser(uid, payload);
        }
    }

    private async Task<TeamDto> MapToDtoAsync(Team team)
    {
        var participants = await _participantRepo.GetParticipantsByCompetitionAsync(team.CompetitionId);
        
        return new TeamDto
        {
            TeamId = team.TeamId,
            CompetitionId = team.CompetitionId,
            TeamName = team.TeamName,
            Description = team.TeamDescription,
            Status = team.Status, 
            MaxTeamSize = (int?)team.Competition?.MaxTeamMembers,
            RegistrationDeadline = team.Competition?.RegistrationCloseAt,
            Members = team.TeamMembers.Select(tm => {
                var p = participants.FirstOrDefault(pc => pc.UserId == tm.UserId);
                return new TeamMemberDto
                {
                    UserId = tm.UserId,
                    FullName = tm.User?.FullName ?? "Không xác định",
                    Email = tm.User?.Email,
                    AvatarUrl = tm.User?.AvatarUrl,
                    IsLeader = tm.IsLeader,
                    IsDisqualified = p != null && p.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified,
                    IsWithdrawn = p != null && p.RegistrationStatusCode == ParticipantRegistrationStatus.Withdrawn,
                    JoinedAt = tm.JoinedAt
                };
            }).ToList(),
            PendingInvites = team.TeamInvites != null ? team.TeamInvites
                .Where(ti => ti.State == (byte)InviteState.Pending)
                .Select(ti => new TeamPendingInviteDto
                {
                    UserId = ti.ReceiverId,
                    FullName = ti.Receiver?.FullName ?? "Người dùng được mời",
                    Email = ti.Receiver?.Email,
                    AvatarUrl = ti.Receiver?.AvatarUrl
                }).ToList() : new List<TeamPendingInviteDto>()
        };
    }

    public async Task PromoteNextWaitlistedTeamAsync(Guid competitionId)
    {
        int retries = 3;
        bool isPromoted = false;
        while (retries > 0 && !isPromoted)
        {
            try
            {
                var competition = await _teamRepo.GetCompetitionByIdAsync(competitionId);
                if (competition == null || !competition.MaxTeams.HasValue) return;

                var currentActiveTeamCount = await _teamRepo.GetActiveTeamCountByCompetitionIdAsync(competitionId);
                if (currentActiveTeamCount >= competition.MaxTeams.Value) return;

                var oldestWaitlistedTeam = await _teamRepo.GetOldestWaitlistedTeamAsync(competitionId);
                if (oldestWaitlistedTeam == null) return;

                oldestWaitlistedTeam.Status = TeamStatusCode.Participating;

                // Update row version to prevent concurrency issues
                _teamRepo.MarkCompetitionRowVersionAsModified(competition);

                // Ensure participants are properly updated
                foreach (var tm in oldestWaitlistedTeam.TeamMembers)
                {
                    var p = await _participantRepo.GetParticipantAsync(competitionId, tm.UserId);
                    if (p != null && p.RegistrationStatusCode == ParticipantRegistrationStatus.Registered)
                    {
                        p.RegistrationStatusCode = ParticipantRegistrationStatus.Approved;
                        await _participantRepo.UpdateParticipantAsync(p);
                    }
                }

                await _teamRepo.SaveChangesAsync();
                isPromoted = true;

                // Notify team members about the promotion
                await BroadcastTeamUpdatedAsync(oldestWaitlistedTeam.TeamId);
            }

            catch (DbUpdateConcurrencyException ex)
            {
                retries--;
                if (retries == 0) break; // don't infinite loop

                // CRITICAL: Clear EF's memory so it fetches the NEXT waitlisted team accurately
                _teamRepo.ClearTracking();
            }
        }
    }
}


