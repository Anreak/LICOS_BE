using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class CertificateTemplate
{
    public Guid CertificateTemplateId { get; set; }

    public string TemplateCode { get; set; } = null!;

    public string TemplateName { get; set; } = null!;

    public string? Description { get; set; }

    public string HtmlTemplate { get; set; } = null!;

    public Guid? BackgroundMediaId { get; set; }

    public bool IsActive { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }


    public virtual User CreatedByUser { get; set; } = null!;

    public virtual Media? BackgroundMedia { get; set; }

    public virtual ICollection<IssuedCertificate> IssuedCertificates { get; set; } = new List<IssuedCertificate>();

    public virtual ICollection<PrizeReward> PrizeRewards { get; set; } = new List<PrizeReward>();

    public virtual ICollection<CertTemplateField> CertTemplateFields { get; set; } = new List<CertTemplateField>();
}
