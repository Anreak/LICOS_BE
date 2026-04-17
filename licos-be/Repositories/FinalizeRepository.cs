using licos_be.Constants;
using licos_be.Interfaces.IRepositories;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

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

        public Task<IDbContextTransaction> BeginTransactionAsync()
        {
            return _context.Database.BeginTransactionAsync();
        }

        public Task<int> FinalizeCompetitionAsync(Guid competitionId, Guid userId, DateTime now)
        {
            return _context.Competitions
                .Where(x => x.CompetitionId == competitionId
                         && x.StatusCode != CompetitionStatusCode.Closed)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.PreviousStatusCode, x => x.StatusCode)
                    .SetProperty(x => x.StatusCode, _ => CompetitionStatusCode.Closed)
                    .SetProperty(x => x.ClosedAt, _ => now)
                    .SetProperty(x => x.UpdatedAt, _ => now)
                    .SetProperty(x => x.UpdatedByUserId, _ => userId));
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
