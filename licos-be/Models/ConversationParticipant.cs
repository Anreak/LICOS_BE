using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class ConversationParticipant
{
    public Guid ConversationParticipantId { get; set; }

    public Guid ConversationId { get; set; }

    public Guid UserId { get; set; }

    public string ParticipantRoleCode { get; set; } = null!;

    public bool IsActive { get; set; }

    public DateTime JoinedAt { get; set; }

    public DateTime? LeftAt { get; set; }

    public DateTime? LastReadAt { get; set; }
    public DateTime? ChatRestrictedUntil { get; set; }
    public virtual Conversation Conversation { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
