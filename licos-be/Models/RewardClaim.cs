using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class RewardClaim
{
    public Guid ClaimId { get; set; }

    public Guid? PrizeId { get; set; }

    public Guid? TeamId { get; set; }

    public Guid? ResultId { get; set; }

    public DateTime? AwardedAt { get; set; }

    public virtual ICollection<IssuedCertificate> IssuedCertificates { get; set; } = new List<IssuedCertificate>();

    public virtual Prize? Prize { get; set; }

    public virtual RoundResult? Result { get; set; }

    public virtual Team? Team { get; set; }
}
