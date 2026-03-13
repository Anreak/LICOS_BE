using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class JudgeScoreItem
{
    public Guid JudgeScoreItemId { get; set; }

    public Guid JudgeScoreSheetId { get; set; }

    public Guid CriterionId { get; set; }

    public decimal RawScore { get; set; }

    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ScoringCriterion Criterion { get; set; } = null!;

    public virtual JudgeScoreSheet JudgeScoreSheet { get; set; } = null!;
}
