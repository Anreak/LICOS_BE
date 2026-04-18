using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class PrizeAward
{
    public Guid PrizeAwardId { get; set; }

    public Guid PrizeId { get; set; }

    public Guid CompetitionId { get; set; }

    public Guid? SubmissionId { get; set; }

    public Guid? UserId { get; set; }

    public Guid? TeamId { get; set; }

    public DateTime AwardedAt { get; set; }

    public Guid? AwardedByUserId { get; set; }

    public string? AwardNote { get; set; }

    public Guid? MediaId { get; set; }

    public bool IsAwarded { get; set; }

    public virtual User? AwardedByUser { get; set; }

    public virtual Competition Competition { get; set; } = null!;

    public virtual ICollection<IssuedCertificate> IssuedCertificates { get; set; } = new List<IssuedCertificate>();

    public virtual Media? Media { get; set; }

    public virtual Prize Prize { get; set; } = null!;

    public virtual Submission? Submission { get; set; }

    public virtual Team? Team { get; set; }

    public virtual User? User { get; set; }
}
