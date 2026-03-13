using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class TeamMember
{
    public Guid TeamMemberId { get; set; }

    public Guid CompetitionId { get; set; }

    public Guid TeamId { get; set; }

    public Guid ParticipantId { get; set; }

    public string RoleCode { get; set; } = null!;

    public bool IsActive { get; set; }

    public DateTime JoinedAt { get; set; }

    public DateTime? LeftAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual CompetitionParticipant CompetitionParticipant { get; set; } = null!;

    public virtual Team Team { get; set; } = null!;
}
