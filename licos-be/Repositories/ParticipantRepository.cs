using licos_be.Constants;
using licos_be.Interfaces.Repositories;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Repositories;

public class ParticipantRepository : IParticipantRepository
{
    private readonly LicosDbContext _context;

    public ParticipantRepository(LicosDbContext context)
    {
        _context = context;
    }

    public async Task<CompetitionParticipant?> GetParticipantAsync(Guid competitionId, Guid userId)
    {
        return await _context.CompetitionParticipants
            .FirstOrDefaultAsync(p => p.CompetitionId == competitionId && p.UserId == userId);
    }

    public async Task<IEnumerable<CompetitionParticipant>> GetParticipantsByCompetitionAsync(Guid competitionId)
    {
        return await _context.CompetitionParticipants
            .Include(p => p.User)
            .Where(p => p.CompetitionId == competitionId)
            .ToListAsync();
    }

    public async Task AddParticipantAsync(CompetitionParticipant participant)
    {
        await _context.CompetitionParticipants.AddAsync(participant);
    }

    public async Task UpdateParticipantAsync(CompetitionParticipant participant)
    {
        var entry = _context.Entry(participant);
        if (entry.State == EntityState.Detached)
        {
            _context.CompetitionParticipants.Update(participant);
        }
        // If already tracked as 'Added', we don't call Update() because it would try to mark 
        // a temporary-key entity as 'Modified', which EF Core forbids.
        // Change tracker will handle the updates during SaveChangesAsync.
        await Task.CompletedTask;
    }

    public async Task RemoveParticipantAsync(CompetitionParticipant participant)
    {
        _context.CompetitionParticipants.Remove(participant);
        await Task.CompletedTask;
    }

    public async Task<int> CountApprovedParticipantsAsync(Guid competitionId)
    {
        return await _context.CompetitionParticipants
            .CountAsync(p => p.CompetitionId == competitionId && p.RegistrationStatusCode == ParticipantRegistrationStatus.Approved);
    }

    public async Task<int> CountTotalRegisteredParticipantsAsync(Guid competitionId)
    {
        return await _context.CompetitionParticipants
            .CountAsync(p => p.CompetitionId == competitionId 
                && p.RegistrationStatusCode != ParticipantRegistrationStatus.Withdrawn
                && p.RegistrationStatusCode != ParticipantRegistrationStatus.Disqualified);
    }

    public async Task<CompetitionParticipant?> GetNextWaitlistedParticipantAsync(Guid competitionId)
    {
        return await _context.CompetitionParticipants
            .Where(p => p.CompetitionId == competitionId && p.RegistrationStatusCode == ParticipantRegistrationStatus.Registered)
            .OrderBy(p => p.RegisteredAt)
            .FirstOrDefaultAsync();
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
