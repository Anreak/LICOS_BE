using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class IssuedCertificate
{
    public Guid CertId { get; set; }

    public Guid? ClaimId { get; set; }

    public Guid? UserId { get; set; }

    public string? CertUrl { get; set; }

    public DateTime? IssuedAt { get; set; }

    public virtual RewardClaim? Claim { get; set; }

    public virtual User? User { get; set; }
}
