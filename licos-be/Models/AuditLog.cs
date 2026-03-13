using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class AuditLog
{
    public Guid AuditLogId { get; set; }

    public Guid? ActorUserId { get; set; }

    public string ActionCode { get; set; } = null!;

    public string EntityTypeCode { get; set; } = null!;

    public Guid? EntityId { get; set; }

    public Guid? CompetitionId { get; set; }

    public Guid? CorrelationId { get; set; }

    public string? DetailsJson { get; set; }

    public string? IpAddress { get; set; }

    public string? UserAgent { get; set; }

    public DateTime OccurredAt { get; set; }

    public virtual User? ActorUser { get; set; }

    public virtual Competition? Competition { get; set; }
}
