using licos_be.Constants;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Models;

namespace licos_be.Services;

public class ParticipantService : IParticipantService
{
    private readonly IParticipantRepository _participantRepo;
    private readonly ITeamRepository _teamRepo;
    private readonly IUserRepository _userRepo;

    public ParticipantService(IParticipantRepository participantRepo, ITeamRepository teamRepo, IUserRepository userRepo)
    {
        _participantRepo = participantRepo;
        _teamRepo = teamRepo;
        _userRepo = userRepo;
    }

    public async Task RegisterIndividualAsync(Guid competitionId, Guid userId)
    {
        var comp = await _teamRepo.GetCompetitionByIdAsync(competitionId);
        if (comp == null) throw new KeyNotFoundException("Competition not found.");
        if (comp.ParticipationModeCode == ParticipationMode.Team)
            throw new InvalidOperationException("This competition is for teams only.");
        if (DateTime.UtcNow > comp.RegistrationCloseAt)
            throw new InvalidOperationException("Registration closed.");

        var user = await _userRepo.GetUserByIdAsync(userId);
        if (user != null && user.Status == UserStatus.Prohibited)
            throw new InvalidOperationException("You are prohibited from participating in any competition.");

        var existing = await _participantRepo.GetParticipantAsync(competitionId, userId);
        if (existing != null)
        {
            if (existing.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified)
                throw new InvalidOperationException("You have been disqualified from this competition.");
            throw new InvalidOperationException("Already registered.");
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
    }

    public async Task UnregisterIndividualAsync(Guid competitionId, Guid userId)
    {
        var comp = await _teamRepo.GetCompetitionByIdAsync(competitionId);
        if (comp == null) throw new KeyNotFoundException("Competition not found.");
        if (DateTime.UtcNow > comp.RegistrationCloseAt)
            throw new InvalidOperationException("Registration closed.");

        var existing = await _participantRepo.GetParticipantAsync(competitionId, userId);
        if (existing == null) throw new KeyNotFoundException("Participant not found.");
        
        if (existing.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified)
             throw new InvalidOperationException("Cannot unregister because you are disqualified.");

        await _participantRepo.RemoveParticipantAsync(existing);
        await _participantRepo.SaveChangesAsync();
    }

    public async Task<CompetitionParticipant?> EnrollTeamMemberAsync(Guid competitionId, Guid userId)
    {
        var existing = await _participantRepo.GetParticipantAsync(competitionId, userId);
        if (existing != null)
        {
            if (existing.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified)
                 throw new InvalidOperationException("Cannot enroll. You have been disqualified from this competition.");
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
        if (existing == null) throw new KeyNotFoundException("Participant not found.");

        existing.RegistrationStatusCode = ParticipantRegistrationStatus.Disqualified;
        existing.DisqualifiedAt = DateTime.UtcNow;
        await _participantRepo.UpdateParticipantAsync(existing);

        // Remove from any teams as well in this competition
        var teamMembers = await _teamRepo.GetTeamMembersByCompetitionAsync(userId, competitionId);
        foreach (var tm in teamMembers)
        {
            // For now, we manually remove. A complete solution might need to check minimum members and demote team status,
            // but we'll do basic removal here
            await _teamRepo.RemoveTeamMemberAsync(tm);
            
            // Check status demotion
            var team = await _teamRepo.GetTeamWithMembersAndCompetitionAsync(tm.TeamId);
            if (team != null)
            {
                int acceptedCount = team.TeamMembers.Count(m => m.UserId != userId); // Count excluding the kicked user
                if (team.Competition?.MinTeamMembers.HasValue == true && acceptedCount < team.Competition.MinTeamMembers.Value)
                {
                    if (team.Status == TeamStatusCode.Participating)
                    {
                        foreach (var returningMember in team.TeamMembers.Where(m => m.UserId != userId))
                        {
                            var mp = await _participantRepo.GetParticipantAsync(team.CompetitionId, returningMember.UserId);
                            if (mp != null)
                            {
                                mp.RegistrationStatusCode = ParticipantRegistrationStatus.Registered;
                                await _participantRepo.UpdateParticipantAsync(mp);
                            }
                        }
                    }
                    team.Status = TeamStatusCode.Draft; // Draft
                    await _teamRepo.UpdateTeamAsync(team);
                }
            }
        }

        await _participantRepo.SaveChangesAsync();
    }
}
