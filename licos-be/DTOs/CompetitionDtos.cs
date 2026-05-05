namespace licos_be.DTOs;

public sealed class CompetitionUpsertRequest
{
    public required string CompetitionCode { get; init; }

    public required string Title { get; init; }

    public string? Summary { get; init; }

    public string? Description { get; init; }

    public string? RulesText { get; init; }

    public required string SubmissionDriveUrl { get; init; }

    public Guid? BannerId { get; init; }

    public IReadOnlyCollection<Guid> OrganizerJudgeUserIds { get; init; } = [];

    public required string ParticipationModeCode { get; init; }

    public required string EvaluationModeCode { get; init; }

    public required string FundingSourceCode { get; init; }

    public decimal TotalBudgetVnd { get; init; }

    public decimal OrganizerWeightPct { get; init; }

    public decimal LikeWeightPct { get; init; }

    public byte? MinTeamMembers { get; init; }

    public byte? MaxTeamMembers { get; init; }

    public int? MaxTeams { get; init; }

    public required DateTime RegistrationOpenAt { get; init; }

    public required DateTime RegistrationCloseAt { get; init; }

    public required DateTime SubmissionOpenAt { get; init; }

    public required DateTime SubmissionCloseAt { get; init; }

    public DateTime? VotingOpenAt { get; init; }

    public DateTime? VotingCloseAt { get; init; }

    public required DateTime ExpectedResultsPublishedAt { get; init; }

    public int? AppealReceptionDays { get; init; }
}

public sealed class CompetitionConfigurationUpdateRequest
{
    public required CompetitionUpsertRequest Settings { get; init; }

    public IReadOnlyCollection<ScoringCriterionUpsertRequest> Criteria { get; init; } = [];

    public required string ExpectedVersionToken { get; init; }
}

public sealed class CompetitionWorkflowActionRequest
{
    public string? Note { get; init; }
}

public sealed class CompetitionForceCloseAppealsProceedRequest
{
    public string? Reason { get; init; }
}

public sealed class CompetitionForceCloseAppealsResult
{
    public Guid CompetitionId { get; init; }

    public string PreviousStatus { get; init; } = string.Empty;

    public int ForceClosedAppealCount { get; init; }
}

public sealed class CompetitionForceCloseAppealsProceedResponse
{
    public Guid CompetitionId { get; init; }

    public string PreviousStatus { get; init; } = string.Empty;

    public string CurrentStatus { get; init; } = string.Empty;

    public int ForceClosedAppealCount { get; init; }

    public bool TransitionApplied { get; init; }

    public string? RuleCode { get; init; }

    public string? WarningCode { get; init; }

    public string? WarningMessage { get; init; }

    public DateTime OccurredAtUtc { get; init; }
}

public sealed class ScoringCriteriaReplaceRequest
{
    public IReadOnlyCollection<ScoringCriterionUpsertRequest> Criteria { get; init; } = [];
}

public sealed class ScoringCriterionUpsertRequest
{
    public string? CriterionCode { get; init; }

    public string? CriterionName { get; init; }

    public string? Description { get; init; }

    public decimal MaxScore { get; init; }

    public decimal WeightPct { get; init; }

    public int? SortOrder { get; init; }

    public bool IsActive { get; init; } = true;
}

public sealed class CompetitionMentorRejectRequest
{
    public string? Reason { get; init; }
}

public sealed class CompetitionResponse
{
    public required Guid CompetitionId { get; init; }

    public required string CompetitionCode { get; init; }

    public required string Title { get; init; }

    public string? Summary { get; init; }

    public string? Description { get; init; }

    public string? RulesText { get; init; }

    public required string SubmissionDriveUrl { get; init; }

    public Guid? BannerId { get; init; }

    public IReadOnlyCollection<Guid> OrganizerJudgeUserIds { get; init; } = [];

    public required string StatusCode { get; init; }

    public string? PreviousStatusCode { get; init; }

    public required string ParticipationModeCode { get; init; }

    public required string EvaluationModeCode { get; init; }

    public required string FundingSourceCode { get; init; }

    public decimal TotalBudgetVnd { get; init; }

    public decimal OrganizerWeightPct { get; init; }

    public decimal LikeWeightPct { get; init; }

    public byte? MinTeamMembers { get; init; }

    public byte? MaxTeamMembers { get; init; }

    public int? MaxTeams { get; init; }

    public DateTime RegistrationOpenAt { get; init; }

    public DateTime RegistrationCloseAt { get; init; }

    public DateTime SubmissionOpenAt { get; init; }

    public DateTime SubmissionCloseAt { get; init; }

    public DateTime ExpectedResultsPublishedAt { get; init; }

    public int? AppealReceptionDays { get; init; }

    public DateTime? VotingOpenAt { get; init; }

    public DateTime? VotingCloseAt { get; init; }

    public DateTime? ResultsPublishedAt { get; init; }

    public DateTime? AppealCloseAt { get; init; }

    public DateTime? ClosedAt { get; init; }

    public DateTime? ApprovedAt { get; init; }

    public Guid? ApprovedByUserId { get; init; }

    public required string MentorReviewStatusCode { get; init; }

    public DateTime? MentorReviewRequestedAt { get; init; }

    public Guid? MentorReviewRequestedByUserId { get; init; }

    public DateTime? MentorReviewedAt { get; init; }

    public Guid? MentorReviewedByUserId { get; init; }

    public string? MentorReviewNote { get; init; }

    public required Guid CreatedByUserId { get; init; }

    public string? CreatedByDisplayName { get; init; }

    public string? CreatedByEmail { get; init; }

    public string? CreatedByAvatarUrl { get; init; }

    public Guid? UpdatedByUserId { get; init; }

    public DateTime? PausedAt { get; init; }

    public Guid? PausedByUserId { get; init; }

    public string? PauseReason { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    public string? VersionToken { get; init; }
}

public sealed class OrganizerJudgeCandidateResponse
{
    public Guid UserId { get; init; }

    public string Email { get; init; } = string.Empty;

    public string? FullName { get; init; }

    public string? AvatarUrl { get; init; }
}

public sealed class OrganizerDashboardResponse
{
    public DateTime GeneratedAtUtc { get; init; }

    public OrganizerDashboardSummaryResponse Summary { get; init; } = new();

    public IReadOnlyCollection<OrganizerDashboardCompetitionResponse> Competitions { get; init; } = [];
}

public sealed class OrganizerDashboardSummaryResponse
{
    public int TotalCompetitions { get; init; }

    public int ActiveParticipants { get; init; }

    public int PendingSubmissions { get; init; }

    public int UnreadMessages { get; init; }
}

public sealed class OrganizerDashboardCompetitionResponse
{
    public Guid CompetitionId { get; init; }

    public string CompetitionCode { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string StatusCode { get; init; } = string.Empty;

    public string Group { get; init; } = "draft";

    public bool IsCreator { get; init; }

    public bool IsAssignedJudge { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime RegistrationOpenAt { get; init; }

    public DateTime RegistrationCloseAt { get; init; }

    public DateTime SubmissionOpenAt { get; init; }

    public DateTime SubmissionCloseAt { get; init; }

    public DateTime? ResultsPublishedAt { get; init; }

    public DateTime? AppealCloseAt { get; init; }

    public int ParticipantCount { get; init; }

    public int TeamCount { get; init; }

    public int SubmissionCount { get; init; }

    public int UnreadChatCount { get; init; }

    public int TimelineProgressPct { get; init; }
}

public sealed class OrganizerDashboardCompetitionData
{
    public Guid CompetitionId { get; init; }

    public string CompetitionCode { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string StatusCode { get; init; } = string.Empty;

    public bool IsCreator { get; init; }

    public bool IsAssignedJudge { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime RegistrationOpenAt { get; init; }

    public DateTime RegistrationCloseAt { get; init; }

    public DateTime SubmissionOpenAt { get; init; }

    public DateTime SubmissionCloseAt { get; init; }

    public DateTime? ResultsPublishedAt { get; init; }

    public DateTime? AppealCloseAt { get; init; }

    public int ParticipantCount { get; init; }

    public int TeamCount { get; init; }

    public int SubmissionCount { get; init; }

    public int PendingSubmissionCount { get; init; }

    public int UnreadChatCount { get; init; }
}

public sealed class MentorMonitorDetailResponse
{
    public DateTime GeneratedAtUtc { get; init; }

    public MentorMonitorCompetitionResponse Competition { get; init; } = new();

    public MentorMonitorMetricsResponse Metrics { get; init; } = new();

    public MentorMonitorControlsResponse Controls { get; init; } = new();

    public IReadOnlyCollection<MentorMonitorActivityLogResponse> ActivityLogs { get; init; } = [];
}

public sealed class MentorMonitorCompetitionResponse
{
    public Guid CompetitionId { get; init; }

    public string CompetitionCode { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string StatusCode { get; init; } = string.Empty;

    public string? PreviousStatusCode { get; init; }

    public DateTime RegistrationOpenAt { get; init; }

    public DateTime RegistrationCloseAt { get; init; }

    public DateTime SubmissionOpenAt { get; init; }

    public DateTime SubmissionCloseAt { get; init; }

    public DateTime? VotingOpenAt { get; init; }

    public DateTime? VotingCloseAt { get; init; }

    public DateTime? ResultsPublishedAt { get; init; }

    public DateTime? AppealCloseAt { get; init; }

    public DateTime? PausedAt { get; init; }

    public Guid? PausedByUserId { get; init; }

    public string? PauseReason { get; init; }
}

public sealed class MentorMonitorMetricsResponse
{
    public string ActiveStageCode { get; init; } = "UNKNOWN";

    public int RegisteredCount { get; init; }

    public int SubmissionCount { get; init; }

    public int OpenAppealCount { get; init; }
}

public sealed class MentorMonitorControlsResponse
{
    public bool CanSuspend { get; init; }

    public bool CanContinue { get; init; }
}

public sealed class MentorMonitorActivityLogResponse
{
    public Guid AuditLogId { get; init; }

    public DateTime OccurredAtUtc { get; init; }

    public string ActionCode { get; init; } = string.Empty;

    public Guid? ActorUserId { get; init; }

    public string? ActorDisplayName { get; init; }

    public string? ActorEmail { get; init; }

    public string? DetailsJson { get; init; }
}

public sealed class MentorClosedCompetitionReportResponse
{
    public DateTime GeneratedAtUtc { get; init; }

    public MentorClosedCompetitionHeaderResponse Competition { get; init; } = new();

    public decimal ApprovedBudgetVnd { get; init; }

    public decimal ActualUsedBudgetVnd { get; init; }

    public IReadOnlyCollection<MentorClosedCompetitionPrizeResponse> Prizes { get; init; } = [];

    public IReadOnlyCollection<MentorClosedCompetitionAwardEvidenceResponse> AwardEvidences { get; init; } = [];
}

public sealed class MentorClosedCompetitionHeaderResponse
{
    public Guid CompetitionId { get; init; }

    public string CompetitionCode { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string StatusCode { get; init; } = string.Empty;

    public DateTime? ClosedAt { get; init; }
}

public sealed class MentorClosedCompetitionPrizeResponse
{
    public Guid PrizeId { get; init; }

    public string PrizeName { get; init; } = string.Empty;

    public string? PrizeDescription { get; init; }

    public int? RankFrom { get; init; }

    public int? RankTo { get; init; }

    public decimal? MonetaryValue { get; init; }

    public IReadOnlyCollection<MentorClosedCompetitionPrizeRewardResponse> Rewards { get; init; } = [];
}

public sealed class MentorClosedCompetitionPrizeRewardResponse
{
    public Guid PrizeRewardId { get; init; }

    public string RewardName { get; init; } = string.Empty;

    public string? Description { get; init; }

    public int Quantity { get; init; }

    public decimal Value { get; init; }

    public string? ImageUrl { get; init; }
}

public sealed class MentorClosedCompetitionAwardEvidenceResponse
{
    public Guid PrizeAwardId { get; init; }

    public Guid PrizeId { get; init; }

    public string PrizeName { get; init; } = string.Empty;

    public Guid? UserId { get; init; }

    public string? UserName { get; init; }

    public Guid? TeamId { get; init; }

    public string? TeamName { get; init; }

    public DateTime AwardedAt { get; init; }

    public string? AwardNote { get; init; }

    public string? MediaUrl { get; init; }

    public bool IsAwarded { get; init; }

    public decimal CalculatedAwardValueVnd { get; init; }
}

public sealed class MentorMonitorMetricsData
{
    public int RegisteredCount { get; init; }

    public int SubmissionCount { get; init; }

    public int OpenAppealCount { get; init; }
}

public sealed class CompetitionConcurrencyConflictResponse
{
    public required string Message { get; init; }

    public DateTime? CurrentUpdatedAt { get; init; }

    public string? CurrentVersionToken { get; init; }
}

public sealed class ScoringCriterionResponse
{
    public Guid CriterionId { get; init; }

    public Guid CompetitionId { get; init; }

    public required string CriterionCode { get; init; }

    public required string CriterionName { get; init; }

    public string? Description { get; init; }

    public decimal MaxScore { get; init; }

    public decimal WeightPct { get; init; }

    public int SortOrder { get; init; }

    public bool IsActive { get; init; }

    public DateTime CreatedAt { get; init; }
}

public sealed class AuthCompetitionGroupedListResponse
{
    public DateTime GeneratedAtUtc { get; init; }

    public IReadOnlyCollection<AuthCompetitionSummaryResponse> Upcoming { get; init; } = [];

    public IReadOnlyCollection<AuthCompetitionSummaryResponse> Ongoing { get; init; } = [];

    public IReadOnlyCollection<AuthCompetitionSummaryResponse> Ended { get; init; } = [];
}

public sealed class AuthCompetitionSummaryResponse
{
    public Guid CompetitionId { get; init; }

    public required string CompetitionCode { get; init; }

    public required string Title { get; init; }

    public string? Summary { get; init; }

    public required string StatusCode { get; init; }

    public required string ParticipationModeCode { get; init; }

    public required string EvaluationModeCode { get; init; }

    public required string FundingSourceCode { get; init; }

    public decimal TotalBudgetVnd { get; init; }

    public DateTime CreatedAt { get; init; }

    public bool IsCurrentUserParticipating { get; init; }

    public DateTime RegistrationOpenAt { get; init; }

    public DateTime RegistrationCloseAt { get; init; }

    public DateTime SubmissionOpenAt { get; init; }

    public DateTime SubmissionCloseAt { get; init; }

    public DateTime? ResultsPublishedAt { get; init; }

    public DateTime? ClosedAt { get; init; }
}

public sealed class AuthCompetitionDetailResponse
{
    public Guid CompetitionId { get; init; }

    public required string CompetitionCode { get; init; }

    public required string Title { get; init; }

    public string? Summary { get; init; }

    public string? Description { get; init; }

    public string? RulesText { get; init; }

    public string? SubmissionDriveUrl { get; init; }

    public required string StatusCode { get; init; }

    public required string ParticipationModeCode { get; init; }

    public required string EvaluationModeCode { get; init; }

    public required string FundingSourceCode { get; init; }

    public decimal TotalBudgetVnd { get; init; }

    public decimal OrganizerWeightPct { get; init; }

    public decimal LikeWeightPct { get; init; }

    public byte? MinTeamMembers { get; init; }

    public byte? MaxTeamMembers { get; init; }

    public int? MaxTeams { get; init; }
    public int? ApprovedCount { get; set; }
    public int? RegisteredCount { get; set; }

    public DateTime RegistrationOpenAt { get; init; }

    public DateTime RegistrationCloseAt { get; init; }

    public DateTime SubmissionOpenAt { get; init; }

    public DateTime SubmissionCloseAt { get; init; }

    public DateTime? VotingOpenAt { get; init; }

    public DateTime? VotingCloseAt { get; init; }

    public DateTime? ResultsPublishedAt { get; init; }

    public DateTime? AppealCloseAt { get; init; }

    public DateTime? ClosedAt { get; init; }

    public required string MentorReviewStatusCode { get; init; }

    public DateTime? MentorReviewRequestedAt { get; init; }

    public string? BannerUrl { get; init; }

    public bool IsResultsPublished { get; set; }

    public IReadOnlyCollection<CompetitionPrizeResponse> Prizes { get; set; } = [];

    public IReadOnlyCollection<CompetitionMediaResponse> Gallery { get; set; } = [];

    public IReadOnlyCollection<CompetitionResultItemResponse> Results { get; set; } = [];

    public bool IsUserRegistered { get; set; }

    public string? UserRegistrationStatus { get; set; }

    public Guid? UserTeamId { get; set; }

    public string? UserTeamName { get; set; }

    public byte? UserTeamStatus { get; set; }

    public IReadOnlyCollection<UserPendingInviteResponse> UserPendingInvites { get; set; } = [];
}

public sealed class UserPendingInviteResponse
{
    public Guid InviteId { get; init; }

    public Guid TeamId { get; init; }

    public string TeamName { get; init; } = string.Empty;

    public DateTime InvitedAt { get; init; }
}

public sealed class CompetitionPrizeResponse
{
    public Guid PrizeId { get; init; }

    public required string PrizeName { get; init; }

    public string? PrizeDescription { get; init; }

    public int? RankFrom { get; init; }

    public int? RankTo { get; init; }

    public decimal? MonetaryValue { get; init; }

    public Guid? CertificateTemplateId { get; init; }

    public string? CertificateTemplateImageUrl { get; init; }

    public IReadOnlyCollection<CompetitionPrizeRewardResponse> Rewards { get; init; } = [];
}

public sealed class CompetitionPrizeRewardResponse
{
    public Guid PrizeRewardId { get; init; }

    public required string RewardName { get; init; }

    public string? Description { get; init; }

    public int Quantity { get; init; }

    public Guid? ImageId { get; init; }

    public string? ImageUrl { get; init; }
}

public sealed class CompetitionMediaResponse
{
    public Guid MediaId { get; init; }

    public required string Type { get; init; }

    public required string Url { get; init; }

    public DateTime? UploadedAt { get; init; }
}

public sealed class CompetitionResultItemResponse
{
    public Guid SubmissionId { get; init; }

    public long? Rank { get; init; }

    public string? OwnerDisplayName { get; init; }

    public required string OwnerTypeCode { get; init; }

    public decimal? FinalScore { get; init; }

    public decimal? OrganizerNormalizedScore { get; init; }

    public long? LikeCount { get; init; }

    public DateTime? LatestSubmittedAt { get; init; }
}

public sealed class CompetitionParticipantSummaryResponse
{
    public Guid ParticipantId { get; init; }

    public Guid CompetitionId { get; init; }

    public Guid UserId { get; init; }

    public string DisplayName { get; init; } = string.Empty;

    public string? Email { get; init; }

    public string? AvatarUrl { get; init; }

    public string RegistrationStatusCode { get; init; } = string.Empty;

    public DateTime RegisteredAt { get; init; }

    public DateTime? WithdrawnAt { get; init; }

    public DateTime? DisqualifiedAt { get; init; }

    public string? Notes { get; init; }

    public Guid? TeamId { get; init; }

    public string? TeamName { get; init; }

    public byte? TeamStatusCode { get; init; }

    public bool IsActiveTeamMember { get; init; }

    public bool IsTeamLeader { get; init; }
}

public sealed class CompetitionParticipantRemoveRequest
{
    public string? RemovalTypeCode { get; init; }

    public string? Reason { get; init; }

    public Guid? ReplacementCaptainUserId { get; init; }
}

public sealed class CompetitionParticipantRemoveResponse
{
    public required CompetitionParticipantSummaryResponse Participant { get; init; }

    public required string PreviousParticipantStatusCode { get; init; }

    public required string NewParticipantStatusCode { get; init; }

    public bool TeamMemberDeactivated { get; init; }

    public bool CaptainReassigned { get; init; }

    public Guid? TeamId { get; init; }

    public string? TeamName { get; init; }
}

public sealed class CompetitionTeamActionRequest
{
    public string? Reason { get; init; }
}

public sealed class CompetitionTeamActionResponse
{
    public Guid CompetitionId { get; init; }

    public Guid TeamId { get; init; }

    public string ActionCode { get; init; } = string.Empty;

    public int AffectedParticipantCount { get; init; }

    public string ParticipantStatusApplied { get; init; } = string.Empty;

    public byte TeamStatusCode { get; init; }

    public string? TeamSubmissionStatusCode { get; init; }

    public DateTime OccurredAtUtc { get; init; }
}
