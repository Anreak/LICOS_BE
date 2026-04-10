using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class JudgeScoreSheet
{
    public Guid JudgeScoreSheetId { get; set; }

    public Guid CompetitionId { get; set; }

    public Guid SubmissionId { get; set; }

    public Guid ScoredVersionId { get; set; }

    public Guid JudgeUserId { get; set; }

    public string? JudgeComment { get; set; }

    public decimal RawTotalScore { get; set; }

    public decimal NormalizedScore { get; set; }

    public bool IsFinalized { get; set; }

    public string Status { get; set; } = null!;

    public DateTime? FinalizedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<JudgeScoreItem> JudgeScoreItems { get; set; } = new List<JudgeScoreItem>();

    public virtual User JudgeUser { get; set; } = null!;

    public virtual SubmissionVersion ScoredVersion { get; set; } = null!;

    public virtual Submission Submission { get; set; } = null!;
}
