using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class TeamMember
{
    public Guid TeamId { get; set; }

    public Guid UserId { get; set; }

    public bool? IsLeader { get; set; }

    public DateTime? JoinedAt { get; set; }

    public byte State { get; set; }

    public DateTime? InvitedAt { get; set; }

    public virtual Team Team { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
