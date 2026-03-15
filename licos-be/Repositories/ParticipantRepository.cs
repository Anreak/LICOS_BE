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
        _context.CompetitionParticipants.Update(participant);
        await Task.CompletedTask;
    }

    public async Task RemoveParticipantAsync(CompetitionParticipant participant)
    {
        _context.CompetitionParticipants.Remove(participant);
        await Task.CompletedTask;
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
