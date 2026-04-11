using licos_be.Interfaces.IRepositories;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Repositories
{
    public class FinalizeRepository : IFinalizeRepository
    {
        private readonly LicosDbContext _context;

        public FinalizeRepository(LicosDbContext context)
        {
            _context = context;
        }

        public async Task<Competition?> GetByIdAsync(Guid competitionId)
        {
            return await _context.Competitions
                .Include(c => c.Submissions)
                .Include(c => c.CompetitionParticipants)
                .Include(c => c.PrizeAwards)
                .FirstOrDefaultAsync(x => x.CompetitionId == competitionId);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
