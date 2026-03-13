using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class GoogleIdentity
{
    public Guid GoogleIdentityId { get; set; }

    public Guid UserId { get; set; }

    public string GoogleSubject { get; set; } = null!;

    public string GoogleEmail { get; set; } = null!;

    public bool EmailVerified { get; set; }

    public string? PictureUrl { get; set; }

    public DateTime? LastSeenAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
