using licos_be.Interfaces.Repositories;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Repositories;

public class PrizeRepository : IPrizeRepository
{
    private readonly LicosDbContext _context;

    public PrizeRepository(LicosDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Prize>> GetPrizesByCompetitionIdAsync(Guid competitionId)
    {
        return await _context.Prizes
            .Include(p => p.CertificateTemplate)
                .ThenInclude(ct => ct.BackgroundMedia)
            .Include(p => p.Rewards)
                .ThenInclude(r => r.Image)
            .Where(p => p.CompetitionId == competitionId)
            .ToListAsync();
    }

    public async Task<Prize?> GetPrizeByIdAsync(Guid prizeId)
    {
        return await _context.Prizes
            .Include(p => p.CertificateTemplate)
                .ThenInclude(ct => ct.BackgroundMedia)
            .Include(p => p.Rewards)
                .ThenInclude(r => r.Image)
            .FirstOrDefaultAsync(p => p.PrizeId == prizeId);
    }

    public async Task AddPrizeAsync(Prize prize)
    {
        await _context.Prizes.AddAsync(prize);
    }

    public async Task UpdatePrizeAsync(Prize prize)
    {
        _context.Prizes.Update(prize);
        await Task.CompletedTask;
    }

    public async Task AttachPrizeAsync(Prize prize)
    {
        _context.Prizes.Attach(prize);
        await Task.CompletedTask;
    }

    public async Task RemovePrizeAsync(Prize prize)
    {
        _context.Prizes.Remove(prize);
        await Task.CompletedTask;
    }

    // Prize Awards
    public async Task<IEnumerable<PrizeAward>> GetPrizeAwardsByCompetitionIdAsync(Guid competitionId)
    {
        return await _context.PrizeAwards
            .Include(pa => pa.Prize)
            .Include(pa => pa.Submission)
            .Include(pa => pa.Team)
            .Include(pa => pa.User)
            .Include(pa => pa.AwardedByUser)
            .Include(pa => pa.Media)
            .Where(pa => pa.CompetitionId == competitionId)
            .ToListAsync();
    }

    public async Task AddPrizeAwardBatchAsync(IEnumerable<PrizeAward> awards)
    {
        await _context.PrizeAwards.AddRangeAsync(awards);
    }

    public async Task DeletePrizeAwardsByCompetitionIdAsync(Guid competitionId)
    {
        var awards = await _context.PrizeAwards.Where(pa => pa.CompetitionId == competitionId).ToListAsync();
        _context.PrizeAwards.RemoveRange(awards);
    }

    public async Task UpdatePrizeAwardsMediaAsync(Guid competitionId, Guid? mediaId, Guid awardedByUserId)
    {
        var awards = await _context.PrizeAwards
            .Where(pa => pa.CompetitionId == competitionId)
            .ToListAsync();

        foreach (var award in awards)
        {
            award.MediaId = mediaId;
            award.IsAwarded = true;
            award.AwardedByUserId = awardedByUserId;
        }
    }

    public async Task ConfirmPrizeAwardsAsync(Guid competitionId, Guid awardedByUserId)
    {
        var awards = await _context.PrizeAwards
            .Where(pa => pa.CompetitionId == competitionId)
            .ToListAsync();

        foreach (var award in awards)
        {
            award.IsAwarded = true;
            award.AwardedByUserId = awardedByUserId;
        }
    }

    public async Task<PrizeAward?> GetPrizeAwardByIdAsync(Guid prizeAwardId)
    {
        return await _context.PrizeAwards
            .Include(pa => pa.Prize)
            .Include(pa => pa.Media)
            .FirstOrDefaultAsync(pa => pa.PrizeAwardId == prizeAwardId);
    }

    public async Task UpdateSinglePrizeAwardMediaAsync(Guid prizeAwardId, Guid? mediaId)
    {
        var award = await _context.PrizeAwards.FindAsync(prizeAwardId);
        if (award != null)
        {
            award.MediaId = mediaId;
        }
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}