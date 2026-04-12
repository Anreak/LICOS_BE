using System.ComponentModel.DataAnnotations;

namespace licos_be.DTOs;

public class CertificateFieldDto
{
    [Required]
    [MaxLength(50)]
    public string FieldName { get; set; } = null!;
    public double X { get; set; } // Percentage (0-100)
    public double Y { get; set; } // Percentage (0-100)
    public double Width { get; set; } // Percentage (0-100)
    public double Height { get; set; } // Percentage (0-100)

    [Required]
    [MaxLength(500)]
    public string Style { get; set; } = null!; // JSON: { fontFamily, fontSize, color, fontWeight, textAlign }
}

public class CertificateTemplateCreateDto
{
    [Required]
    [MaxLength(200)]
    public string TemplateName { get; set; } = null!;
    public string? Description { get; set; } // Skip validation per user request
    public List<CertificateFieldDto> Fields { get; set; } = new();
}

public class CertificatePreviewRequestDto
{
    public string? BackgroundBase64 { get; set; }
    public List<CertificateFieldDto> Fields { get; set; } = new();
}

public class CertificateTemplateDetailDto
{
    public Guid CertificateTemplateId { get; set; }
    public string TemplateName { get; set; } = null!;
    public string? BackgroundImageUrl { get; set; }
    public bool IsLocked { get; set; }
    public List<CertificateFieldDto> Fields { get; set; } = new();
}

public class IssuedCertificateDto
{
    public Guid IssuedCertificateId { get; set; }
    public string CertificateCode { get; set; } = null!;
    public string CompetitionTitle { get; set; } = null!;
    public DateTime IssuedAt { get; set; }
    public string? FileUrl { get; set; }
}

public class CertificateCardDto
{
    public string CompetitionName { get; set; } = null!;
    public string CertificateType { get; set; } = null!; // Rank 1, Participant, etc.
    public DateTime IssuedAt { get; set; }
    public string? ThumbnailUrl { get; set; }
    public string CertificateCode { get; set; } = null!;
}

public class CertificateDetailDto
{
    public string CompetitionName { get; set; } = null!;
    public string IssuedToName { get; set; } = null!;
    public DateTime IssuedAt { get; set; }
    public string? CertificateImageUrl { get; set; }
    public string? CertificateDescription { get; set; }
    public bool IsTeam { get; set; }
    public string? TeamDescription { get; set; }
    public List<CertificateTeamMemberDto> TeamMembers { get; set; } = new();
    public string CertificateCode { get; set; } = null!;
    public bool CanDownload { get; set; }
}

public class CertificateTeamMemberDto
{
    public string FullName { get; set; } = null!;
    public string? Role { get; set; }
}
