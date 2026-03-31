namespace licos_be.DTOs;

public class CertificateFieldDto
{
    public string FieldName { get; set; } = null!;
    public double X { get; set; } // Percentage (0-100)
    public double Y { get; set; } // Percentage (0-100)
    public double Width { get; set; } // Percentage (0-100)
    public double Height { get; set; } // Percentage (0-100)
    public string Style { get; set; } = null!; // JSON: { fontFamily, fontSize, color, fontWeight, textAlign }
}

public class CertificateTemplateCreateDto
{
    public string TemplateName { get; set; } = null!;
    public string? Description { get; set; }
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
