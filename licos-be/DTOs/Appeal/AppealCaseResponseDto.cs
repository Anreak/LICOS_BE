namespace licos_be.DTOs.Appeal;

public class AppealCaseResponseDto
{
    public Guid AppealCaseId { get; set; }
    public Guid CompetitionId { get; set; }
    public string? CompetitionTitle { get; set; }
    public Guid SubmissionId { get; set; }
    public string StatusCode { get; set; } = null!;
    public string AppealReason { get; set; } = null!;
    public string? ResolutionSummary { get; set; }
    public string? TargetScoreComponent { get; set; }

    public decimal? OfficialScoreValue { get; set; }
    public int? RankNumber { get; set; }

    public decimal OldFinalScore { get; set; }
    public int? OldRankNumber { get; set; }

    public Guid ConversationId { get; set; }

    public string? RequesterUserName { get; set; }
    public string? RequesterEmail { get; set; }

    public DateTime SubmittedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? AppealCloseAt { get; set; }
    public byte[] RowVersion { get; set; } = null!;

    public decimal? FinalResolvedScore { get; set; }
    public int TotalJudgesRequired { get; set; }
    public int TotalJudgesResponded { get; set; }
    public bool CurrentUserHasResolved { get; set; }
    public string? CurrentUserEventTypeCode { get; set; }

    public List<AppealEventResponseDto> Events { get; set; } = new();
}
