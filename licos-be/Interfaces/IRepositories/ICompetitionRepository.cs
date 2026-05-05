using licos_be.DTOs;
using licos_be.Models;
using Microsoft.EntityFrameworkCore.Storage;

namespace licos_be.Interfaces.IRepositories;

public interface ICompetitionRepository
{
    Task<Competition?> GetByIdAsync(Guid competitionId);

    Task<IReadOnlyCollection<CompetitionResponse>> ListAsync(
        string? normalizedStatus,
        bool mine,
        Guid currentUserId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<CompetitionResponse>> GetMentorReviewQueueAsync(
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<CompetitionResponse>> GetMentorMonitorQueueAsync(
        CancellationToken cancellationToken);

    Task<MentorMonitorMetricsData> GetMentorMonitorMetricsAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<MentorMonitorActivityLogResponse>> GetMentorMonitorActivityLogsAsync(
        Guid competitionId,
        int take,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<MentorClosedCompetitionPrizeResponse>> GetMentorClosedReportPrizesAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<MentorClosedCompetitionAwardEvidenceResponse>> GetMentorClosedReportAwardEvidencesAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<OrganizerDashboardCompetitionData>> GetOrganizerDashboardCompetitionsAsync(
        Guid organizerUserId,
        CancellationToken cancellationToken);

    Task<int> GetUnreadNotificationCountAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<CompetitionParticipantSummaryResponse>> GetParticipantSummariesAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<CompetitionResponse?> GetByIdAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<AuthCompetitionSummaryResponse>> GetAuthSummariesAsync(
        string? normalizedStatus,
        Guid? currentUserId,
        CancellationToken cancellationToken);

    Task<AuthCompetitionDetailResponse?> GetAuthDetailAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<CompetitionPrizeResponse>> GetPrizesAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<CompetitionMediaResponse>> GetMediaAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<IEnumerable<Guid>> GetCompetitionMediaIdsAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<CompetitionResultItemResponse>> GetRankingAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<CompetitionParticipant?> GetParticipantAsync(
        Guid competitionId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<CompetitionParticipant?> GetParticipantByIdAsync(
        Guid competitionId,
        Guid participantId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<CompetitionParticipant>> GetParticipantsByUserIdsAsync(
        Guid competitionId,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<TeamMember>> GetActiveTeamMembersByUserAsync(
        Guid competitionId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<TeamMember>> GetActiveTeamMembersAsync(
        Guid teamId,
        CancellationToken cancellationToken);

    Task<Team?> GetTeamByIdAsync(
        Guid competitionId,
        Guid teamId,
        CancellationToken cancellationToken);

    Task<TeamMember?> GetTeamMemberAsync(
        Guid teamId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<int> CountActiveTeamMembersAsync(
        Guid teamId,
        CancellationToken cancellationToken);

    Task<int> CountActiveTeamsAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<int> CountParticipatingTeamsViolatingTeamSizeAsync(
        Guid competitionId,
        byte? minTeamMembers,
        byte? maxTeamMembers,
        CancellationToken cancellationToken);

    Task<Submission?> GetParticipantSubmissionAsync(
        Guid competitionId,
        Guid participantId,
        CancellationToken cancellationToken);

    Task<Submission?> GetTeamSubmissionAsync(
        Guid competitionId,
        Guid teamId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<AppealCase>> GetUnresolvedAppealCasesAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<(Guid TeamId, string TeamName, byte TeamStatus)?> GetUserTeamInfoAsync(
        Guid competitionId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<UserPendingInviteResponse>> GetPendingInvitesAsync(
        Guid competitionId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<bool> ExistsAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<ScoringCriterionResponse>> GetScoringCriteriaAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<Competition?> GetCompetitionAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<ScoringCriterion>> GetScoringCriteriaEntitiesAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<decimal>> GetActiveScoringCriteriaWeightsAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<decimal> GetCommittedPrizeMonetaryTotalAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Guid>> GetActiveOrganizerUserIdsAsync(
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<OrganizerJudgeCandidateResponse>> GetOrganizerJudgeCandidatesAsync(
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Guid>> GetActiveParticipantUserIdsAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<CompetitionOrganizerJudge>> GetOrganizerJudgeAssignmentsAsync(
        Guid competitionId,
        CancellationToken cancellationToken);

    Task<Media?> GetMediaByIdAsync(
        Guid mediaId,
        CancellationToken cancellationToken);

    void AddCompetition(Competition competition);

    void RemoveCompetition(Competition competition);

    void AddScoringCriteria(IEnumerable<ScoringCriterion> criteria);

    void RemoveScoringCriteria(IEnumerable<ScoringCriterion> criteria);

    void AddAuditLog(AuditLog auditLog);
    Task<IReadOnlyCollection<AuditLog>> GetAuditLogEntitiesAsync(Guid competitionId, CancellationToken cancellationToken);
    void RemoveAuditLogs(IEnumerable<AuditLog> auditLogs);

    void AddAppealEvents(IEnumerable<AppealEvent> appealEvents);

    void AddOrganizerJudgeAssignments(IEnumerable<CompetitionOrganizerJudge> assignments);

    void RemoveOrganizerJudgeAssignments(IEnumerable<CompetitionOrganizerJudge> assignments);

    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);

    Task<bool> IsUserRegisteredAsync(Guid competitionId, Guid userId);
}
