using licos_be.Interfaces.IRepositories;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;


namespace licos_be.Repositories
{
    public class OfficialScoreRepository : IOfficialScoreRepository
    {
        private readonly LicosDbContext _context;

        public OfficialScoreRepository(LicosDbContext context)
        {
            _context = context;
        }

        // =========================
        // QUERY
        // =========================
        public async Task<List<OfficialScore>> GetByCompetitionIdAsync(Guid competitionId)
        {
            return await _context.OfficialScores
                .Include(x => x.Submission)
                    .ThenInclude(s => s.Team)
                .Include(x => x.Submission)
                    .ThenInclude(s => s.CreatedByUser)
                .Where(x => x.CompetitionId == competitionId)
                .ToListAsync();
        }


        // =========================
        // COMMAND
        // =========================
        public async Task UpdateRangeAsync(List<OfficialScore> scores)
        {
            _context.OfficialScores.UpdateRange(scores);
            await _context.SaveChangesAsync();
        }
    }
}
