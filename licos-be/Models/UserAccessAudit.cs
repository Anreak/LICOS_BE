using System;

namespace licos_be.Models;

public partial class UserAccessAudit
{
    public Guid UserAccessAuditId { get; set; }

    public Guid UserId { get; set; }

    /// <summary>
    /// "APPROVED" or "REJECTED"
    /// </summary>
    public string Action { get; set; } = null!;

    public DateTime ActionAt { get; set; }

    public Guid ActionByUserId { get; set; }

    // Navigation properties
    public virtual User User { get; set; } = null!;

    public virtual User ActionByUser { get; set; } = null!;
}
