using licos_be.Interfaces.IRepositories;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Repositories
{
    public class CompetitionRepository : ICompetitionRepository
    {
        private readonly LicosDbContext _context;

        public CompetitionRepository(LicosDbContext context)
        {
            _context = context;
        }

        public async Task<Competition?> GetByIdAsync(Guid competitionId)
        {
            return await _context.Competitions
                .FirstOrDefaultAsync(x => x.CompetitionId == competitionId);
        }

        public async Task UpdateAsync(Competition competition)
        {
            _context.Competitions.Update(competition);
            await _context.SaveChangesAsync();
        }
    }
}
