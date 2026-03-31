using licos_be.Models;

namespace licos_be.Interfaces.Repositories;

public interface ICertificateRepository
{
    // Templates
    Task<CertificateTemplate?> GetTemplateByIdAsync(Guid templateId);
    Task<IEnumerable<CertificateTemplate>> GetTemplatesByCreatedUserAsync(Guid userId);
    Task AddTemplateAsync(CertificateTemplate template);
    Task UpdateTemplateAsync(CertificateTemplate template);
    Task DeleteTemplateAsync(CertificateTemplate template);
    
    // Fields
    Task<IEnumerable<CertTemplateField>> GetFieldsByTemplateIdAsync(Guid templateId);
    Task AddFieldsBatchAsync(IEnumerable<CertTemplateField> fields);
    Task RemoveFieldsByTemplateIdAsync(Guid templateId);
    
    // Issued Certificates
    Task<IssuedCertificate?> GetIssuedCertificateByIdAsync(Guid issuedCertificateId);
    Task<IssuedCertificate?> GetIssuedCertificateByUuidAsync(string certificateCode);
    Task<IEnumerable<IssuedCertificate>> GetIssuedCertificatesByUserIdAsync(Guid userId);
    Task<IEnumerable<IssuedCertificate>> GetMyCertificatesByUserIdAsync(Guid userId);
    Task AddIssuedCertificatesBatchAsync(IEnumerable<IssuedCertificate> certificates);

    // Prize Awards
    Task<IEnumerable<PrizeAward>> GetPrizeAwardsByCompetitionIdAsync(Guid competitionId);
    
    Task<bool> TemplateNameExistsAsync(Guid userId, string name, Guid? excludeTemplateId = null);

    Task SaveChangesAsync();
}
