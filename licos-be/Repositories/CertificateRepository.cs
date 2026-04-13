using licos_be.Interfaces.Repositories;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Repositories;

public class CertificateRepository : ICertificateRepository
{
    private readonly LicosDbContext _context;

    public CertificateRepository(LicosDbContext context)
    {
        _context = context;
    }

    public async Task<CertificateTemplate?> GetTemplateByIdAsync(Guid templateId)
    {
        return await _context.CertificateTemplates
            .Include(t => t.BackgroundMedia)
            .Include(t => t.CertTemplateFields)
            .Include(t => t.IssuedCertificates)
            .Include(t => t.Prizes)
                .ThenInclude(p => p.Competition)
            .FirstOrDefaultAsync(t => t.CertificateTemplateId == templateId);
    }

    public async Task<IEnumerable<CertificateTemplate>> GetTemplatesByCreatedUserAsync(Guid userId)
    {
        return await _context.CertificateTemplates
            .Where(t => t.CreatedByUserId == userId)
            .Include(t => t.BackgroundMedia)
            .ToListAsync();
    }

    public async Task AddTemplateAsync(CertificateTemplate template)
    {
        await _context.CertificateTemplates.AddAsync(template);
    }

    public async Task UpdateTemplateAsync(CertificateTemplate template)
    {
        _context.CertificateTemplates.Update(template);
        await Task.CompletedTask;
    }

    public async Task DeleteTemplateAsync(CertificateTemplate template)
    {
        // Actually delete template fields first if Cascade is not set (it usually is in EF, but being explicit)
        var fields = await _context.CertTemplateFields.Where(f => f.TemplateId == template.CertificateTemplateId).ToListAsync();
        _context.CertTemplateFields.RemoveRange(fields);
        _context.CertificateTemplates.Remove(template);
        await Task.CompletedTask;
    }

    public async Task<IEnumerable<CertTemplateField>> GetFieldsByTemplateIdAsync(Guid templateId)
    {
        return await _context.CertTemplateFields
            .Where(f => f.TemplateId == templateId)
            .ToListAsync();
    }

    public async Task AddFieldsBatchAsync(IEnumerable<CertTemplateField> fields)
    {
        await _context.CertTemplateFields.AddRangeAsync(fields);
    }

    public async Task RemoveFieldsByTemplateIdAsync(Guid templateId)
    {
        var fields = await _context.CertTemplateFields.Where(f => f.TemplateId == templateId).ToListAsync();
        _context.CertTemplateFields.RemoveRange(fields);
    }

    public async Task<IssuedCertificate?> GetIssuedCertificateByIdAsync(Guid issuedCertificateId)
    {
        return await _context.IssuedCertificates
            .Include(c => c.CertificateTemplate)
            .Include(c => c.Competition)
            .Include(c => c.User)
            .Include(c => c.Team)
            .FirstOrDefaultAsync(c => c.IssuedCertificateId == issuedCertificateId);
    }

    public async Task<IssuedCertificate?> GetIssuedCertificateByUuidAsync(string certificateCode)
    {
        return await _context.IssuedCertificates
            .Include(c => c.CertificateTemplate)
            .Include(c => c.Competition)
            .Include(c => c.User)
            .Include(c => c.Team)
                .ThenInclude(t => t!.TeamMembers)
                    .ThenInclude(tm => tm.User)
            .Include(c => c.PrizeAward)
            .ThenInclude(pa => pa!.Prize)
            .FirstOrDefaultAsync(c => c.CertificateCode == certificateCode);
    }

    public async Task<IEnumerable<IssuedCertificate>> GetIssuedCertificatesByUserIdAsync(Guid userId)
    {
        return await _context.IssuedCertificates
            .Where(c => c.UserId == userId)
            .Include(c => c.Competition)
            .Include(c => c.CertificateTemplate)
            .OrderByDescending(c => c.IssuedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<IssuedCertificate>> GetMyCertificatesByUserIdAsync(Guid userId)
    {
        var teamIds = await _context.TeamMembers
            .Where(tm => tm.UserId == userId)
            .Select(tm => tm.TeamId)
            .ToListAsync();

        return await _context.IssuedCertificates
            .Where(c => c.UserId == userId || (c.TeamId.HasValue && teamIds.Contains(c.TeamId.Value)))
            .Include(c => c.Competition)
            .Include(c => c.PrizeAward)
                .ThenInclude(pa => pa!.Prize)
            .OrderByDescending(c => c.IssuedAt)
            .ToListAsync();
    }

    public async Task AddIssuedCertificatesBatchAsync(IEnumerable<IssuedCertificate> certificates)
    {
        await _context.IssuedCertificates.AddRangeAsync(certificates);
    }

    public async Task<IEnumerable<PrizeAward>> GetPrizeAwardsByCompetitionIdAsync(Guid competitionId)
    {
        return await _context.PrizeAwards
            .Where(pa => pa.CompetitionId == competitionId)
            .Include(pa => pa.Prize)
                .ThenInclude(p => p.CertificateTemplate)
                    .ThenInclude(t => t!.BackgroundMedia)
            .Include(pa => pa.Prize)
                .ThenInclude(p => p.CertificateTemplate)
                    .ThenInclude(t => t!.CertTemplateFields)
            .Include(pa => pa.Competition)
            .Include(pa => pa.User)
            .Include(pa => pa.Team)
            .ToListAsync();
    }

    public async Task<bool> TemplateNameExistsAsync(Guid userId, string name, Guid? excludeTemplateId = null)
    {
        return await _context.CertificateTemplates
            .AnyAsync(t => t.CreatedByUserId == userId && 
                           t.TemplateName.ToLower() == name.ToLower() && 
                           (!excludeTemplateId.HasValue || t.CertificateTemplateId != excludeTemplateId.Value));
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
