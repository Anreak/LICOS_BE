using licos_be.DTOs;
using licos_be.Models;

namespace licos_be.Interfaces.Services;

public interface ICertificateService
{
    // Template Management
    Task<CertificateTemplate?> GetTemplateAsync(Guid templateId);
    Task<Guid> CreateTemplateAsync(CertificateTemplate template, IEnumerable<CertTemplateField> fields, IFormFile? backgroundFile);
    Task UpdateTemplateAsync(Guid templateId, CertificateTemplate template, IEnumerable<CertTemplateField> fields, IFormFile? backgroundFile);
    Task DeleteTemplateAsync(Guid templateId);
    Task<IEnumerable<CertificateTemplate>> GetTemplatesByCreatedUserAsync(Guid userId);
    Task<bool> IsTemplateLockedAsync(Guid templateId);
    
    // Preview
    Task<byte[]> GeneratePreviewAsync(Guid? templateId, string? backgroundBase64, IEnumerable<CertTemplateField> fields);
    
    // Batch Generation
    Task GenerateBatchAsync(Guid competitionId);
    
    // Verification
    Task<object?> VerifyCertificateAsync(string certificateCode);

    // PDF Export
    Task<byte[]> GenerateCertificatePdfAsync(string certificateCode);
    Task<bool> IsUserAuthorizedToDownloadAsync(string certificateCode, Guid userId, string userRole);

    Task<IEnumerable<IssuedCertificateDto>> GetIssuedCertificatesByUserIdAsync(Guid userId);

    Task<IEnumerable<CertificateCardDto>> GetMyCertificatesAsync(Guid userId);

    Task<CertificateDetailDto?> GetCertificateDetailAsync(string certificateCode, Guid? userId = null, string? userRole = null);
}
