using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class IssuedCertificate
{
    public Guid IssuedCertificateId { get; set; }

    public Guid CompetitionId { get; set; }

    public Guid CertificateTemplateId { get; set; }

    public Guid? PrizeAwardId { get; set; }

    public string RecipientTypeCode { get; set; } = null!;

    public Guid? UserId { get; set; }

    public Guid? TeamId { get; set; }

    public Guid? SubmissionId { get; set; }

    public string IssuedToName { get; set; } = null!;

    public string CertificateCode { get; set; } = null!;

    public string? FileUrl { get; set; }

    public DateTime IssuedAt { get; set; }

    public Guid IssuedByUserId { get; set; }

    public virtual CertificateTemplate CertificateTemplate { get; set; } = null!;

    public virtual Competition Competition { get; set; } = null!;

    public virtual User IssuedByUser { get; set; } = null!;

    public virtual PrizeAward? PrizeAward { get; set; }

    public virtual Submission? Submission { get; set; }

    public virtual Team? Team { get; set; }

    public virtual User? User { get; set; }
}
