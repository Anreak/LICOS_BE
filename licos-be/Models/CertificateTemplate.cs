using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class CertificateTemplate
{
    public Guid TemplateId { get; set; }

    public Guid? CompetitionId { get; set; }

    public string? BackgroundUrl { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual ICollection<CertTemplateField> CertTemplateFields { get; set; } = new List<CertTemplateField>();

    public virtual Competition? Competition { get; set; }
}
