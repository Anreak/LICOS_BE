using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class OfficialScore
{
    public Guid OfficialScoreId { get; set; }

    public Guid CompetitionId { get; set; }

    public Guid SubmissionId { get; set; }

    public Guid ScoredVersionId { get; set; }

    public string? ConsensusSummary { get; set; }

    public decimal OrganizerRawScore { get; set; }

    public decimal OrganizerNormalizedScore { get; set; }

    public int LikeCount { get; set; }

    public decimal LikeNormalizedScore { get; set; }

    public decimal FinalScore { get; set; }

    public int? RankNumber { get; set; }

    public bool IsPublished { get; set; }

    public DateTime? PublishedAt { get; set; }

    public DateTime? FinalizedAt { get; set; }

    public Guid? FinalizedByUserId { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<AppealCase> AppealCases { get; set; } = new List<AppealCase>();

    public virtual User? FinalizedByUser { get; set; }

    public virtual SubmissionVersion ScoredVersion { get; set; } = null!;

    public virtual Submission Submission { get; set; } = null!;

    public virtual User? UpdatedByUser { get; set; }
}
