using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class Conversation
{
    public Guid ConversationId { get; set; }

    public Guid CompetitionId { get; set; }

    public string ConversationTypeCode { get; set; } = null!;

    public string Title { get; set; } = null!;

    public Guid? InitiatorUserId { get; set; }

    public Guid CreatedByUserId { get; set; }

    public bool IsClosed { get; set; }

    public DateTime? ClosedAt { get; set; }

    public DateTime? LastMessageAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<AppealCase> AppealCases { get; set; } = new List<AppealCase>();

    public virtual Competition Competition { get; set; } = null!;

    public virtual ICollection<ConversationParticipant> ConversationParticipants { get; set; } = new List<ConversationParticipant>();

    public virtual User CreatedByUser { get; set; } = null!;

    public virtual User? InitiatorUser { get; set; }

    public virtual ICollection<Message> Messages { get; set; } = new List<Message>();
}
