using licos_be.Interfaces.IRepositories;
using licos_be.Models;
using System;

namespace licos_be.Repositories
{
    public class ScoreRepository : IScoreRepository
    {
        private readonly LicosDbContext _context;

        public ScoreRepository(LicosDbContext context)
        {
            _context = context;
        }

        public async Task SaveScoreSheet(JudgeScoreSheet sheet)
        {
            await _context.JudgeScoreSheets.AddAsync(sheet);
            await _context.SaveChangesAsync();
        }

        public async Task SaveScoreItems(List<JudgeScoreItem> items)
        {
            await _context.JudgeScoreItems.AddRangeAsync(items);
            await _context.SaveChangesAsync();
        }
    }
}
