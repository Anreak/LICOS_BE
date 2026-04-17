namespace licos_be.DTOs.Admin;

public sealed class AdminCompetitionStatusDemoListResponseDto
{
    public DateTime GeneratedAtUtc { get; init; }

    public IReadOnlyCollection<AdminCompetitionStatusDemoItemDto> Items { get; init; } = [];
}

public sealed class AdminCompetitionStatusDemoItemDto
{
    public Guid CompetitionId { get; init; }

    public required string CompetitionCode { get; init; }

    public required string Title { get; init; }

    public required string StatusCode { get; init; }

    public string? MentorReviewStatusCode { get; init; }

    public DateTime RegistrationOpenAt { get; init; }

    public DateTime RegistrationCloseAt { get; init; }

    public DateTime SubmissionOpenAt { get; init; }

    public DateTime SubmissionCloseAt { get; init; }

    public DateTime ExpectedResultsPublishedAt { get; init; }

    public DateTime? VotingOpenAt { get; init; }

    public DateTime? VotingCloseAt { get; init; }

    public DateTime? ResultsPublishedAt { get; init; }

    public DateTime? AppealCloseAt { get; init; }

    public int? AppealReceptionDays { get; init; }

    public bool IsSupportedForAdvanceDemo { get; init; }

    public bool IsActionBlocked { get; init; }

    public string? BlockingReason { get; init; }

    public string? NextRuleCode { get; init; }

    public string? NextStatusCode { get; init; }

    public DateTime? NextThresholdUtc { get; init; }

    public long PreviewShiftSeconds { get; init; }

    public required string PreviewNote { get; init; }
}

public sealed class AdminCompetitionStatusAdvanceResponseDto
{
    public Guid CompetitionId { get; init; }

    public required string PreviousStatusCode { get; init; }

    public required string CurrentStatusCode { get; init; }

    public string? NextRuleCode { get; init; }

    public string? NextStatusCode { get; init; }

    public DateTime? NextThresholdUtc { get; init; }

    public long AppliedShiftSeconds { get; init; }

    public DateTime ExecutedAtUtc { get; init; }

    public required AdminCompetitionStatusDemoTimelineSnapshotDto TimelineBefore { get; init; }

    public required AdminCompetitionStatusDemoTimelineSnapshotDto TimelineAfter { get; init; }

    public required AdminCompetitionStatusUpdateSummaryDto UpdateSummary { get; init; }
}

public sealed class AdminCompetitionStatusDemoTimelineSnapshotDto
{
    public DateTime RegistrationOpenAt { get; init; }

    public DateTime RegistrationCloseAt { get; init; }

    public DateTime SubmissionOpenAt { get; init; }

    public DateTime SubmissionCloseAt { get; init; }

    public DateTime ExpectedResultsPublishedAt { get; init; }

    public DateTime? VotingOpenAt { get; init; }

    public DateTime? VotingCloseAt { get; init; }

    public DateTime? ResultsPublishedAt { get; init; }

    public DateTime? AppealCloseAt { get; init; }
}

public sealed class AdminCompetitionStatusUpdateSummaryDto
{
    public DateTime EvaluatedAtUtc { get; init; }

    public int EvaluatedCount { get; init; }

    public int TransitionedCount { get; init; }

    public int WarningCount { get; init; }

    public IReadOnlyCollection<AdminCompetitionStatusUpdateDetailDto> Details { get; init; } = [];
}

public sealed class AdminCompetitionStatusUpdateDetailDto
{
    public Guid CompetitionId { get; init; }

    public required string PreviousStatusCode { get; init; }

    public string? NewStatusCode { get; init; }

    public string? RuleCode { get; init; }

    public string? WarningCode { get; init; }

    public string? WarningMessage { get; init; }

    public bool Transitioned { get; init; }
}
