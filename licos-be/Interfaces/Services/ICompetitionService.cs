using licos_be.DTOs;

namespace licos_be.Interfaces.Services;

public interface ICompetitionService
{
    Task<IReadOnlyCollection<CompetitionResponse>> ListAsync(
        Guid currentUserId,
        string? status,
        bool mine,
        CancellationToken cancellationToken);

    Task<CompetitionResponse> GetByIdAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<CompetitionResponse>> GetMentorReviewQueueAsync(
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<CompetitionResponse>> GetMentorMonitorQueueAsync(
        CancellationToken cancellationToken);

    Task<MentorMonitorDetailResponse> GetMentorMonitorDetailAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<MentorClosedCompetitionReportResponse> GetMentorClosedReportAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<OrganizerDashboardResponse> GetOrganizerDashboardAsync(
        Guid currentUserId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<CompetitionParticipantSummaryResponse>> GetParticipantsAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<OrganizerJudgeCandidateResponse>> GetOrganizerJudgeCandidatesAsync(
        CancellationToken cancellationToken);

    Task<CompetitionParticipantRemoveResponse> RemoveParticipantAsync(
        Guid competitionId,
        Guid participantId,
        Guid currentUserId,
        CompetitionParticipantRemoveRequest request,
        CancellationToken cancellationToken);

    Task<CompetitionTeamActionResponse> SuspendTeamAsync(
        Guid competitionId,
        Guid teamId,
        Guid currentUserId,
        CompetitionTeamActionRequest request,
        CancellationToken cancellationToken);

    Task<CompetitionTeamActionResponse> RemoveTeamAsync(
        Guid competitionId,
        Guid teamId,
        Guid currentUserId,
        CompetitionTeamActionRequest request,
        CancellationToken cancellationToken);

    Task<AuthCompetitionGroupedListResponse> GetAuthCompetitionListAsync(
        string? status,
        Guid? currentUserId,
        CancellationToken cancellationToken);

    Task<AuthCompetitionDetailResponse> GetAuthCompetitionDetailAsync(
        Guid competitionId,
        Guid? currentUserId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<ScoringCriterionResponse>> GetScoringCriteriaAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<ScoringCriterionResponse>> ReplaceScoringCriteriaAsync(
        Guid competitionId,
        Guid currentUserId,
        ScoringCriteriaReplaceRequest request,
        CancellationToken cancellationToken);

    Task<CompetitionResponse> CreateDraftAsync(
        Guid currentUserId,
        CompetitionUpsertRequest request,
        CancellationToken cancellationToken);

    Task<CompetitionResponse> UpdateCompetitionSettingsAsync(
        Guid competitionId,
        Guid currentUserId,
        CompetitionUpsertRequest request,
        CancellationToken cancellationToken);

    Task<CompetitionResponse> UpdateCompetitionConfigurationAsync(
        Guid competitionId,
        Guid currentUserId,
        CompetitionConfigurationUpdateRequest request,
        CancellationToken cancellationToken);

    Task<(bool IsDeleted, CompetitionResponse? Competition)> DeleteOrCancelAsync(
        Guid competitionId,
        Guid currentUserId,
        CancellationToken cancellationToken);

    Task<CompetitionResponse> SubmitMentorReviewAsync(
        Guid competitionId,
        Guid currentUserId,
        string? note,
        CancellationToken cancellationToken);

    Task<CompetitionResponse> MentorApproveAsync(
        Guid competitionId,
        Guid currentUserId,
        string? note,
        CancellationToken cancellationToken);

    Task<CompetitionResponse> MentorRejectAsync(
        Guid competitionId,
        Guid currentUserId,
        string? reason,
        CancellationToken cancellationToken);

    Task<CompetitionResponse> MentorSuspendAsync(
        Guid competitionId,
        Guid currentUserId,
        string? note,
        CancellationToken cancellationToken);

    Task<CompetitionResponse> MentorContinueAsync(
        Guid competitionId,
        Guid currentUserId,
        string? note,
        CancellationToken cancellationToken);

    Task<CompetitionForceCloseAppealsResult> ForceCloseAppealsForProceedAsync(
        Guid competitionId,
        Guid currentUserId,
        CompetitionForceCloseAppealsProceedRequest request,
        CancellationToken cancellationToken);
}
