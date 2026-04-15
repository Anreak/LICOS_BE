using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class AppealCase
{
    public Guid AppealCaseId { get; set; }

    public Guid CompetitionId { get; set; }

    public Guid SubmissionId { get; set; }

    public Guid RequesterUserId { get; set; }

    public Guid DirectConversationId { get; set; }

    public Guid? OfficialScoreId { get; set; }

    public string StatusCode { get; set; } = null!;

    public DateTime SubmittedAt { get; set; }

    public DateTime? DueAt { get; set; }

    public Guid? AssignedOrganizerUserId { get; set; }

    public string AppealReason { get; set; } = null!;

    public string? ResolutionSummary { get; set; }

    public DateTime? ResolvedAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
    public decimal OldFinalScore { get; set; }

    public int? OldRankNumber { get; set; }

    public decimal? FinalResolvedScore { get; set; }

    public int TotalJudgesRequired { get; set; }

    public int TotalJudgesResponded { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<AppealEvent> AppealEvents { get; set; } = new List<AppealEvent>();

    public virtual User? AssignedOrganizerUser { get; set; }

    public virtual Conversation DirectConversation { get; set; } = null!;

    public virtual OfficialScore? OfficialScore { get; set; }

    public virtual User RequesterUser { get; set; } = null!;

    public virtual Submission Submission { get; set; } = null!;
}
