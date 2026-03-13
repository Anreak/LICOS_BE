using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class AccessRequest
{
    public Guid AccessRequestId { get; set; }

    public Guid? UserId { get; set; }

    public string RequestedEmail { get; set; } = null!;

    public string? GoogleSubject { get; set; }

    public string? RequestedDisplayName { get; set; }

    public string StatusCode { get; set; } = null!;

    public DateTime RequestedAt { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public Guid? ReviewedByUserId { get; set; }

    public string? DecisionNote { get; set; }

    public virtual User? ReviewedByUser { get; set; }

    public virtual User? User { get; set; }
}
