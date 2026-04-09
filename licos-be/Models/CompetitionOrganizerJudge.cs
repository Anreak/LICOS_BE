using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class CompetitionOrganizerJudge
{
    public Guid CompetitionOrganizerJudgeId { get; set; }

    public Guid CompetitionId { get; set; }

    public Guid OrganizerUserId { get; set; }

    public Guid AssignedByUserId { get; set; }

    public DateTime AssignedAt { get; set; }

    public virtual User AssignedByUser { get; set; } = null!;

    public virtual Competition Competition { get; set; } = null!;

    public virtual User OrganizerUser { get; set; } = null!;
}
