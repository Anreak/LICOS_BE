using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class ScoringCriterion
{
    public Guid CriterionId { get; set; }

    public Guid CompetitionId { get; set; }

    public string CriterionCode { get; set; } = null!;

    public string CriterionName { get; set; } = null!;

    public string? Description { get; set; }

    public decimal MaxScore { get; set; }

    public decimal WeightPct { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Competition Competition { get; set; } = null!;

    public virtual ICollection<JudgeScoreItem> JudgeScoreItems { get; set; } = new List<JudgeScoreItem>();
}
