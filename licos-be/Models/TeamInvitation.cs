using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class TeamInvitation
{
    public Guid InviteId { get; set; }

    public Guid TeamId { get; set; }

    public Guid ReceiverId { get; set; }

    public string? Message { get; set; }

    public DateTime InvitedAt { get; set; }

    public byte State { get; set; }

    public virtual User Receiver { get; set; } = null!;

    public virtual Team Team { get; set; } = null!;
}
