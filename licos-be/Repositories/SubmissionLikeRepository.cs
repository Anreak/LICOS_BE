using licos_be.Interfaces.IRepositories;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Repositories
{
    public class SubmissionLikeRepository : ISubmissionLikeRepository
    {
        private readonly LicosDbContext _context;

        public SubmissionLikeRepository(LicosDbContext context)
        {
            _context = context;
        }

        public async Task<Dictionary<Guid, int>> GetLikeCountsByCompetitionAsync(Guid competitionId)
        {
            return await _context.SubmissionLikes
                .Where(x => x.Submission.CompetitionId == competitionId && x.IsActive)
                .GroupBy(x => x.SubmissionId)
                .Select(g => new
                {
                    SubmissionId = g.Key,
                    Count = g.Count()
                })
                .ToDictionaryAsync(x => x.SubmissionId, x => x.Count);
        }
    }
}
