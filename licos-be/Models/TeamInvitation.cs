using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class TeamInvitation
{
    public Guid TeamInvitationId { get; set; }

    public Guid CompetitionId { get; set; }

    public Guid TeamId { get; set; }

    public Guid InvitedUserId { get; set; }

    public Guid InvitedByUserId { get; set; }

    public string StatusCode { get; set; } = null!;

    public string? Message { get; set; }

    public DateTime SentAt { get; set; }

    public DateTime? RespondedAt { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public virtual User InvitedByUser { get; set; } = null!;

    public virtual User InvitedUser { get; set; } = null!;

    public virtual Team Team { get; set; } = null!;
}
