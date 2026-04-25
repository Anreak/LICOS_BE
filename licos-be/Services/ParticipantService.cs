using licos_be.Constants;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Models;

namespace licos_be.Services;

public class ParticipantService : IParticipantService
{
    private readonly IParticipantRepository _participantRepo;
    private readonly ITeamRepository _teamRepo;
    private readonly IUserRepository _userRepo;
    private readonly IChatService _chatService;
    private readonly INotificationService _notificationService;

    public ParticipantService(IParticipantRepository participantRepo, ITeamRepository teamRepo, IUserRepository userRepo, IChatService chatService, INotificationService notificationService)
    {
        _participantRepo = participantRepo;
        _teamRepo = teamRepo;
        _userRepo = userRepo;
        _chatService = chatService;
        _notificationService = notificationService;
    }

    public async Task RegisterIndividualAsync(Guid competitionId, Guid userId)
    {
        var comp = await _teamRepo.GetCompetitionByIdAsync(competitionId);
        if (comp == null) throw new KeyNotFoundException("Không tìm thấy cuộc thi.");
        if (comp.StatusCode == CompetitionStatusCode.Paused || comp.StatusCode == CompetitionStatusCode.Cancelled)
            throw new InvalidOperationException("Cuộc thi hiện tại không cho phép thực hiện thao tác này.");
        if (comp.ParticipationModeCode == ParticipationMode.Team)
            throw new InvalidOperationException("Cuộc thi này chỉ dành cho đội nhóm.");
        if (DateTime.UtcNow > comp.RegistrationCloseAt)
            throw new InvalidOperationException("Thời gian đăng ký đã kết thúc.");

        var user = await _userRepo.GetUserByIdAsync(userId);
        if (user != null && user.Status == UserStatus.Prohibited)
            throw new InvalidOperationException("Bạn đã bị cấm tham gia vào bất kỳ cuộc thi nào.");

        var existing = await _participantRepo.GetParticipantAsync(competitionId, userId);
        if (existing != null)
        {
            if (existing.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified)
                throw new InvalidOperationException("Bạn đã bị loại khỏi cuộc thi này.");
            throw new InvalidOperationException("Đã đăng ký tham gia.");
        }

        var participant = new CompetitionParticipant
        {
            CompetitionId = competitionId,
            UserId = userId,
            RegistrationStatusCode = ParticipantRegistrationStatus.Approved,
            RegisteredAt = DateTime.UtcNow
        };
        await _participantRepo.AddParticipantAsync(participant);
        await _participantRepo.SaveChangesAsync();

        // ADD CHAT JOIN
        await _chatService.AutoJoinCompetitionChatAsync(competitionId, userId);
    }

    public async Task UnregisterIndividualAsync(Guid competitionId, Guid userId)
    {
        var comp = await _teamRepo.GetCompetitionByIdAsync(competitionId);
        if (comp == null) throw new KeyNotFoundException("Không tìm thấy cuộc thi.");
        if (comp.StatusCode == CompetitionStatusCode.Paused || comp.StatusCode == CompetitionStatusCode.Cancelled)
            throw new InvalidOperationException("Cuộc thi hiện tại không cho phép thực hiện thao tác này.");
        if (DateTime.UtcNow > comp.RegistrationCloseAt)
            throw new InvalidOperationException("Thời gian đăng ký đã kết thúc.");

        var existing = await _participantRepo.GetParticipantAsync(competitionId, userId);
        if (existing == null) throw new KeyNotFoundException("Bạn chưa đăng ký tham gia cuộc thi này.");
        
        if (existing.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified)
             throw new InvalidOperationException("Không thể hủy đăng ký vì bạn đã bị loại.");

        await _participantRepo.RemoveParticipantAsync(existing);
        await _participantRepo.SaveChangesAsync();
    }

    public async Task<CompetitionParticipant?> EnrollTeamMemberAsync(Guid competitionId, Guid userId)
    {
        var existing = await _participantRepo.GetParticipantAsync(competitionId, userId);
        if (existing != null)
        {
            if (existing.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified)
                 throw new InvalidOperationException("Không thể ghi danh. Bạn đã bị loại khỏi cuộc thi này.");
            return existing;
        }

        var participant = new CompetitionParticipant
        {
            CompetitionId = competitionId,
            UserId = userId,
            RegistrationStatusCode = ParticipantRegistrationStatus.Registered,
            RegisteredAt = DateTime.UtcNow
        };
        await _participantRepo.AddParticipantAsync(participant);
        // await _participantRepo.SaveChangesAsync(); // Removed to prevent early commit
        
        // ADD CHAT JOIN
        await _chatService.AutoJoinCompetitionChatAsync(competitionId, userId);
        return participant;
    }

    public async Task UnenrollTeamMemberAsync(Guid competitionId, Guid userId)
    {
        var existing = await _participantRepo.GetParticipantAsync(competitionId, userId);
        if (existing != null)
        {
            if (existing.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified)
                 return; // Keep history if disqualified

            await _participantRepo.RemoveParticipantAsync(existing);
            // await _participantRepo.SaveChangesAsync(); // Removed to prevent early commit
        }
    }

    public async Task KickParticipantAsync(Guid competitionId, Guid userId)
    {
        var existing = await _participantRepo.GetParticipantAsync(competitionId, userId);
        if (existing == null) throw new KeyNotFoundException("Không tìm thấy người tham gia.");

        existing.RegistrationStatusCode = ParticipantRegistrationStatus.Disqualified;
        existing.DisqualifiedAt = DateTime.UtcNow;
        await _participantRepo.UpdateParticipantAsync(existing);

        // REMOVE KHỎI CHAT
        await _chatService.RemoveUserFromCompetitionChatAsync(competitionId, userId);
        // NOTIFY USER
        await _notificationService.NotifyAsync(
            userId,
            "KICKED_FROM_COMPETITION",
            new Dictionary<string, string>
            {
                ["title"] = "Bạn đã bị loại",
                ["message"] = "Bạn đã bị loại khỏi cuộc thi và không thể tiếp tục tham gia."
            },
            sendEmail: false
        );
        // Keep member in team but check for status demotion
        var teamMembers = await _teamRepo.GetTeamMembersByCompetitionAsync(userId, competitionId);
        foreach (var tm in teamMembers)
        {
            var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(tm.TeamId);
            if (team != null)
            {
                // Only count participants who are NOT disqualified
                var participants = await _participantRepo.GetParticipantsByCompetitionAsync(competitionId);
                int validMemberCount = team.TeamMembers.Count(m => {
                    var p = participants.FirstOrDefault(pc => pc.UserId == m.UserId);
                    // m.UserId == userId is the one being disqualified now, so we exclude them
                    return m.UserId != userId && p != null && p.RegistrationStatusCode != ParticipantRegistrationStatus.Disqualified;
                });

                if (team.Competition?.MinTeamMembers.HasValue == true && validMemberCount < team.Competition.MinTeamMembers.Value)
                {
                    // RULE: Only demote if BEFORE registration deadline
                    if (DateTime.UtcNow <= team.Competition.RegistrationCloseAt)
                    {
                        if (team.Status == TeamStatusCode.Participating)
                        {
                            foreach (var remainingMember in team.TeamMembers.Where(m => m.UserId != userId))
                            {
                                var mp = await _participantRepo.GetParticipantAsync(team.CompetitionId, remainingMember.UserId);
                                if (mp != null && mp.RegistrationStatusCode != ParticipantRegistrationStatus.Disqualified)
                                {
                                    mp.RegistrationStatusCode = ParticipantRegistrationStatus.Registered;
                                    await _participantRepo.UpdateParticipantAsync(mp);
                                }
                            }
                        }
                        team.Status = TeamStatusCode.Draft; // Draft
                        team.QualifiedAt = null;
                        await _teamRepo.UpdateTeamAsync(team);
                    }
                }
            }
        }

        await _participantRepo.SaveChangesAsync();
    }
}
