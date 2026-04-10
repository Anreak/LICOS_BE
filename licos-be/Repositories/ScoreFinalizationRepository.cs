using licos_be.Interfaces.IRepositories;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Repositories
{
    public class ScoreFinalizationRepository : IScoreFinalizationRepository
    {
        private readonly LicosDbContext _context;

        public ScoreFinalizationRepository(LicosDbContext context)
        {
            _context = context;
        }

        // =========================
        // QUERY
        // =========================
        public async Task<Competition?> GetByIdAsync(Guid competitionId)
        {
            return await _context.Competitions
                .FirstOrDefaultAsync(x => x.CompetitionId == competitionId);
        }

        // =========================
        // COMMAND
        // =========================
        public async Task UpdateAsync(Competition competition)
        {
            _context.Competitions.Update(competition);
            await _context.SaveChangesAsync();
        }
    }
}
