using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class ResultReport
{
    public Guid ReportId { get; set; }

    public Guid? ResultId { get; set; }

    public Guid? ReporterId { get; set; }

    public string? Description { get; set; }

    public string? EvidenceUrl { get; set; }

    public string? Status { get; set; }

    public Guid? ResolverId { get; set; }

    public string? Response { get; set; }

    public DateTime? ResolvedAt { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual User? Reporter { get; set; }

    public virtual User? Resolver { get; set; }

    public virtual RoundResult? Result { get; set; }
}
