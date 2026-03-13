using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class ApprovedAccount
{
    public Guid ApprovedAccountId { get; set; }

    public string Email { get; set; } = null!;

    public string? DisplayNameHint { get; set; }

    public string SourceTypeCode { get; set; } = null!;

    public string StatusCode { get; set; } = null!;

    public Guid? ApprovedByUserId { get; set; }

    public Guid? LinkedUserId { get; set; }

    public DateTime ImportedAt { get; set; }

    public DateTime ApprovedAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    public string? Notes { get; set; }

    public virtual User? ApprovedByUser { get; set; }

    public virtual User? LinkedUser { get; set; }
}
