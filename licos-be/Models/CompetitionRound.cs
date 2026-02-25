using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class CompetitionRound
{
    public Guid RoundId { get; set; }

    public Guid? CompetitionId { get; set; }

    public string? Title { get; set; }

    public int OrderIndex { get; set; }

    public string? Description { get; set; }

    public string? SubmissionType { get; set; }

    public string? FileConfig { get; set; }

    public DateTime? StartTime { get; set; }

    public DateTime? EndTime { get; set; }

    public virtual Competition? Competition { get; set; }

    public virtual ICollection<RoundResult> RoundResults { get; set; } = new List<RoundResult>();
}
