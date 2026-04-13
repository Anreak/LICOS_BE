using System.Text.Json;
using licos_be.Constants;
using licos_be.DTOs;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Services;
using licos_be.Models;
using Microsoft.AspNetCore.Http;

namespace licos_be.Services;

public sealed class CompetitionService(
    ICompetitionRepository competitionRepository,
    INotificationService notificationService,
    ILogger<CompetitionService> logger) : ICompetitionService
{
    private const string StatusDraft = "DRAFT";
    private const string StatusPendingMentorReview = "PENDING_MENTOR_REVIEW";
    private const string StatusRegistrationOpen = "REGISTRATION_OPEN";
    private const string StatusSubmissionOpen = "SUBMISSION_OPEN";
    private const string StatusJudging = "JUDGING";
    private const string StatusPaused = "PAUSED";
    private const string StatusResultsPublished = "RESULTS_PUBLISHED";
    private const string StatusAppealOpen = "APPEAL_OPEN";
    private const string StatusAwarding = "AWARDING";
    private const string StatusClosed = "CLOSED";
    private const string StatusCancelled = "CANCELLED";

    private const string ParticipationIndividual = "INDIVIDUAL";
    private const string ParticipationTeam = "TEAM";

    private const string EvaluationOrganizerOnly = "ORGANIZER_ONLY";
    private const string EvaluationLikeOnly = "LIKE_ONLY";
    private const string EvaluationWeighted = "WEIGHTED";

    private const string FundingLab = "LAB";
    private const string FundingSelfRaised = "SELF_RAISED";

    private const string MentorReviewNotRequested = "NOT_REQUESTED";
    private const string MentorReviewPending = "PENDING";
    private const string MentorReviewApproved = "APPROVED";
    private const string MentorReviewRejected = "REJECTED";

    private const string TeamSizeRuleLockedAfterSubmissionOpenCode = "TEAM_SIZE_RULE_LOCKED_AFTER_SUBMISSION_OPEN";
    private const string TeamSizeRuleTighteningConflictCode = "TEAM_SIZE_RULE_TIGHTENING_CONFLICT";
    private const string SubmissionDriveUrlLockedAfterDraftCode = "SUBMISSION_DRIVE_URL_LOCKED_AFTER_DRAFT";
    private const string OrganizerJudgeAssignmentLockedAfterDraftCode = "ORGANIZER_JUDGE_ASSIGNMENT_LOCKED_AFTER_DRAFT";
    private const string OrganizerJudgesRequiredForScoringCode = "ORGANIZER_JUDGES_REQUIRED_FOR_SCORING";
    private const string OrganizerJudgeInvalidUserCode = "ORGANIZER_JUDGE_INVALID_USER";
    private const string BannerLockedAfterDraftCode = "BANNER_LOCKED_AFTER_DRAFT";
    private const string BannerPolicyViolationCode = "BANNER_POLICY_VIOLATION";

    private const string ParticipantRegistered = "REGISTERED";
    private const string ParticipantLegacyApproved = "APPROVED";
    private const string ParticipantWithdrawn = "WITHDRAWN";
    private const string ParticipantDisqualified = "DISQUALIFIED";

    private const string TeamActionSuspend = "SUSPEND_TEAM";
    private const string TeamActionRemove = "REMOVE_TEAM";

    private const string SubmissionStatusDisqualified = "DISQUALIFIED";
    private const string SubmissionStatusWithdrawn = "WITHDRAWN";

    private static readonly string[] MentorMonitorStatuses =
    [
        StatusRegistrationOpen,
        StatusSubmissionOpen,
        StatusJudging,
        StatusResultsPublished,
        StatusAppealOpen,
        StatusAwarding,
        StatusPaused
    ];

    private static readonly string[] MentorReviewableStatuses =
    [
        StatusPendingMentorReview,
        StatusRegistrationOpen,
        StatusSubmissionOpen,
        StatusJudging,
        StatusResultsPublished,
        StatusAppealOpen,
        StatusAwarding,
        StatusPaused
    ];

    private readonly ICompetitionRepository _competitionRepository = competitionRepository;
    private readonly INotificationService _notificationService = notificationService;
    private readonly ILogger<CompetitionService> _logger = logger;

    public async Task<IReadOnlyCollection<CompetitionResponse>> ListAsync(
        Guid currentUserId,
        string? status,
        bool mine,
        CancellationToken cancellationToken)
    {
        var normalizedStatus = NullIfWhiteSpace(status)?.ToUpperInvariant();
        return await _competitionRepository.ListAsync(normalizedStatus, mine, currentUserId, cancellationToken);
    }

    public async Task<CompetitionResponse> GetByIdAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        var competition = await _competitionRepository.GetByIdAsync(competitionId, cancellationToken);
        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        return competition;
    }

    public async Task<IReadOnlyCollection<CompetitionResponse>> GetMentorReviewQueueAsync(
        CancellationToken cancellationToken)
    {
        return await _competitionRepository.GetMentorReviewQueueAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<CompetitionResponse>> GetMentorMonitorQueueAsync(
        CancellationToken cancellationToken)
    {
        return await _competitionRepository.GetMentorMonitorQueueAsync(cancellationToken);
    }

    public async Task<MentorMonitorDetailResponse> GetMentorMonitorDetailAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        var competition = await _competitionRepository.GetCompetitionAsync(competitionId, cancellationToken);
        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        if (!MentorMonitorStatuses.Contains(competition.StatusCode, StringComparer.OrdinalIgnoreCase))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Only ongoing competitions can be monitored.");
        }

        var metrics = await _competitionRepository.GetMentorMonitorMetricsAsync(
            competitionId,
            cancellationToken);
        var logs = await _competitionRepository.GetMentorMonitorActivityLogsAsync(
            competitionId,
            take: 60,
            cancellationToken);

        var activeStageCode = ResolveMonitorActiveStageCode(
            competition.StatusCode,
            competition.PreviousStatusCode);
        var canContinue = string.Equals(competition.StatusCode, StatusPaused, StringComparison.OrdinalIgnoreCase)
            && CanResumePausedCompetition(competition.PreviousStatusCode);
        var canSuspend = !string.Equals(competition.StatusCode, StatusPaused, StringComparison.OrdinalIgnoreCase);

        return new MentorMonitorDetailResponse
        {
            GeneratedAtUtc = DateTime.UtcNow,
            Competition = new MentorMonitorCompetitionResponse
            {
                CompetitionId = competition.CompetitionId,
                CompetitionCode = competition.CompetitionCode,
                Title = competition.Title,
                StatusCode = competition.StatusCode,
                PreviousStatusCode = competition.PreviousStatusCode,
                RegistrationOpenAt = competition.RegistrationOpenAt,
                RegistrationCloseAt = competition.RegistrationCloseAt,
                SubmissionOpenAt = competition.SubmissionOpenAt,
                SubmissionCloseAt = competition.SubmissionCloseAt,
                VotingOpenAt = competition.VotingOpenAt,
                VotingCloseAt = competition.VotingCloseAt,
                ResultsPublishedAt = competition.ResultsPublishedAt,
                AppealCloseAt = competition.AppealCloseAt,
                PausedAt = competition.PausedAt,
                PausedByUserId = competition.PausedByUserId,
                PauseReason = competition.PauseReason
            },
            Metrics = new MentorMonitorMetricsResponse
            {
                ActiveStageCode = activeStageCode,
                RegisteredCount = metrics.RegisteredCount,
                SubmissionCount = metrics.SubmissionCount,
                OpenAppealCount = metrics.OpenAppealCount
            },
            Controls = new MentorMonitorControlsResponse
            {
                CanSuspend = canSuspend,
                CanContinue = canContinue
            },
            ActivityLogs = logs
        };
    }

    public async Task<OrganizerDashboardResponse> GetOrganizerDashboardAsync(
        Guid currentUserId,
        CancellationToken cancellationToken)
    {
        var competitions = await _competitionRepository.GetOrganizerDashboardCompetitionsAsync(
            currentUserId,
            cancellationToken);
        var unreadNotificationCount = await _competitionRepository.GetUnreadNotificationCountAsync(
            currentUserId,
            cancellationToken);

        var nowUtc = DateTime.UtcNow;
        var competitionCards = competitions
            .Select(competition => new OrganizerDashboardCompetitionResponse
            {
                CompetitionId = competition.CompetitionId,
                CompetitionCode = competition.CompetitionCode,
                Title = competition.Title,
                StatusCode = competition.StatusCode,
                Group = ResolveOrganizerDashboardGroup(competition.StatusCode),
                RegistrationOpenAt = competition.RegistrationOpenAt,
                RegistrationCloseAt = competition.RegistrationCloseAt,
                SubmissionOpenAt = competition.SubmissionOpenAt,
                SubmissionCloseAt = competition.SubmissionCloseAt,
                ResultsPublishedAt = competition.ResultsPublishedAt,
                AppealCloseAt = competition.AppealCloseAt,
                ParticipantCount = competition.ParticipantCount,
                TeamCount = competition.TeamCount,
                SubmissionCount = competition.SubmissionCount,
                UnreadChatCount = competition.UnreadChatCount,
                TimelineProgressPct = CalculateTimelineProgressPct(
                    competition.RegistrationOpenAt,
                    competition.SubmissionCloseAt,
                    nowUtc)
            })
            .OrderBy(competition => competition.Group switch
            {
                "ongoing" => 0,
                "draft" => 1,
                _ => 2
            })
            .ThenBy(competition => competition.SubmissionCloseAt)
            .ThenBy(competition => competition.CompetitionCode)
            .ToList();

        return new OrganizerDashboardResponse
        {
            GeneratedAtUtc = nowUtc,
            Summary = new OrganizerDashboardSummaryResponse
            {
                TotalCompetitions = competitions.Count,
                ActiveParticipants = competitions.Sum(x => x.ParticipantCount),
                PendingSubmissions = competitions.Sum(x => x.PendingSubmissionCount),
                UnreadMessages = unreadNotificationCount
            },
            Competitions = competitionCards
        };
    }

    public async Task<IReadOnlyCollection<CompetitionParticipantSummaryResponse>> GetParticipantsAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        var competition = await _competitionRepository.GetCompetitionAsync(competitionId, cancellationToken);
        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        var participants = await _competitionRepository.GetParticipantSummariesAsync(competitionId, cancellationToken);
        return participants
            .Select(NormalizeParticipantSummary)
            .ToList();
    }

    public async Task<IReadOnlyCollection<OrganizerJudgeCandidateResponse>> GetOrganizerJudgeCandidatesAsync(
        CancellationToken cancellationToken)
    {
        return await _competitionRepository.GetOrganizerJudgeCandidatesAsync(cancellationToken);
    }

    public async Task<CompetitionParticipantRemoveResponse> RemoveParticipantAsync(
        Guid competitionId,
        Guid participantId,
        Guid currentUserId,
        CompetitionParticipantRemoveRequest request,
        CancellationToken cancellationToken)
    {
        var removalType = NullIfWhiteSpace(request.RemovalTypeCode)?.ToUpperInvariant();
        if (removalType is not ParticipantWithdrawn and not ParticipantDisqualified)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "RemovalTypeCode must be WITHDRAWN or DISQUALIFIED.");
        }

        var reason = NullIfWhiteSpace(request?.Reason);
        if (reason is null)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "Reason is required.");
        }

        if (reason.Length > 1000)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "Reason must be 1000 characters or fewer.");
        }

        var competition = await _competitionRepository.GetCompetitionAsync(competitionId, cancellationToken);
        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        if (string.Equals(competition.StatusCode, StatusClosed, StringComparison.OrdinalIgnoreCase)
            || string.Equals(competition.StatusCode, StatusCancelled, StringComparison.OrdinalIgnoreCase))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Cannot remove participant because competition is CLOSED or CANCELLED.");
        }

        var participant = await _competitionRepository.GetParticipantByIdAsync(
            competitionId,
            participantId,
            cancellationToken);
        if (participant is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound, "Participant not found.");
        }

        var previousStatus = NormalizeParticipantStatusCode(participant.RegistrationStatusCode);
        if (!string.Equals(previousStatus, ParticipantRegistered, StringComparison.OrdinalIgnoreCase))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Participant is already withdrawn or disqualified.");
        }

        var now = DateTime.UtcNow;
        var teamMemberDeactivated = false;
        var captainReassigned = false;
        var teamSubmissionDisqualified = false;
        Guid? affectedTeamId = null;
        string? affectedTeamName = null;

        await using var transaction = await _competitionRepository.BeginTransactionAsync(cancellationToken);

        try
        {
            var activeMemberships = await _competitionRepository.GetActiveTeamMembersByUserAsync(
                competitionId,
                participant.UserId,
                cancellationToken);

            if (activeMemberships.Count > 1)
            {
                throw new CompetitionServiceException(
                    StatusCodes.Status409Conflict,
                    "Participant has multiple active team memberships. Resolve data consistency before removal.");
            }

            var activeMembership = activeMemberships.FirstOrDefault();
            if (activeMembership is not null)
            {
                affectedTeamId = activeMembership.TeamId;
                affectedTeamName = activeMembership.Team.TeamName;

                if (activeMembership.IsLeader)
                {
                    if (!request.ReplacementCaptainUserId.HasValue)
                    {
                        throw new CompetitionServiceException(
                            StatusCodes.Status409Conflict,
                            "ReplacementCaptainUserId is required when removing an active team captain.");
                    }

                    if (request.ReplacementCaptainUserId.Value == participant.UserId)
                    {
                        throw new CompetitionServiceException(
                            StatusCodes.Status400BadRequest,
                            "Replacement captain must be a different user.");
                    }

                    var replacementMember = await _competitionRepository.GetTeamMemberAsync(
                        activeMembership.TeamId,
                        request.ReplacementCaptainUserId.Value,
                        cancellationToken);

                    if (replacementMember is null
                        || !replacementMember.State
                        || replacementMember.Team.CompetitionId != competitionId
                        || replacementMember.Team.Status == TeamStatusCode.Deleted)
                    {
                        throw new CompetitionServiceException(
                            StatusCodes.Status409Conflict,
                            "Replacement captain must be an active member of the same team.");
                    }

                    var replacementParticipant = await _competitionRepository.GetParticipantAsync(
                        competitionId,
                        request.ReplacementCaptainUserId.Value,
                        cancellationToken);
                    var replacementStatus = NormalizeParticipantStatusCode(replacementParticipant?.RegistrationStatusCode);
                    if (replacementParticipant is null
                        || !string.Equals(replacementStatus, ParticipantRegistered, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new CompetitionServiceException(
                            StatusCodes.Status409Conflict,
                            "Replacement captain must have active participant status.");
                    }

                    activeMembership.IsLeader = false;
                    replacementMember.IsLeader = true;
                    captainReassigned = true;
                }

                activeMembership.State = false;
                activeMembership.IsLeader = false;
                teamMemberDeactivated = true;
            }

            participant.RegistrationStatusCode = removalType;
            participant.Notes = reason;
            participant.WithdrawnAt = string.Equals(removalType, ParticipantWithdrawn, StringComparison.OrdinalIgnoreCase)
                ? now
                : null;
            participant.DisqualifiedAt = string.Equals(removalType, ParticipantDisqualified, StringComparison.OrdinalIgnoreCase)
                ? now
                : null;

            if (string.Equals(competition.ParticipationModeCode, ParticipationIndividual, StringComparison.OrdinalIgnoreCase))
            {
                var participantSubmission = await _competitionRepository.GetParticipantSubmissionAsync(
                    competitionId,
                    participant.ParticipantId,
                    cancellationToken);
                if (participantSubmission is not null)
                {
                    ApplySubmissionRemovalStatus(participantSubmission, removalType, reason, now, currentUserId);
                }
            }
            else if (affectedTeamId.HasValue && competition.MinTeamMembers.HasValue)
            {
                var activeTeamMemberCount = await _competitionRepository.CountActiveTeamMembersAsync(
                    affectedTeamId.Value,
                    cancellationToken);

                if (activeTeamMemberCount < competition.MinTeamMembers.Value)
                {
                    var teamSubmission = await _competitionRepository.GetTeamSubmissionAsync(
                        competitionId,
                        affectedTeamId.Value,
                        cancellationToken);

                    if (teamSubmission is not null
                        && !string.Equals(teamSubmission.StatusCode, SubmissionStatusDisqualified, StringComparison.OrdinalIgnoreCase))
                    {
                        teamSubmission.StatusCode = SubmissionStatusDisqualified;
                        teamSubmission.DisqualifiedReason = $"Team member removal caused active size below MinTeamMembers ({competition.MinTeamMembers.Value}).";
                        teamSubmission.UpdatedByUserId = currentUserId;
                        teamSubmission.UpdatedAt = now;
                        teamSubmissionDisqualified = true;
                    }
                }
            }

            _competitionRepository.AddAuditLog(BuildAuditLog(
                actorUserId: currentUserId,
                actionCode: "COMPETITION_PARTICIPANT_REMOVED",
                entityId: participant.ParticipantId,
                competitionId: competition.CompetitionId,
                details: new
                {
                    ParticipantId = participant.ParticipantId,
                    ParticipantUserId = participant.UserId,
                    PreviousStatus = previousStatus,
                    NewStatus = removalType,
                    Reason = reason,
                    TeamId = affectedTeamId,
                    TeamName = affectedTeamName,
                    TeamMemberDeactivated = teamMemberDeactivated,
                    CaptainReassigned = captainReassigned,
                    TeamSubmissionDisqualified = teamSubmissionDisqualified
                }));

            await _competitionRepository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        try
        {
            var notificationMessage = $"Your participation in {competition.CompetitionCode} - {competition.Title} was marked as {removalType}.";
            await _notificationService.NotifyAsync(
                participant.UserId,
                NotificationTypes.ParticipantRemoved,
                new Dictionary<string, string>
                {
                    ["CompetitionName"] = competition.Title,
                    ["CompetitionCode"] = competition.CompetitionCode,
                    ["RemovalType"] = removalType,
                    ["Reason"] = reason,
                    ["title"] = "Participation Removed",
                    ["message"] = notificationMessage
                },
                sendEmail: true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to send participant removal notification. CompetitionId={CompetitionId}, ParticipantId={ParticipantId}",
                competitionId,
                participantId);
        }

        return new CompetitionParticipantRemoveResponse
        {
            Participant = NormalizeParticipantSummary(new CompetitionParticipantSummaryResponse
            {
                ParticipantId = participant.ParticipantId,
                CompetitionId = participant.CompetitionId,
                UserId = participant.UserId,
                DisplayName = string.IsNullOrWhiteSpace(participant.User.FullName)
                    ? participant.User.Email
                    : participant.User.FullName,
                Email = participant.User.Email,
                AvatarUrl = participant.User.AvatarUrl,
                RegistrationStatusCode = participant.RegistrationStatusCode,
                RegisteredAt = participant.RegisteredAt,
                WithdrawnAt = participant.WithdrawnAt,
                DisqualifiedAt = participant.DisqualifiedAt,
                Notes = participant.Notes,
                TeamId = affectedTeamId,
                TeamName = affectedTeamName,
                IsActiveTeamMember = false,
                IsTeamLeader = false
            }),
            PreviousParticipantStatusCode = previousStatus,
            NewParticipantStatusCode = removalType,
            TeamMemberDeactivated = teamMemberDeactivated,
            CaptainReassigned = captainReassigned,
            TeamSubmissionDisqualified = teamSubmissionDisqualified,
            TeamId = affectedTeamId,
            TeamName = affectedTeamName
        };
    }

    public async Task<CompetitionTeamActionResponse> SuspendTeamAsync(
        Guid competitionId,
        Guid teamId,
        Guid currentUserId,
        CompetitionTeamActionRequest request,
        CancellationToken cancellationToken)
    {
        return await ApplyTeamActionAsync(
            competitionId: competitionId,
            teamId: teamId,
            currentUserId: currentUserId,
            request: request,
            actionCode: TeamActionSuspend,
            participantStatusApplied: ParticipantDisqualified,
            teamStatusCode: TeamStatusCode.Draft,
            teamSubmissionStatusCode: SubmissionStatusDisqualified,
            auditActionCode: "COMPETITION_TEAM_SUSPENDED",
            cancellationToken: cancellationToken);
    }

    public async Task<CompetitionTeamActionResponse> RemoveTeamAsync(
        Guid competitionId,
        Guid teamId,
        Guid currentUserId,
        CompetitionTeamActionRequest request,
        CancellationToken cancellationToken)
    {
        return await ApplyTeamActionAsync(
            competitionId: competitionId,
            teamId: teamId,
            currentUserId: currentUserId,
            request: request,
            actionCode: TeamActionRemove,
            participantStatusApplied: ParticipantWithdrawn,
            teamStatusCode: TeamStatusCode.Deleted,
            teamSubmissionStatusCode: SubmissionStatusWithdrawn,
            auditActionCode: "COMPETITION_TEAM_REMOVED",
            cancellationToken: cancellationToken);
    }

    public async Task<AuthCompetitionGroupedListResponse> GetAuthCompetitionListAsync(
        string? status,
        CancellationToken cancellationToken)
    {
        var normalizedStatus = NullIfWhiteSpace(status)?.ToUpperInvariant();
        var nowUtc = DateTime.UtcNow;
        var competitions = await _competitionRepository.GetAuthSummariesAsync(normalizedStatus, cancellationToken);

        var upcoming = new List<AuthCompetitionSummaryResponse>();
        var ongoing = new List<AuthCompetitionSummaryResponse>();
        var ended = new List<AuthCompetitionSummaryResponse>();

        foreach (var competition in competitions)
        {
            if (!HasValidTimelineForAuthList(competition))
            {
                _logger.LogWarning(
                    "Competition {CompetitionId} excluded from auth list because timeline data is invalid.",
                    competition.CompetitionId);
                continue;
            }

            if (IsEndedCompetition(competition.StatusCode, competition.ClosedAt, nowUtc))
            {
                ended.Add(competition);
                continue;
            }

            if (nowUtc < competition.RegistrationOpenAt)
            {
                upcoming.Add(competition);
            }
            else
            {
                ongoing.Add(competition);
            }
        }

        var orderedUpcoming = upcoming
            .OrderBy(x => x.RegistrationOpenAt)
            .ThenBy(x => x.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var orderedOngoing = ongoing
            .OrderBy(x => x.RegistrationOpenAt)
            .ThenBy(x => x.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var orderedEnded = ended
            .OrderByDescending(x => x.ClosedAt ?? x.SubmissionCloseAt)
            .ThenBy(x => x.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new AuthCompetitionGroupedListResponse
        {
            GeneratedAtUtc = nowUtc,
            Upcoming = orderedUpcoming,
            Ongoing = orderedOngoing,
            Ended = orderedEnded
        };
    }

    public async Task<AuthCompetitionDetailResponse> GetAuthCompetitionDetailAsync(
        Guid competitionId,
        Guid? currentUserId,
        CancellationToken cancellationToken)
    {
        var competition = await _competitionRepository.GetAuthDetailAsync(competitionId, cancellationToken);
        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        if (!IsVisibleToAuthUser(competition.StatusCode))
        {
            throw new CompetitionServiceException(StatusCodes.Status403Forbidden);
        }

        var nowUtc = DateTime.UtcNow;
        var isResultsPublished = IsResultsVisibleForAuthUser(competition.StatusCode, competition.ResultsPublishedAt, nowUtc);
        var prizes = await _competitionRepository.GetPrizesAsync(competitionId, cancellationToken);
        var mediaItems = await _competitionRepository.GetMediaAsync(competitionId, cancellationToken);
        var filteredGallery = mediaItems
            .Where(m => m.Type == MediaTypes.GalleryImage || m.Type == MediaTypes.GalleryVideo || m.Type == "image" || m.Type == "video")
            .ToList();

        IReadOnlyCollection<CompetitionResultItemResponse> ranking = isResultsPublished
            ? await _competitionRepository.GetRankingAsync(competitionId, cancellationToken)
            : [];

        competition.Prizes = prizes;
        competition.Gallery = filteredGallery;
        competition.IsResultsPublished = isResultsPublished;
        competition.Results = ranking;

        if (currentUserId.HasValue)
        {
            var participant = await _competitionRepository.GetParticipantAsync(competitionId, currentUserId.Value, cancellationToken);
            if (participant is not null)
            {
                competition.IsUserRegistered = true;
                competition.UserRegistrationStatus = participant.RegistrationStatusCode;
            }

            var teamInfo = await _competitionRepository.GetUserTeamInfoAsync(competitionId, currentUserId.Value, cancellationToken);
            if (teamInfo.HasValue)
            {
                competition.UserTeamId = teamInfo.Value.TeamId;
                competition.UserTeamName = teamInfo.Value.TeamName;
                competition.UserTeamStatus = teamInfo.Value.TeamStatus;
            }

            competition.UserPendingInvites = await _competitionRepository.GetPendingInvitesAsync(
                competitionId,
                currentUserId.Value,
                cancellationToken);
        }

        return competition;
    }

    public async Task<IReadOnlyCollection<ScoringCriterionResponse>> GetScoringCriteriaAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        var exists = await _competitionRepository.ExistsAsync(competitionId, cancellationToken);
        if (!exists)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        return await _competitionRepository.GetScoringCriteriaAsync(competitionId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<ScoringCriterionResponse>> ReplaceScoringCriteriaAsync(
        Guid competitionId,
        Guid currentUserId,
        ScoringCriteriaReplaceRequest request,
        CancellationToken cancellationToken)
    {
        var competition = await _competitionRepository.GetCompetitionAsync(competitionId, cancellationToken);
        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        if (IsTerminalStatus(competition.StatusCode))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "Competition configuration is locked when status is CLOSED or CANCELLED.");
        }

        var effectiveStatus = GetEffectiveStatusCode(competition.StatusCode, competition.PreviousStatusCode);
        if (!IsSupportedEffectiveStatus(effectiveStatus))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                $"Competition configuration is locked when effective status is {effectiveStatus}.");
        }

        if (IsSubmissionOpenOrLater(effectiveStatus))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "Scoring criteria can only be edited before effective status reaches SUBMISSION_OPEN.");
        }

        if (!TryNormalizeScoringCriteria(
                request.Criteria,
                competition.EvaluationModeCode,
                out var normalizedCriteria,
                out var validationError))
        {
            throw new CompetitionServiceException(StatusCodes.Status400BadRequest, validationError);
        }

        var existingCriteria = await _competitionRepository.GetScoringCriteriaEntitiesAsync(competitionId, cancellationToken);

        var now = DateTime.UtcNow;
        await using var transaction = await _competitionRepository.BeginTransactionAsync(cancellationToken);
        try
        {
            if (existingCriteria.Count > 0)
            {
                _competitionRepository.RemoveScoringCriteria(existingCriteria);
                await _competitionRepository.SaveChangesAsync(cancellationToken);
            }

            var newCriteria = normalizedCriteria
                .Select(x => new ScoringCriterion
                {
                    CriterionId = Guid.NewGuid(),
                    CompetitionId = competitionId,
                    CriterionCode = x.CriterionCode,
                    CriterionName = x.CriterionName,
                    Description = x.Description,
                    MaxScore = x.MaxScore,
                    WeightPct = x.WeightPct,
                    SortOrder = x.SortOrder,
                    IsActive = x.IsActive,
                    CreatedAt = now
                })
                .ToList();

            if (newCriteria.Count > 0)
            {
                _competitionRepository.AddScoringCriteria(newCriteria);
            }

            competition.UpdatedByUserId = currentUserId;
            competition.UpdatedAt = now;

            _competitionRepository.AddAuditLog(BuildAuditLog(
                actorUserId: currentUserId,
                actionCode: "COMPETITION_SCORING_CRITERIA_REPLACED",
                entityId: competition.CompetitionId,
                competitionId: competition.CompetitionId,
                details: new
                {
                    CriteriaCount = newCriteria.Count,
                    ActiveCriteriaCount = newCriteria.Count(x => x.IsActive)
                }));

            await _competitionRepository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return newCriteria
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.CriterionCode)
                .Select(MapScoringCriterion)
                .ToList();
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<CompetitionResponse> CreateDraftAsync(
        Guid currentUserId,
        CompetitionUpsertRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryNormalizeRequest(request, out var normalized, out var validationError))
        {
            throw new CompetitionServiceException(StatusCodes.Status400BadRequest, validationError);
        }

        await ValidateBannerPolicyForCreateOrUpdateAsync(
            competitionId: null,
            bannerId: normalized.BannerId,
            statusCodeForViolation: StatusCodes.Status409Conflict,
            cancellationToken: cancellationToken);

        IReadOnlyCollection<Guid> activeOrganizerIds = [];
        if (RequiresOrganizerJudgeAssignments(normalized.EvaluationModeCode))
        {
            activeOrganizerIds = await _competitionRepository.GetActiveOrganizerUserIdsAsync(cancellationToken);
            if (!activeOrganizerIds.Contains(currentUserId))
            {
                throw new CompetitionServiceException(
                    StatusCodes.Status400BadRequest,
                    "CREATOR_MUST_BE_ACTIVE_ORGANIZER: Competition creator must be an ACTIVE user with active ORGANIZER role.");
            }
        }

        var organizerJudgeAssignmentsForCreate = ResolveOrganizerJudgeAssignmentsForCreate(
            currentUserId,
            normalized.EvaluationModeCode,
            normalized.OrganizerJudgeUserIds,
            activeOrganizerIds);

        _logger.LogInformation(
            "CreateDraft requested. UserId={UserId}, CompetitionCode={CompetitionCode}, EvaluationMode={EvaluationMode}, RequestedJudgeCount={RequestedJudgeCount}, EffectiveJudgeCount={EffectiveJudgeCount}",
            currentUserId,
            normalized.CompetitionCode,
            normalized.EvaluationModeCode,
            normalized.OrganizerJudgeUserIds.Count,
            organizerJudgeAssignmentsForCreate.Count);

        await ValidateOrganizerJudgeAssignmentsAsync(
            normalized.EvaluationModeCode,
            organizerJudgeAssignmentsForCreate,
            cancellationToken);

        var now = DateTime.UtcNow;
        var competition = new Competition
        {
            CompetitionId = Guid.NewGuid(),
            CompetitionCode = normalized.CompetitionCode,
            Title = normalized.Title,
            Summary = normalized.Summary,
            Description = normalized.Description,
            RulesText = normalized.RulesText,
            SubmissionDriveUrl = normalized.SubmissionDriveUrl,
            BannerId = normalized.BannerId,
            StatusCode = StatusDraft,
            PreviousStatusCode = null,
            ParticipationModeCode = normalized.ParticipationModeCode,
            EvaluationModeCode = normalized.EvaluationModeCode,
            FundingSourceCode = normalized.FundingSourceCode,
            TotalBudgetVnd = normalized.TotalBudgetVnd,
            OrganizerWeightPct = normalized.OrganizerWeightPct,
            LikeWeightPct = normalized.LikeWeightPct,
            MinTeamMembers = normalized.MinTeamMembers,
            MaxTeamMembers = normalized.MaxTeamMembers,
            RegistrationOpenAt = normalized.RegistrationOpenAt,
            RegistrationCloseAt = normalized.RegistrationCloseAt,
            SubmissionOpenAt = normalized.SubmissionOpenAt,
            SubmissionCloseAt = normalized.SubmissionCloseAt,
            VotingOpenAt = normalized.VotingOpenAt,
            VotingCloseAt = normalized.VotingCloseAt,
            ResultsPublishedAt = normalized.ResultsPublishedAt,
            AppealCloseAt = normalized.AppealCloseAt,
            AwardedAt = null,
            ClosedAt = null,
            ApprovedAt = null,
            ApprovedByUserId = null,
            MentorReviewStatusCode = MentorReviewNotRequested,
            MentorReviewRequestedAt = null,
            MentorReviewRequestedByUserId = null,
            MentorReviewedAt = null,
            MentorReviewedByUserId = null,
            MentorReviewNote = null,
            CreatedByUserId = currentUserId,
            UpdatedByUserId = currentUserId,
            PausedAt = null,
            PausedByUserId = null,
            PauseReason = null,
            CreatedAt = now,
            UpdatedAt = now
        };

        await using var transaction = await _competitionRepository.BeginTransactionAsync(cancellationToken);
        try
        {
            _competitionRepository.AddCompetition(competition);
            _competitionRepository.AddAuditLog(BuildAuditLog(
                actorUserId: currentUserId,
                actionCode: "COMPETITION_DRAFT_CREATED",
                entityId: competition.CompetitionId,
                competitionId: competition.CompetitionId,
                details: new
                {
                    competition.StatusCode,
                    competition.ParticipationModeCode,
                    competition.EvaluationModeCode
                }));

            await _competitionRepository.SaveChangesAsync(cancellationToken);

            await SyncOrganizerJudgeAssignmentsAsync(
                competition.CompetitionId,
                currentUserId,
                organizerJudgeAssignmentsForCreate,
                cancellationToken);

            await _competitionRepository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await RefreshOrganizerJudgeAssignmentsAsync(competition, cancellationToken);
            _logger.LogInformation(
                "CreateDraft succeeded. CompetitionId={CompetitionId}, CompetitionCode={CompetitionCode}, CreatedBy={CreatedByUserId}",
                competition.CompetitionId,
                competition.CompetitionCode,
                currentUserId);
            return MapCompetition(competition);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<CompetitionResponse> UpdateCompetitionSettingsAsync(
        Guid competitionId,
        Guid currentUserId,
        CompetitionUpsertRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryNormalizeRequest(request, out var normalized, out var validationError))
        {
            throw new CompetitionServiceException(StatusCodes.Status400BadRequest, validationError);
        }

        var competition = await _competitionRepository.GetCompetitionAsync(competitionId, cancellationToken);
        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        if (IsTerminalStatus(competition.StatusCode))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "Competition configuration is locked when status is CLOSED or CANCELLED.");
        }

        await ValidateBannerPolicyForCreateOrUpdateAsync(
            competitionId,
            normalized.BannerId,
            StatusCodes.Status409Conflict,
            cancellationToken);

        await ValidateOrganizerJudgeAssignmentsAsync(
            normalized.EvaluationModeCode,
            normalized.OrganizerJudgeUserIds,
            cancellationToken);

        await EnsureTeamSizeRulesCanBeUpdatedAsync(
            competition,
            normalized,
            cancellationToken);

        var committedPrizeMonetaryTotal = await _competitionRepository.GetCommittedPrizeMonetaryTotalAsync(
            competitionId,
            cancellationToken);
        var policyViolation = GetConfigurationEditPolicyViolation(
            competition,
            normalized,
            isCriteriaChanged: false,
            isOrganizerJudgeAssignmentsChanged: !HaveSameOrganizerJudgeAssignments(
                competition.CompetitionOrganizerJudges,
                normalized.OrganizerJudgeUserIds),
            committedPrizeMonetaryTotal);
        if (policyViolation is not null)
        {
            throw new CompetitionServiceException(
                policyViolation.StatusCode,
                policyViolation.Message);
        }

        if (!TryValidateVotingTimelineAgainstExistingResults(
                normalized.ResultsPublishedAt,
                normalized.VotingCloseAt,
                out var votingTimelineError))
        {
            throw new CompetitionServiceException(StatusCodes.Status400BadRequest, votingTimelineError);
        }

        var settingsAuditDetails = BuildSettingsUpdateAuditDetails(
            competition,
            normalized,
            isCriteriaChanged: false,
            isOrganizerJudgeAssignmentsChanged: !HaveSameOrganizerJudgeAssignments(
                competition.CompetitionOrganizerJudges,
                normalized.OrganizerJudgeUserIds),
            criteriaCount: null,
            activeCriteriaCount: null);

        competition.CompetitionCode = normalized.CompetitionCode;
        competition.Title = normalized.Title;
        competition.Summary = normalized.Summary;
        competition.Description = normalized.Description;
        competition.RulesText = normalized.RulesText;
        competition.SubmissionDriveUrl = normalized.SubmissionDriveUrl;
        competition.BannerId = normalized.BannerId;
        competition.ParticipationModeCode = normalized.ParticipationModeCode;
        competition.EvaluationModeCode = normalized.EvaluationModeCode;
        competition.FundingSourceCode = normalized.FundingSourceCode;
        competition.TotalBudgetVnd = normalized.TotalBudgetVnd;
        competition.OrganizerWeightPct = normalized.OrganizerWeightPct;
        competition.LikeWeightPct = normalized.LikeWeightPct;
        competition.MinTeamMembers = normalized.MinTeamMembers;
        competition.MaxTeamMembers = normalized.MaxTeamMembers;
        competition.RegistrationOpenAt = normalized.RegistrationOpenAt;
        competition.RegistrationCloseAt = normalized.RegistrationCloseAt;
        competition.SubmissionOpenAt = normalized.SubmissionOpenAt;
        competition.SubmissionCloseAt = normalized.SubmissionCloseAt;
        competition.VotingOpenAt = normalized.VotingOpenAt;
        competition.VotingCloseAt = normalized.VotingCloseAt;
        competition.ResultsPublishedAt = normalized.ResultsPublishedAt;
        competition.AppealCloseAt = normalized.AppealCloseAt;
        competition.UpdatedByUserId = currentUserId;
        competition.UpdatedAt = DateTime.UtcNow;

        await SyncOrganizerJudgeAssignmentsAsync(
            competitionId,
            currentUserId,
            normalized.OrganizerJudgeUserIds,
            cancellationToken);

        _competitionRepository.AddAuditLog(BuildAuditLog(
            actorUserId: currentUserId,
            actionCode: "COMPETITION_SETTINGS_UPDATED",
            entityId: competition.CompetitionId,
            competitionId: competition.CompetitionId,
            details: settingsAuditDetails));

        await _competitionRepository.SaveChangesAsync(cancellationToken);
        await RefreshOrganizerJudgeAssignmentsAsync(competition, cancellationToken);
        return MapCompetition(competition);
    }

    public async Task<CompetitionResponse> UpdateCompetitionConfigurationAsync(
        Guid competitionId,
        Guid currentUserId,
        CompetitionConfigurationUpdateRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Settings is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status400BadRequest, "Settings are required.");
        }

        if (!TryNormalizeRequest(request.Settings, out var normalized, out var validationError))
        {
            throw new CompetitionServiceException(StatusCodes.Status400BadRequest, validationError);
        }

        var competition = await _competitionRepository.GetCompetitionAsync(competitionId, cancellationToken);
        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        if (!TryParseVersionToken(request.ExpectedVersionToken, out var expectedRowVersion))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "ExpectedVersionToken is required and must be a valid base64 token.");
        }

        if (!IsExpectedVersion(competition.RowVersion, expectedRowVersion))
        {
            throw BuildConcurrencyException(competition);
        }

        await ValidateBannerPolicyForCreateOrUpdateAsync(
            competitionId,
            normalized.BannerId,
            StatusCodes.Status409Conflict,
            cancellationToken);

        await ValidateOrganizerJudgeAssignmentsAsync(
            normalized.EvaluationModeCode,
            normalized.OrganizerJudgeUserIds,
            cancellationToken);

        if (!TryNormalizeScoringCriteria(
                request.Criteria,
                normalized.EvaluationModeCode,
                out var normalizedCriteria,
                out var criteriaValidationError))
        {
            throw new CompetitionServiceException(StatusCodes.Status400BadRequest, criteriaValidationError);
        }

        var existingCriteria = await _competitionRepository.GetScoringCriteriaEntitiesAsync(competitionId, cancellationToken);
        var isCriteriaChanged = HasScoringCriteriaChanged(existingCriteria, normalizedCriteria);
        var isOrganizerJudgeAssignmentsChanged = !HaveSameOrganizerJudgeAssignments(
            competition.CompetitionOrganizerJudges,
            normalized.OrganizerJudgeUserIds);

        await EnsureTeamSizeRulesCanBeUpdatedAsync(
            competition,
            normalized,
            cancellationToken);
        var committedPrizeMonetaryTotal = await _competitionRepository.GetCommittedPrizeMonetaryTotalAsync(
            competitionId,
            cancellationToken);
        var policyViolation = GetConfigurationEditPolicyViolation(
            competition,
            normalized,
            isCriteriaChanged,
            isOrganizerJudgeAssignmentsChanged,
            committedPrizeMonetaryTotal);
        if (policyViolation is not null)
        {
            throw new CompetitionServiceException(
                policyViolation.StatusCode,
                policyViolation.Message);
        }

        if (!TryValidateVotingTimelineAgainstExistingResults(
                normalized.ResultsPublishedAt,
                normalized.VotingCloseAt,
                out var votingTimelineError))
        {
            throw new CompetitionServiceException(StatusCodes.Status400BadRequest, votingTimelineError);
        }

        var now = DateTime.UtcNow;

        await using var transaction = await _competitionRepository.BeginTransactionAsync(cancellationToken);
        try
        {
            var settingsAuditDetails = BuildSettingsUpdateAuditDetails(
                competition,
                normalized,
                isCriteriaChanged,
                isOrganizerJudgeAssignmentsChanged,
                criteriaCount: isCriteriaChanged ? normalizedCriteria.Count : null,
                activeCriteriaCount: isCriteriaChanged ? normalizedCriteria.Count(x => x.IsActive) : null);

            competition.CompetitionCode = normalized.CompetitionCode;
            competition.Title = normalized.Title;
            competition.Summary = normalized.Summary;
            competition.Description = normalized.Description;
            competition.RulesText = normalized.RulesText;
            competition.SubmissionDriveUrl = normalized.SubmissionDriveUrl;
            competition.BannerId = normalized.BannerId;
            competition.ParticipationModeCode = normalized.ParticipationModeCode;
            competition.EvaluationModeCode = normalized.EvaluationModeCode;
            competition.FundingSourceCode = normalized.FundingSourceCode;
            competition.TotalBudgetVnd = normalized.TotalBudgetVnd;
            competition.OrganizerWeightPct = normalized.OrganizerWeightPct;
            competition.LikeWeightPct = normalized.LikeWeightPct;
            competition.MinTeamMembers = normalized.MinTeamMembers;
            competition.MaxTeamMembers = normalized.MaxTeamMembers;
            competition.RegistrationOpenAt = normalized.RegistrationOpenAt;
            competition.RegistrationCloseAt = normalized.RegistrationCloseAt;
            competition.SubmissionOpenAt = normalized.SubmissionOpenAt;
            competition.SubmissionCloseAt = normalized.SubmissionCloseAt;
            competition.VotingOpenAt = normalized.VotingOpenAt;
            competition.VotingCloseAt = normalized.VotingCloseAt;
            competition.ResultsPublishedAt = normalized.ResultsPublishedAt;
            competition.AppealCloseAt = normalized.AppealCloseAt;
            competition.UpdatedByUserId = currentUserId;
            competition.UpdatedAt = now;

            List<ScoringCriterion> newCriteria = [];
            if (isCriteriaChanged)
            {
                if (existingCriteria.Count > 0)
                {
                    _competitionRepository.RemoveScoringCriteria(existingCriteria);
                    await _competitionRepository.SaveChangesAsync(cancellationToken);
                }

                newCriteria = normalizedCriteria
                    .Select(x => new ScoringCriterion
                    {
                        CriterionId = Guid.NewGuid(),
                        CompetitionId = competitionId,
                        CriterionCode = x.CriterionCode,
                        CriterionName = x.CriterionName,
                        Description = x.Description,
                        MaxScore = x.MaxScore,
                        WeightPct = x.WeightPct,
                        SortOrder = x.SortOrder,
                        IsActive = x.IsActive,
                        CreatedAt = now
                    })
                    .ToList();

                if (newCriteria.Count > 0)
                {
                    _competitionRepository.AddScoringCriteria(newCriteria);
                }
            }

            await SyncOrganizerJudgeAssignmentsAsync(
                competitionId,
                currentUserId,
                normalized.OrganizerJudgeUserIds,
                cancellationToken);

            _competitionRepository.AddAuditLog(BuildAuditLog(
                actorUserId: currentUserId,
                actionCode: "COMPETITION_SETTINGS_UPDATED",
                entityId: competition.CompetitionId,
                competitionId: competition.CompetitionId,
                details: settingsAuditDetails));

            if (isCriteriaChanged)
            {
                _competitionRepository.AddAuditLog(BuildAuditLog(
                    actorUserId: currentUserId,
                    actionCode: "COMPETITION_SCORING_CRITERIA_REPLACED",
                    entityId: competition.CompetitionId,
                    competitionId: competition.CompetitionId,
                    details: new
                    {
                        CriteriaCount = newCriteria.Count,
                        ActiveCriteriaCount = newCriteria.Count(x => x.IsActive)
                    }));
            }

            await _competitionRepository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await RefreshOrganizerJudgeAssignmentsAsync(competition, cancellationToken);
            return MapCompetition(competition);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<(bool IsDeleted, CompetitionResponse? Competition)> DeleteOrCancelAsync(
        Guid competitionId,
        Guid currentUserId,
        CancellationToken cancellationToken)
    {
        var competition = await _competitionRepository.GetCompetitionAsync(competitionId, cancellationToken);
        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        if (string.Equals(competition.StatusCode, StatusDraft, StringComparison.OrdinalIgnoreCase))
        {
            _competitionRepository.AddAuditLog(BuildAuditLog(
                actorUserId: currentUserId,
                actionCode: "COMPETITION_DRAFT_DELETED",
                entityId: competition.CompetitionId,
                competitionId: null,
                details: new { competition.StatusCode }));

            _competitionRepository.RemoveCompetition(competition);
            await _competitionRepository.SaveChangesAsync(cancellationToken);
            return (true, null);
        }

        if (IsTerminalStatus(competition.StatusCode))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Closed or cancelled competitions cannot be cancelled.");
        }

        var previousStatus = competition.StatusCode;
        var now = DateTime.UtcNow;
        competition.StatusCode = StatusCancelled;
        if (string.Equals(competition.MentorReviewStatusCode, MentorReviewPending, StringComparison.OrdinalIgnoreCase))
        {
            competition.MentorReviewStatusCode = MentorReviewNotRequested;
        }

        competition.PreviousStatusCode = null;
        competition.PausedAt = null;
        competition.PausedByUserId = null;
        competition.PauseReason = null;
        competition.UpdatedByUserId = currentUserId;
        competition.UpdatedAt = now;

        _competitionRepository.AddAuditLog(BuildAuditLog(
            actorUserId: currentUserId,
            actionCode: "COMPETITION_CANCELLED",
            entityId: competition.CompetitionId,
            competitionId: competition.CompetitionId,
            details: new
            {
                PreviousStatus = previousStatus,
                NewStatus = competition.StatusCode
            }));

        await _competitionRepository.SaveChangesAsync(cancellationToken);
        return (false, MapCompetition(competition));
    }

    public async Task<CompetitionResponse> SubmitMentorReviewAsync(
        Guid competitionId,
        Guid currentUserId,
        string? note,
        CancellationToken cancellationToken)
    {
        var competition = await _competitionRepository.GetCompetitionAsync(competitionId, cancellationToken);
        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        if (!string.Equals(competition.StatusCode, StatusDraft, StringComparison.OrdinalIgnoreCase))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Only DRAFT competitions can be submitted for mentor review.");
        }

        if (!competition.BannerId.HasValue)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "BannerId is required before requesting mentor review.");
        }

        await ValidateBannerPolicyForCreateOrUpdateAsync(
            competition.CompetitionId,
            competition.BannerId,
            StatusCodes.Status400BadRequest,
            cancellationToken);

        if (RequiresOrganizerScoringCriteria(competition.EvaluationModeCode))
        {
            var activeCriteria = await _competitionRepository.GetActiveScoringCriteriaWeightsAsync(competitionId, cancellationToken);
            if (activeCriteria.Count == 0)
            {
                throw new CompetitionServiceException(
                    StatusCodes.Status400BadRequest,
                    "At least one active scoring criterion is required before requesting mentor review.");
            }

            var activeWeightTotal = activeCriteria.Sum();
            if (Math.Abs(activeWeightTotal - 100m) > 0.001m)
            {
                throw new CompetitionServiceException(
                    StatusCodes.Status400BadRequest,
                    "Active scoring criteria weights must sum to exactly 100 before requesting mentor review.");
            }

            var organizerJudgeUserIds = competition.CompetitionOrganizerJudges
                .Select(x => x.OrganizerUserId)
                .Distinct()
                .ToList();

            await ValidateOrganizerJudgeAssignmentsAsync(
                competition.EvaluationModeCode,
                organizerJudgeUserIds,
                cancellationToken);
        }

        var normalizedNote = NullIfWhiteSpace(note);
        var now = DateTime.UtcNow;
        var isSelfRaised = string.Equals(competition.FundingSourceCode, FundingSelfRaised, StringComparison.OrdinalIgnoreCase);

        competition.StatusCode = isSelfRaised
            ? StatusRegistrationOpen
            : StatusPendingMentorReview;
        competition.PreviousStatusCode = null;
        competition.PausedAt = null;
        competition.PausedByUserId = null;
        competition.PauseReason = null;
        competition.MentorReviewStatusCode = MentorReviewPending;
        competition.MentorReviewRequestedAt = now;
        competition.MentorReviewRequestedByUserId = currentUserId;
        competition.MentorReviewedAt = null;
        competition.MentorReviewedByUserId = null;
        competition.MentorReviewNote = normalizedNote;
        competition.UpdatedByUserId = currentUserId;
        competition.UpdatedAt = now;

        _competitionRepository.AddAuditLog(BuildAuditLog(
            actorUserId: currentUserId,
            actionCode: "COMPETITION_SUBMITTED_FOR_MENTOR_REVIEW",
            entityId: competition.CompetitionId,
            competitionId: competition.CompetitionId,
            details: new
            {
                competition.FundingSourceCode,
                NewStatus = competition.StatusCode,
                MentorReviewStatus = competition.MentorReviewStatusCode,
                Note = normalizedNote
            }));

        await _competitionRepository.SaveChangesAsync(cancellationToken);
        return MapCompetition(competition);
    }

    public async Task<CompetitionResponse> MentorApproveAsync(
        Guid competitionId,
        Guid currentUserId,
        string? note,
        CancellationToken cancellationToken)
    {
        var competition = await _competitionRepository.GetCompetitionAsync(competitionId, cancellationToken);
        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        if (!string.Equals(competition.MentorReviewStatusCode, MentorReviewPending, StringComparison.OrdinalIgnoreCase))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Only competitions with pending mentor review can be approved.");
        }

        if (!IsMentorReviewableStatus(competition.StatusCode))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Mentor review action is no longer valid for the current competition status.");
        }

        var now = DateTime.UtcNow;
        var isLabFunded = string.Equals(competition.FundingSourceCode, FundingLab, StringComparison.OrdinalIgnoreCase);
        var previousStatus = competition.StatusCode;
        if (isLabFunded)
        {
            competition.StatusCode = StatusRegistrationOpen;
            competition.PreviousStatusCode = null;
            competition.PausedAt = null;
            competition.PausedByUserId = null;
            competition.PauseReason = null;
        }

        competition.ApprovedAt = now;
        competition.ApprovedByUserId = currentUserId;
        competition.MentorReviewStatusCode = MentorReviewApproved;
        competition.MentorReviewedAt = now;
        competition.MentorReviewedByUserId = currentUserId;
        competition.MentorReviewNote = NullIfWhiteSpace(note);
        competition.UpdatedByUserId = currentUserId;
        competition.UpdatedAt = now;

        _competitionRepository.AddAuditLog(BuildAuditLog(
            actorUserId: currentUserId,
            actionCode: "COMPETITION_MENTOR_APPROVED",
            entityId: competition.CompetitionId,
            competitionId: competition.CompetitionId,
            details: new
            {
                PreviousStatus = previousStatus,
                NewStatus = competition.StatusCode,
                MentorReviewStatus = competition.MentorReviewStatusCode,
                Note = NullIfWhiteSpace(note)
            }));

        await _competitionRepository.SaveChangesAsync(cancellationToken);
        return MapCompetition(competition);
    }

    public async Task<CompetitionResponse> MentorRejectAsync(
        Guid competitionId,
        Guid currentUserId,
        string? reason,
        CancellationToken cancellationToken)
    {
        var rejectionReason = NullIfWhiteSpace(reason);
        if (rejectionReason is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status400BadRequest, "Rejection reason is required.");
        }

        var competition = await _competitionRepository.GetCompetitionAsync(competitionId, cancellationToken);
        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        if (!string.Equals(competition.MentorReviewStatusCode, MentorReviewPending, StringComparison.OrdinalIgnoreCase))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Only competitions with pending mentor review can be rejected.");
        }

        if (!IsMentorReviewableStatus(competition.StatusCode))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Mentor review action is no longer valid for the current competition status.");
        }

        var now = DateTime.UtcNow;
        var isSelfRaised = string.Equals(competition.FundingSourceCode, FundingSelfRaised, StringComparison.OrdinalIgnoreCase);
        var previousStatus = competition.StatusCode;
        if (isSelfRaised)
        {
            var pausePreviousStatus = string.Equals(previousStatus, StatusPaused, StringComparison.OrdinalIgnoreCase)
                ? competition.PreviousStatusCode ?? StatusRegistrationOpen
                : previousStatus;
            competition.StatusCode = StatusPaused;
            competition.PreviousStatusCode = pausePreviousStatus;
            competition.PausedAt = now;
            competition.PausedByUserId = currentUserId;
            competition.PauseReason = rejectionReason;
        }
        else
        {
            competition.StatusCode = StatusDraft;
            competition.PreviousStatusCode = null;
            competition.PausedAt = null;
            competition.PausedByUserId = null;
            competition.PauseReason = null;
            competition.ApprovedAt = null;
            competition.ApprovedByUserId = null;
        }

        competition.MentorReviewStatusCode = MentorReviewRejected;
        competition.MentorReviewedAt = now;
        competition.MentorReviewedByUserId = currentUserId;
        competition.MentorReviewNote = rejectionReason;
        competition.UpdatedByUserId = currentUserId;
        competition.UpdatedAt = now;

        _competitionRepository.AddAuditLog(BuildAuditLog(
            actorUserId: currentUserId,
            actionCode: "COMPETITION_MENTOR_REJECTED",
            entityId: competition.CompetitionId,
            competitionId: competition.CompetitionId,
            details: new
            {
                PreviousStatus = previousStatus,
                NewStatus = competition.StatusCode,
                MentorReviewStatus = competition.MentorReviewStatusCode,
                Reason = rejectionReason
            }));

        await _competitionRepository.SaveChangesAsync(cancellationToken);
        return MapCompetition(competition);
    }

    public async Task<CompetitionResponse> MentorSuspendAsync(
        Guid competitionId,
        Guid currentUserId,
        string? note,
        CancellationToken cancellationToken)
    {
        var competition = await _competitionRepository.GetCompetitionAsync(competitionId, cancellationToken);
        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        var currentStatus = competition.StatusCode;
        if (string.Equals(currentStatus, StatusPaused, StringComparison.OrdinalIgnoreCase))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Competition is already paused.");
        }

        if (!MentorMonitorStatuses.Contains(currentStatus, StringComparer.OrdinalIgnoreCase))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Only ongoing competitions can be suspended.");
        }

        var normalizedNote = NullIfWhiteSpace(note);
        var now = DateTime.UtcNow;
        competition.StatusCode = StatusPaused;
        competition.PreviousStatusCode = currentStatus;
        competition.PausedAt = now;
        competition.PausedByUserId = currentUserId;
        competition.PauseReason = normalizedNote;
        competition.UpdatedByUserId = currentUserId;
        competition.UpdatedAt = now;

        _competitionRepository.AddAuditLog(BuildAuditLog(
            actorUserId: currentUserId,
            actionCode: "COMPETITION_MENTOR_SUSPENDED",
            entityId: competition.CompetitionId,
            competitionId: competition.CompetitionId,
            details: new
            {
                PreviousStatus = currentStatus,
                NewStatus = competition.StatusCode,
                Note = normalizedNote
            }));

        await _competitionRepository.SaveChangesAsync(cancellationToken);
        await NotifyCompetitionMonitorStatusChangedAsync(
            competition,
            currentUserId,
            isSuspended: true,
            previousStatus: currentStatus,
            newStatus: competition.StatusCode,
            note: normalizedNote,
            cancellationToken);

        return MapCompetition(competition);
    }

    public async Task<CompetitionResponse> MentorContinueAsync(
        Guid competitionId,
        Guid currentUserId,
        string? note,
        CancellationToken cancellationToken)
    {
        var competition = await _competitionRepository.GetCompetitionAsync(competitionId, cancellationToken);
        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        if (!string.Equals(competition.StatusCode, StatusPaused, StringComparison.OrdinalIgnoreCase))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Only paused competitions can be continued.");
        }

        var previousStatus = NullIfWhiteSpace(competition.PreviousStatusCode)?.ToUpperInvariant();
        if (!CanResumePausedCompetition(previousStatus))
        {
            _logger.LogWarning(
                "Cannot continue paused competition {CompetitionId} due to missing/invalid PreviousStatusCode={PreviousStatusCode}.",
                competition.CompetitionId,
                competition.PreviousStatusCode);

            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Paused competition cannot be continued because previous status is missing or invalid.");
        }

        var resumedStatus = previousStatus!;
        var normalizedNote = NullIfWhiteSpace(note);
        var now = DateTime.UtcNow;
        competition.StatusCode = resumedStatus;
        competition.PreviousStatusCode = null;
        competition.PausedAt = null;
        competition.PausedByUserId = null;
        competition.PauseReason = null;
        competition.UpdatedByUserId = currentUserId;
        competition.UpdatedAt = now;

        _competitionRepository.AddAuditLog(BuildAuditLog(
            actorUserId: currentUserId,
            actionCode: "COMPETITION_MENTOR_RESUMED",
            entityId: competition.CompetitionId,
            competitionId: competition.CompetitionId,
            details: new
            {
                PreviousStatus = StatusPaused,
                NewStatus = competition.StatusCode,
                Note = normalizedNote
            }));

        await _competitionRepository.SaveChangesAsync(cancellationToken);
        await NotifyCompetitionMonitorStatusChangedAsync(
            competition,
            currentUserId,
            isSuspended: false,
            previousStatus: StatusPaused,
            newStatus: resumedStatus,
            note: normalizedNote,
            cancellationToken);

        return MapCompetition(competition);
    }

    private static bool TryNormalizeRequest(
        CompetitionUpsertRequest request,
        out NormalizedCompetitionRequest normalized,
        out string? validationError)
    {
        normalized = null!;
        validationError = null;

        var competitionCode = NullIfWhiteSpace(request.CompetitionCode)?.ToUpperInvariant();
        var title = NullIfWhiteSpace(request.Title);
        var participationModeCode = NullIfWhiteSpace(request.ParticipationModeCode)?.ToUpperInvariant();
        var evaluationModeCode = NullIfWhiteSpace(request.EvaluationModeCode)?.ToUpperInvariant();
        var fundingSourceCode = NullIfWhiteSpace(request.FundingSourceCode)?.ToUpperInvariant();

        if (competitionCode is null)
        {
            validationError = "CompetitionCode is required.";
            return false;
        }
        if (competitionCode.Length > 40)
        {
            validationError = "CompetitionCode must be 40 characters or fewer.";
            return false;
        }

        if (title is null)
        {
            validationError = "Title is required.";
            return false;
        }
        if (title.Length > 200)
        {
            validationError = "Title must be 200 characters or fewer.";
            return false;
        }

        var summary = NullIfWhiteSpace(request.Summary);
        if (summary is not null && summary.Length > 1000)
        {
            validationError = "Summary must be 1000 characters or fewer.";
            return false;
        }

        var submissionDriveUrl = NullIfWhiteSpace(request.SubmissionDriveUrl);
        if (submissionDriveUrl is null)
        {
            validationError = "SubmissionDriveUrl is required.";
            return false;
        }

        if (submissionDriveUrl.Length > 1000)
        {
            validationError = "SubmissionDriveUrl must be 1000 characters or fewer.";
            return false;
        }

        if (!Uri.TryCreate(submissionDriveUrl, UriKind.Absolute, out var driveUri)
            || !string.Equals(driveUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            validationError = "SubmissionDriveUrl must be a valid HTTPS URL.";
            return false;
        }

        var organizerJudgeUserIds = (request.OrganizerJudgeUserIds ?? [])
            .Distinct()
            .ToList();

        if (organizerJudgeUserIds.Any(x => x == Guid.Empty))
        {
            validationError = "OrganizerJudgeUserIds contains invalid user id.";
            return false;
        }

        if (participationModeCode is not ParticipationIndividual and not ParticipationTeam)
        {
            validationError = "ParticipationModeCode must be INDIVIDUAL or TEAM.";
            return false;
        }

        if (evaluationModeCode is not EvaluationOrganizerOnly and not EvaluationLikeOnly and not EvaluationWeighted)
        {
            validationError = "EvaluationModeCode must be ORGANIZER_ONLY, LIKE_ONLY, or WEIGHTED.";
            return false;
        }

        if (fundingSourceCode is not FundingLab and not FundingSelfRaised)
        {
            validationError = "FundingSourceCode must be LAB or SELF_RAISED.";
            return false;
        }

        if (request.TotalBudgetVnd < 0m)
        {
            validationError = "TotalBudgetVnd must be greater than or equal to 0.";
            return false;
        }

        var organizerWeightPct = request.OrganizerWeightPct;
        var likeWeightPct = request.LikeWeightPct;
        switch (evaluationModeCode)
        {
            case EvaluationOrganizerOnly:
                organizerWeightPct = 100m;
                likeWeightPct = 0m;
                break;
            case EvaluationLikeOnly:
                organizerWeightPct = 0m;
                likeWeightPct = 100m;
                break;
            default:
                if (organizerWeightPct <= 0m || likeWeightPct <= 0m || organizerWeightPct + likeWeightPct != 100m)
                {
                    validationError = "For WEIGHTED mode, OrganizerWeightPct and LikeWeightPct must be > 0 and sum to 100.";
                    return false;
                }

                break;
        }

        byte? minTeamMembers = request.MinTeamMembers;
        byte? maxTeamMembers = request.MaxTeamMembers;
        if (participationModeCode == ParticipationIndividual)
        {
            minTeamMembers = null;
            maxTeamMembers = null;
        }
        else
        {
            if (!minTeamMembers.HasValue || !maxTeamMembers.HasValue)
            {
                validationError = "TEAM mode requires MinTeamMembers and MaxTeamMembers.";
                return false;
            }

            if (minTeamMembers < 1 || maxTeamMembers < minTeamMembers)
            {
                validationError = "TEAM mode requires MinTeamMembers >= 1 and MaxTeamMembers >= MinTeamMembers.";
                return false;
            }
        }

        var registrationOpenAt = EnsureUtc(request.RegistrationOpenAt);
        var registrationCloseAt = EnsureUtc(request.RegistrationCloseAt);
        var submissionOpenAt = EnsureUtc(request.SubmissionOpenAt);
        var submissionCloseAt = EnsureUtc(request.SubmissionCloseAt);
        var votingOpenAt = request.VotingOpenAt.HasValue ? EnsureUtc(request.VotingOpenAt.Value) : (DateTime?)null;
        var votingCloseAt = request.VotingCloseAt.HasValue ? EnsureUtc(request.VotingCloseAt.Value) : (DateTime?)null;
        var resultsPublishedAt = request.ResultsPublishedAt.HasValue ? EnsureUtc(request.ResultsPublishedAt.Value) : (DateTime?)null;
        var appealCloseAt = request.AppealCloseAt.HasValue ? EnsureUtc(request.AppealCloseAt.Value) : (DateTime?)null;

        if (registrationOpenAt >= registrationCloseAt)
        {
            validationError = "RegistrationOpenAt must be earlier than RegistrationCloseAt.";
            return false;
        }

        if (submissionOpenAt >= submissionCloseAt)
        {
            validationError = "SubmissionOpenAt must be earlier than SubmissionCloseAt.";
            return false;
        }

        if (submissionOpenAt < registrationOpenAt)
        {
            validationError = "SubmissionOpenAt must be on or after RegistrationOpenAt.";
            return false;
        }

        if (votingOpenAt.HasValue != votingCloseAt.HasValue)
        {
            validationError = "VotingOpenAt and VotingCloseAt must both be provided or both be null.";
            return false;
        }

        if (votingOpenAt.HasValue && votingCloseAt.HasValue && votingOpenAt.Value > votingCloseAt.Value)
        {
            validationError = "VotingOpenAt must be earlier than or equal to VotingCloseAt.";
            return false;
        }

        if (votingOpenAt.HasValue && votingOpenAt.Value < submissionCloseAt)
        {
            validationError = "VotingOpenAt must be on or after SubmissionCloseAt.";
            return false;
        }

        if (resultsPublishedAt.HasValue != appealCloseAt.HasValue)
        {
            validationError = "ResultsPublishedAt and AppealCloseAt must both be provided or both be null.";
            return false;
        }

        if (resultsPublishedAt.HasValue && appealCloseAt.HasValue && appealCloseAt.Value <= resultsPublishedAt.Value)
        {
            validationError = "AppealCloseAt must be later than ResultsPublishedAt.";
            return false;
        }

        if (resultsPublishedAt.HasValue && resultsPublishedAt.Value < submissionCloseAt)
        {
            validationError = "ResultsPublishedAt must be on or after SubmissionCloseAt.";
            return false;
        }

        if (resultsPublishedAt.HasValue && votingCloseAt.HasValue && votingCloseAt.Value > resultsPublishedAt.Value)
        {
            validationError = "VotingCloseAt must be on or before ResultsPublishedAt.";
            return false;
        }

        if (evaluationModeCode == EvaluationOrganizerOnly && (votingOpenAt.HasValue || votingCloseAt.HasValue))
        {
            validationError = "VotingOpenAt and VotingCloseAt must be null when EvaluationModeCode is ORGANIZER_ONLY.";
            return false;
        }

        if ((evaluationModeCode == EvaluationLikeOnly || evaluationModeCode == EvaluationWeighted)
            && (!votingOpenAt.HasValue || !votingCloseAt.HasValue))
        {
            validationError = "VotingOpenAt and VotingCloseAt are required when EvaluationModeCode is LIKE_ONLY or WEIGHTED.";
            return false;
        }

        normalized = new NormalizedCompetitionRequest(
            CompetitionCode: competitionCode,
            Title: title,
            Summary: summary,
            Description: NullIfWhiteSpace(request.Description),
            RulesText: NullIfWhiteSpace(request.RulesText),
            SubmissionDriveUrl: submissionDriveUrl,
            BannerId: request.BannerId,
            OrganizerJudgeUserIds: organizerJudgeUserIds,
            ParticipationModeCode: participationModeCode,
            EvaluationModeCode: evaluationModeCode,
            FundingSourceCode: fundingSourceCode,
            TotalBudgetVnd: request.TotalBudgetVnd,
            OrganizerWeightPct: organizerWeightPct,
            LikeWeightPct: likeWeightPct,
            MinTeamMembers: minTeamMembers,
            MaxTeamMembers: maxTeamMembers,
            RegistrationOpenAt: registrationOpenAt,
            RegistrationCloseAt: registrationCloseAt,
            SubmissionOpenAt: submissionOpenAt,
            SubmissionCloseAt: submissionCloseAt,
            VotingOpenAt: votingOpenAt,
            VotingCloseAt: votingCloseAt,
            ResultsPublishedAt: resultsPublishedAt,
            AppealCloseAt: appealCloseAt);

        return true;
    }

    private static bool TryValidateVotingTimelineAgainstExistingResults(
        DateTime? resultsPublishedAt,
        DateTime? votingCloseAt,
        out string? validationError)
    {
        validationError = null;
        if (resultsPublishedAt.HasValue && votingCloseAt.HasValue && votingCloseAt.Value > resultsPublishedAt.Value)
        {
            validationError = "VotingCloseAt must be on or before ResultsPublishedAt.";
            return false;
        }

        return true;
    }

    private async Task ValidateBannerPolicyForCreateOrUpdateAsync(
        Guid? competitionId,
        Guid? bannerId,
        int statusCodeForViolation,
        CancellationToken cancellationToken)
    {
        if (!bannerId.HasValue)
        {
            return;
        }

        var media = await _competitionRepository.GetMediaByIdAsync(bannerId.Value, cancellationToken);
        if (media is null)
        {
            throw new CompetitionServiceException(
                statusCodeForViolation,
                $"{BannerPolicyViolationCode}: BannerId does not exist.");
        }

        if (competitionId.HasValue && media.CompetitionId != competitionId.Value)
        {
            throw new CompetitionServiceException(
                statusCodeForViolation,
                $"{BannerPolicyViolationCode}: BannerId must reference media uploaded for the same competition.");
        }

        var mediaType = NullIfWhiteSpace(media.Type)?.ToUpperInvariant();
        if (mediaType is not MediaTypes.GalleryImage and not "IMAGE")
        {
            throw new CompetitionServiceException(
                statusCodeForViolation,
                $"{BannerPolicyViolationCode}: BannerId must reference an uploaded PNG/JPEG image from the competition media pipeline.");
        }
    }

    private static IReadOnlyCollection<Guid> ResolveOrganizerJudgeAssignmentsForCreate(
        Guid currentUserId,
        string evaluationModeCode,
        IReadOnlyCollection<Guid> requestedOrganizerJudgeUserIds,
        IReadOnlyCollection<Guid> activeOrganizerIds)
    {
        var requestedDistinct = requestedOrganizerJudgeUserIds
            .Distinct()
            .ToList();

        if (!RequiresOrganizerJudgeAssignments(evaluationModeCode) || requestedDistinct.Count > 0)
        {
            return requestedDistinct;
        }

        if (activeOrganizerIds.Contains(currentUserId))
        {
            return [currentUserId];
        }

        return requestedDistinct;
    }

    private async Task ValidateOrganizerJudgeAssignmentsAsync(
        string evaluationModeCode,
        IReadOnlyCollection<Guid> organizerJudgeUserIds,
        CancellationToken cancellationToken)
    {
        if (!RequiresOrganizerJudgeAssignments(evaluationModeCode))
        {
            return;
        }

        if (organizerJudgeUserIds.Count == 0)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                $"{OrganizerJudgesRequiredForScoringCode}: At least one organizer judge assignment is required for organizer scoring mode.");
        }

        var activeOrganizerIds = await _competitionRepository.GetActiveOrganizerUserIdsAsync(cancellationToken);
        var activeOrganizerSet = activeOrganizerIds.ToHashSet();
        var invalidOrganizerIds = organizerJudgeUserIds
            .Where(x => !activeOrganizerSet.Contains(x))
            .Distinct()
            .ToList();

        if (invalidOrganizerIds.Count > 0)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                $"{OrganizerJudgeInvalidUserCode}: One or more assigned organizer judges are invalid or inactive.");
        }
    }

    private async Task SyncOrganizerJudgeAssignmentsAsync(
        Guid competitionId,
        Guid currentUserId,
        IReadOnlyCollection<Guid> organizerJudgeUserIds,
        CancellationToken cancellationToken)
    {
        var existingAssignments = await _competitionRepository.GetOrganizerJudgeAssignmentsAsync(
            competitionId,
            cancellationToken);

        var requestedSet = organizerJudgeUserIds
            .Distinct()
            .ToHashSet();
        var existingSet = existingAssignments
            .Select(x => x.OrganizerUserId)
            .ToHashSet();

        var toInsert = requestedSet
            .Where(x => !existingSet.Contains(x))
            .Select(x => new CompetitionOrganizerJudge
            {
                CompetitionOrganizerJudgeId = Guid.NewGuid(),
                CompetitionId = competitionId,
                OrganizerUserId = x,
                AssignedByUserId = currentUserId,
                AssignedAt = DateTime.UtcNow
            })
            .ToList();

        if (toInsert.Count > 0)
        {
            _competitionRepository.AddOrganizerJudgeAssignments(toInsert);
            await _competitionRepository.SaveChangesAsync(cancellationToken);
        }

        var toDelete = existingAssignments
            .Where(x => !requestedSet.Contains(x.OrganizerUserId))
            .ToList();

        if (toDelete.Count > 0)
        {
            _competitionRepository.RemoveOrganizerJudgeAssignments(toDelete);
            await _competitionRepository.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task RefreshOrganizerJudgeAssignmentsAsync(
        Competition competition,
        CancellationToken cancellationToken)
    {
        var assignments = await _competitionRepository.GetOrganizerJudgeAssignmentsAsync(
            competition.CompetitionId,
            cancellationToken);

        competition.CompetitionOrganizerJudges = assignments.ToList();
    }

    private static bool HaveSameOrganizerJudgeAssignments(
        IEnumerable<CompetitionOrganizerJudge> existingAssignments,
        IReadOnlyCollection<Guid> requestedOrganizerJudgeUserIds)
    {
        var existingSet = existingAssignments
            .Select(x => x.OrganizerUserId)
            .Distinct()
            .ToHashSet();
        var requestedSet = requestedOrganizerJudgeUserIds
            .Distinct()
            .ToHashSet();

        return existingSet.SetEquals(requestedSet);
    }

    private static bool RequiresOrganizerJudgeAssignments(string? evaluationModeCode)
    {
        return string.Equals(evaluationModeCode, EvaluationOrganizerOnly, StringComparison.OrdinalIgnoreCase)
               || string.Equals(evaluationModeCode, EvaluationWeighted, StringComparison.OrdinalIgnoreCase);
    }

    private async Task EnsureTeamSizeRulesCanBeUpdatedAsync(
        Competition competition,
        NormalizedCompetitionRequest normalized,
        CancellationToken cancellationToken)
    {
        var isMinTeamMembersChanged = competition.MinTeamMembers != normalized.MinTeamMembers;
        var isMaxTeamMembersChanged = competition.MaxTeamMembers != normalized.MaxTeamMembers;
        if (!isMinTeamMembersChanged && !isMaxTeamMembersChanged)
        {
            return;
        }

        var effectiveStatus = GetEffectiveStatusCode(competition.StatusCode, competition.PreviousStatusCode);
        if (!IsSupportedEffectiveStatus(effectiveStatus))
        {
            return;
        }

        if (IsTeamSizeRuleLockedStatus(effectiveStatus))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                $"{TeamSizeRuleLockedAfterSubmissionOpenCode}: MinTeamMembers and MaxTeamMembers are immutable when effective status is {effectiveStatus}.");
        }

        var isTighteningMin = normalized.MinTeamMembers.HasValue
            && (!competition.MinTeamMembers.HasValue || normalized.MinTeamMembers.Value > competition.MinTeamMembers.Value);
        var isTighteningMax = normalized.MaxTeamMembers.HasValue
            && (!competition.MaxTeamMembers.HasValue || normalized.MaxTeamMembers.Value < competition.MaxTeamMembers.Value);
        if (!isTighteningMin && !isTighteningMax)
        {
            return;
        }

        if (!string.Equals(effectiveStatus, StatusDraft, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(effectiveStatus, StatusPendingMentorReview, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(effectiveStatus, StatusRegistrationOpen, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var violatingTeamCount = await _competitionRepository.CountParticipatingTeamsViolatingTeamSizeAsync(
            competition.CompetitionId,
            normalized.MinTeamMembers,
            normalized.MaxTeamMembers,
            cancellationToken);

        if (violatingTeamCount > 0)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                $"{TeamSizeRuleTighteningConflictCode}: Requested MinTeamMembers/MaxTeamMembers tightening violates {violatingTeamCount} participating team(s). No changes were applied.");
        }
    }

    private static ConfigurationPolicyViolation? GetConfigurationEditPolicyViolation(
        Competition competition,
        NormalizedCompetitionRequest normalized,
        bool isCriteriaChanged,
        bool isOrganizerJudgeAssignmentsChanged,
        decimal committedPrizeMonetaryTotal)
    {
        var changes = BuildConfigurationChangeSet(
            competition,
            normalized,
            isCriteriaChanged,
            isOrganizerJudgeAssignmentsChanged);
        if (!changes.HasAnyChanged)
        {
            return null;
        }

        var effectiveStatus = GetEffectiveStatusCode(competition.StatusCode, competition.PreviousStatusCode);
        if (!IsSupportedEffectiveStatus(effectiveStatus))
        {
            return new ConfigurationPolicyViolation(
                StatusCodes.Status409Conflict,
                $"Competition configuration is locked when effective status is {effectiveStatus}.");
        }

        if (IsTerminalStatus(competition.StatusCode))
        {
            if (changes.IsOnlyTextFieldChanged)
            {
                return new ConfigurationPolicyViolation(
                    StatusCodes.Status400BadRequest,
                    "Title, Summary, Description, and RulesText can only be edited while competition is non-terminal.");
            }

            return new ConfigurationPolicyViolation(
                StatusCodes.Status409Conflict,
                "Competition configuration is locked when status is CLOSED or CANCELLED.");
        }

        if (changes.HasAnyTimelineChanged)
        {
            if (IsTimelineFrozenStatus(effectiveStatus))
            {
                return new ConfigurationPolicyViolation(
                    StatusCodes.Status409Conflict,
                    "Timeline fields are locked for the current effective status.");
            }

            if (string.Equals(effectiveStatus, StatusRegistrationOpen, StringComparison.OrdinalIgnoreCase))
            {
                if (changes.IsRegistrationOpenChanged)
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "Only RegistrationCloseAt, SubmissionOpenAt, SubmissionCloseAt, VotingOpenAt, VotingCloseAt, ResultsPublishedAt, and AppealCloseAt can be updated when effective status is REGISTRATION_OPEN.");
                }

                if (changes.IsRegistrationCloseChanged && normalized.RegistrationCloseAt < competition.RegistrationCloseAt)
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "RegistrationCloseAt can only be moved later or kept the same when effective status is REGISTRATION_OPEN.");
                }

                if (changes.IsSubmissionOpenChanged && normalized.SubmissionOpenAt < competition.SubmissionOpenAt)
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "SubmissionOpenAt can only be moved later or kept the same when effective status is REGISTRATION_OPEN.");
                }

                if (changes.IsSubmissionCloseChanged && normalized.SubmissionCloseAt < competition.SubmissionCloseAt)
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "SubmissionCloseAt can only be moved later or kept the same when effective status is REGISTRATION_OPEN.");
                }

                if (changes.IsVotingOpenChanged && !IsNullableDateMovedLaterOrEqual(competition.VotingOpenAt, normalized.VotingOpenAt))
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "VotingOpenAt can only be moved later or kept the same when effective status is REGISTRATION_OPEN.");
                }

                if (changes.IsVotingCloseChanged && !IsNullableDateMovedLaterOrEqual(competition.VotingCloseAt, normalized.VotingCloseAt))
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "VotingCloseAt can only be moved later or kept the same when effective status is REGISTRATION_OPEN.");
                }

                if (changes.IsResultsPublishedChanged && !IsNullableDateMovedLaterOrEqual(competition.ResultsPublishedAt, normalized.ResultsPublishedAt))
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "ResultsPublishedAt can only be moved later or kept the same when effective status is REGISTRATION_OPEN.");
                }

                if (changes.IsAppealCloseChanged && !IsNullableDateMovedLaterOrEqual(competition.AppealCloseAt, normalized.AppealCloseAt))
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "AppealCloseAt can only be moved later or kept the same when effective status is REGISTRATION_OPEN.");
                }
            }

            if (string.Equals(effectiveStatus, StatusSubmissionOpen, StringComparison.OrdinalIgnoreCase))
            {
                if (changes.IsRegistrationOpenChanged || changes.IsRegistrationCloseChanged || changes.IsSubmissionOpenChanged)
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "Only SubmissionCloseAt, VotingOpenAt, VotingCloseAt, ResultsPublishedAt, and AppealCloseAt can be updated when effective status is SUBMISSION_OPEN.");
                }

                if (changes.IsSubmissionCloseChanged && normalized.SubmissionCloseAt < competition.SubmissionCloseAt)
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "SubmissionCloseAt can only be moved later or kept the same when effective status is SUBMISSION_OPEN.");
                }

                if (changes.IsVotingOpenChanged && !IsNullableDateMovedLaterOrEqual(competition.VotingOpenAt, normalized.VotingOpenAt))
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "VotingOpenAt can only be moved later or kept the same when effective status is SUBMISSION_OPEN.");
                }

                if (changes.IsVotingCloseChanged && !IsNullableDateMovedLaterOrEqual(competition.VotingCloseAt, normalized.VotingCloseAt))
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "VotingCloseAt can only be moved later or kept the same when effective status is SUBMISSION_OPEN.");
                }

                if (changes.IsResultsPublishedChanged && !IsNullableDateMovedLaterOrEqual(competition.ResultsPublishedAt, normalized.ResultsPublishedAt))
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "ResultsPublishedAt can only be moved later or kept the same when effective status is SUBMISSION_OPEN.");
                }

                if (changes.IsAppealCloseChanged && !IsNullableDateMovedLaterOrEqual(competition.AppealCloseAt, normalized.AppealCloseAt))
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "AppealCloseAt can only be moved later or kept the same when effective status is SUBMISSION_OPEN.");
                }
            }
        }

        if (changes.IsDraftOnlyFieldChanged
            && !string.Equals(effectiveStatus, StatusDraft, StringComparison.OrdinalIgnoreCase))
        {
            return new ConfigurationPolicyViolation(
                StatusCodes.Status409Conflict,
                "CompetitionCode and ParticipationModeCode can only be edited while effective status is DRAFT.");
        }

        if (changes.IsSubmissionDriveUrlChanged
            && !string.Equals(effectiveStatus, StatusDraft, StringComparison.OrdinalIgnoreCase))
        {
            return new ConfigurationPolicyViolation(
                StatusCodes.Status409Conflict,
                $"{SubmissionDriveUrlLockedAfterDraftCode}: SubmissionDriveUrl can only be edited while effective status is DRAFT.");
        }

        if (changes.IsOrganizerJudgeAssignmentsChanged
            && !string.Equals(effectiveStatus, StatusDraft, StringComparison.OrdinalIgnoreCase))
        {
            return new ConfigurationPolicyViolation(
                StatusCodes.Status409Conflict,
                $"{OrganizerJudgeAssignmentLockedAfterDraftCode}: Organizer judge assignments can only be edited while effective status is DRAFT.");
        }

        if (changes.IsBannerIdChanged
            && !string.Equals(effectiveStatus, StatusDraft, StringComparison.OrdinalIgnoreCase))
        {
            return new ConfigurationPolicyViolation(
                StatusCodes.Status409Conflict,
                $"{BannerLockedAfterDraftCode}: BannerId can only be edited while effective status is DRAFT.");
        }

        if (changes.IsEvaluationOrWeightChanged && IsSubmissionOpenOrLater(effectiveStatus))
        {
            return new ConfigurationPolicyViolation(
                StatusCodes.Status409Conflict,
                "EvaluationModeCode, OrganizerWeightPct, and LikeWeightPct are locked from SUBMISSION_OPEN onward.");
        }

        if (changes.IsCriteriaChanged && IsSubmissionOpenOrLater(effectiveStatus))
        {
            return new ConfigurationPolicyViolation(
                StatusCodes.Status409Conflict,
                "Scoring criteria can only be edited before effective status reaches SUBMISSION_OPEN.");
        }

        if (changes.IsFundingSourceChanged && HasFirstMentorReviewRequestRecorded(competition))
        {
            return new ConfigurationPolicyViolation(
                StatusCodes.Status409Conflict,
                "FundingSourceCode cannot be changed after the first mentor review request has been recorded.");
        }

        if (changes.IsTotalBudgetChanged
            && normalized.TotalBudgetVnd < competition.TotalBudgetVnd
            && normalized.TotalBudgetVnd < committedPrizeMonetaryTotal)
        {
            return new ConfigurationPolicyViolation(
                StatusCodes.Status400BadRequest,
                "TotalBudgetVnd cannot be decreased below total committed prize monetary value.");
        }

        return null;
    }

    private static ConfigurationChangeSet BuildConfigurationChangeSet(
        Competition competition,
        NormalizedCompetitionRequest normalized,
        bool isCriteriaChanged,
        bool isOrganizerJudgeAssignmentsChanged)
    {
        return new ConfigurationChangeSet(
            IsCompetitionCodeChanged: !string.Equals(competition.CompetitionCode, normalized.CompetitionCode, StringComparison.OrdinalIgnoreCase),
            IsTitleChanged: !string.Equals(competition.Title, normalized.Title, StringComparison.Ordinal),
            IsSummaryChanged: !AreNullableStringsEqual(competition.Summary, normalized.Summary),
            IsDescriptionChanged: !AreNullableStringsEqual(competition.Description, normalized.Description),
            IsRulesTextChanged: !AreNullableStringsEqual(competition.RulesText, normalized.RulesText),
            IsSubmissionDriveUrlChanged: !AreNullableStringsEqual(competition.SubmissionDriveUrl, normalized.SubmissionDriveUrl),
            IsBannerIdChanged: competition.BannerId != normalized.BannerId,
            IsOrganizerJudgeAssignmentsChanged: isOrganizerJudgeAssignmentsChanged,
            IsParticipationModeChanged: !string.Equals(competition.ParticipationModeCode, normalized.ParticipationModeCode, StringComparison.OrdinalIgnoreCase),
            IsEvaluationModeChanged: !string.Equals(competition.EvaluationModeCode, normalized.EvaluationModeCode, StringComparison.OrdinalIgnoreCase),
            IsFundingSourceChanged: !string.Equals(competition.FundingSourceCode, normalized.FundingSourceCode, StringComparison.OrdinalIgnoreCase),
            IsTotalBudgetChanged: competition.TotalBudgetVnd != normalized.TotalBudgetVnd,
            IsOrganizerWeightChanged: competition.OrganizerWeightPct != normalized.OrganizerWeightPct,
            IsLikeWeightChanged: competition.LikeWeightPct != normalized.LikeWeightPct,
            IsMinTeamMembersChanged: competition.MinTeamMembers != normalized.MinTeamMembers,
            IsMaxTeamMembersChanged: competition.MaxTeamMembers != normalized.MaxTeamMembers,
            IsRegistrationOpenChanged: competition.RegistrationOpenAt != normalized.RegistrationOpenAt,
            IsRegistrationCloseChanged: competition.RegistrationCloseAt != normalized.RegistrationCloseAt,
            IsSubmissionOpenChanged: competition.SubmissionOpenAt != normalized.SubmissionOpenAt,
            IsSubmissionCloseChanged: competition.SubmissionCloseAt != normalized.SubmissionCloseAt,
            IsVotingOpenChanged: competition.VotingOpenAt != normalized.VotingOpenAt,
            IsVotingCloseChanged: competition.VotingCloseAt != normalized.VotingCloseAt,
            IsResultsPublishedChanged: competition.ResultsPublishedAt != normalized.ResultsPublishedAt,
            IsAppealCloseChanged: competition.AppealCloseAt != normalized.AppealCloseAt,
            IsCriteriaChanged: isCriteriaChanged);
    }

    private static object BuildSettingsUpdateAuditDetails(
        Competition competition,
        NormalizedCompetitionRequest normalized,
        bool isCriteriaChanged,
        bool isOrganizerJudgeAssignmentsChanged,
        int? criteriaCount,
        int? activeCriteriaCount)
    {
        var changes = BuildConfigurationChangeSet(
            competition,
            normalized,
            isCriteriaChanged,
            isOrganizerJudgeAssignmentsChanged);
        var changedFieldCodes = GetChangedFieldCodes(changes);

        var textChanges = new List<object>();
        if (changes.IsTitleChanged)
        {
            textChanges.Add(new { Field = "Title", OldValue = competition.Title, NewValue = normalized.Title });
        }

        if (changes.IsSummaryChanged)
        {
            textChanges.Add(new { Field = "Summary", OldValue = competition.Summary, NewValue = normalized.Summary });
        }

        if (changes.IsDescriptionChanged)
        {
            textChanges.Add(new { Field = "Description", OldValue = competition.Description, NewValue = normalized.Description });
        }

        if (changes.IsRulesTextChanged)
        {
            textChanges.Add(new { Field = "RulesText", OldValue = competition.RulesText, NewValue = normalized.RulesText });
        }

        return new
        {
            competition.StatusCode,
            EffectiveStatusCode = GetEffectiveStatusCode(competition.StatusCode, competition.PreviousStatusCode),
            competition.ParticipationModeCode,
            competition.EvaluationModeCode,
            ChangedFieldCodes = changedFieldCodes,
            TextChanges = textChanges.Count == 0 ? null : textChanges,
            CriteriaSummary = isCriteriaChanged
                ? new
                {
                    CriteriaCount = criteriaCount ?? 0,
                    ActiveCriteriaCount = activeCriteriaCount ?? 0
                }
                : null
        };
    }

    private static List<string> GetChangedFieldCodes(ConfigurationChangeSet changes)
    {
        var codes = new List<string>();

        if (changes.IsCompetitionCodeChanged) codes.Add("CompetitionCode");
        if (changes.IsTitleChanged) codes.Add("Title");
        if (changes.IsSummaryChanged) codes.Add("Summary");
        if (changes.IsDescriptionChanged) codes.Add("Description");
        if (changes.IsRulesTextChanged) codes.Add("RulesText");
        if (changes.IsSubmissionDriveUrlChanged) codes.Add("SubmissionDriveUrl");
        if (changes.IsBannerIdChanged) codes.Add("BannerId");
        if (changes.IsOrganizerJudgeAssignmentsChanged) codes.Add("OrganizerJudgeAssignments");
        if (changes.IsParticipationModeChanged) codes.Add("ParticipationModeCode");
        if (changes.IsEvaluationModeChanged) codes.Add("EvaluationModeCode");
        if (changes.IsFundingSourceChanged) codes.Add("FundingSourceCode");
        if (changes.IsTotalBudgetChanged) codes.Add("TotalBudgetVnd");
        if (changes.IsOrganizerWeightChanged) codes.Add("OrganizerWeightPct");
        if (changes.IsLikeWeightChanged) codes.Add("LikeWeightPct");
        if (changes.IsMinTeamMembersChanged) codes.Add("MinTeamMembers");
        if (changes.IsMaxTeamMembersChanged) codes.Add("MaxTeamMembers");
        if (changes.IsRegistrationOpenChanged) codes.Add("RegistrationOpenAt");
        if (changes.IsRegistrationCloseChanged) codes.Add("RegistrationCloseAt");
        if (changes.IsSubmissionOpenChanged) codes.Add("SubmissionOpenAt");
        if (changes.IsSubmissionCloseChanged) codes.Add("SubmissionCloseAt");
        if (changes.IsVotingOpenChanged) codes.Add("VotingOpenAt");
        if (changes.IsVotingCloseChanged) codes.Add("VotingCloseAt");
        if (changes.IsResultsPublishedChanged) codes.Add("ResultsPublishedAt");
        if (changes.IsAppealCloseChanged) codes.Add("AppealCloseAt");
        if (changes.IsCriteriaChanged) codes.Add("ScoringCriteria");

        return codes;
    }

    private static bool HasFirstMentorReviewRequestRecorded(Competition competition)
    {
        if (competition.MentorReviewRequestedAt.HasValue)
        {
            return true;
        }

        return string.Equals(competition.MentorReviewStatusCode, MentorReviewPending, StringComparison.OrdinalIgnoreCase)
               || string.Equals(competition.MentorReviewStatusCode, MentorReviewApproved, StringComparison.OrdinalIgnoreCase)
               || string.Equals(competition.MentorReviewStatusCode, MentorReviewRejected, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsSupportedEffectiveStatus(string effectiveStatus)
    {
        return string.Equals(effectiveStatus, StatusDraft, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusPendingMentorReview, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusRegistrationOpen, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusSubmissionOpen, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusJudging, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusResultsPublished, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusAppealOpen, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusAwarding, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusClosed, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusCancelled, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsTimelineFrozenStatus(string effectiveStatus)
    {
        return string.Equals(effectiveStatus, StatusPendingMentorReview, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusJudging, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusResultsPublished, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusAppealOpen, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusAwarding, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusClosed, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusCancelled, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsTeamSizeRuleLockedStatus(string effectiveStatus)
    {
        return string.Equals(effectiveStatus, StatusSubmissionOpen, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusJudging, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusResultsPublished, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusAppealOpen, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusAwarding, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsSubmissionOpenOrLater(string effectiveStatus)
    {
        return string.Equals(effectiveStatus, StatusSubmissionOpen, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusJudging, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusResultsPublished, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusAppealOpen, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusAwarding, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusClosed, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusCancelled, StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasScoringCriteriaChanged(
        IReadOnlyCollection<ScoringCriterion> existingCriteria,
        IReadOnlyCollection<NormalizedScoringCriterion> incomingCriteria)
    {
        var current = existingCriteria
            .Select(x => new NormalizedScoringCriterion(
                CriterionCode: (x.CriterionCode ?? string.Empty).Trim().ToUpperInvariant(),
                CriterionName: (x.CriterionName ?? string.Empty).Trim(),
                Description: NullIfWhiteSpace(x.Description),
                MaxScore: x.MaxScore,
                WeightPct: x.WeightPct,
                SortOrder: x.SortOrder,
                IsActive: x.IsActive))
            .OrderBy(x => x.CriterionCode, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var requested = incomingCriteria
            .OrderBy(x => x.CriterionCode, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (current.Count != requested.Count)
        {
            return true;
        }

        for (var index = 0; index < current.Count; index++)
        {
            var left = current[index];
            var right = requested[index];
            if (!string.Equals(left.CriterionCode, right.CriterionCode, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(left.CriterionName, right.CriterionName, StringComparison.Ordinal)
                || !AreNullableStringsEqual(left.Description, right.Description)
                || left.MaxScore != right.MaxScore
                || left.WeightPct != right.WeightPct
                || left.SortOrder != right.SortOrder
                || left.IsActive != right.IsActive)
            {
                return true;
            }
        }

        return false;
    }

    private static string GetEffectiveStatusCode(string? statusCode, string? previousStatusCode)
    {
        if (string.Equals(statusCode, StatusPaused, StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(previousStatusCode))
        {
            return previousStatusCode.Trim().ToUpperInvariant();
        }

        return string.IsNullOrWhiteSpace(statusCode)
            ? "(UNKNOWN)"
            : statusCode.Trim().ToUpperInvariant();
    }

    private static string ResolveMonitorActiveStageCode(string? statusCode, string? previousStatusCode)
    {
        if (string.Equals(statusCode, StatusPaused, StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrWhiteSpace(previousStatusCode)
                ? "UNKNOWN"
                : previousStatusCode.Trim().ToUpperInvariant();
        }

        return string.IsNullOrWhiteSpace(statusCode)
            ? "UNKNOWN"
            : statusCode.Trim().ToUpperInvariant();
    }

    private static bool CanResumePausedCompetition(string? previousStatusCode)
    {
        var normalizedPreviousStatus = NullIfWhiteSpace(previousStatusCode)?.ToUpperInvariant();
        return normalizedPreviousStatus is not null
            && MentorMonitorStatuses.Contains(normalizedPreviousStatus, StringComparer.OrdinalIgnoreCase)
            && !string.Equals(normalizedPreviousStatus, StatusPaused, StringComparison.OrdinalIgnoreCase);
    }

    private static bool AreNullableStringsEqual(string? left, string? right)
    {
        return string.Equals(NullIfWhiteSpace(left), NullIfWhiteSpace(right), StringComparison.Ordinal);
    }

    private static bool IsNullableDateMovedLaterOrEqual(DateTime? current, DateTime? requested)
    {
        return !current.HasValue || (requested.HasValue && requested.Value >= current.Value);
    }

    private static bool TryNormalizeScoringCriteria(
        IReadOnlyCollection<ScoringCriterionUpsertRequest>? criteria,
        string evaluationModeCode,
        out List<NormalizedScoringCriterion> normalizedCriteria,
        out string? validationError)
    {
        normalizedCriteria = [];
        validationError = null;
        var normalizedEvaluationMode = NullIfWhiteSpace(evaluationModeCode)?.ToUpperInvariant() ?? EvaluationOrganizerOnly;

        // LIKE_ONLY does not use organizer scoring criteria.
        // Canonical rule: ignore payload and persist criteria as empty.
        if (string.Equals(normalizedEvaluationMode, EvaluationLikeOnly, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var source = criteria ?? [];
        var duplicateCodeGuard = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var index = 0;
        foreach (var item in source)
        {
            index++;

            var criterionCode = NullIfWhiteSpace(item.CriterionCode)?.ToUpperInvariant();
            var criterionName = NullIfWhiteSpace(item.CriterionName);
            var description = NullIfWhiteSpace(item.Description);
            var sortOrder = item.SortOrder ?? index;

            if (criterionCode is null)
            {
                validationError = $"CriterionCode is required at item {index}.";
                return false;
            }
            if (criterionCode.Length > 40)
            {
                validationError = $"CriterionCode must be 40 characters or fewer at item {index}.";
                return false;
            }
            if (!duplicateCodeGuard.Add(criterionCode))
            {
                validationError = $"Duplicate CriterionCode '{criterionCode}' is not allowed.";
                return false;
            }

            if (criterionName is null)
            {
                validationError = $"CriterionName is required at item {index}.";
                return false;
            }
            if (criterionName.Length > 200)
            {
                validationError = $"CriterionName must be 200 characters or fewer at item {index}.";
                return false;
            }

            if (description is not null && description.Length > 1000)
            {
                validationError = $"Description must be 1000 characters or fewer at item {index}.";
                return false;
            }

            if (item.MaxScore <= 0)
            {
                validationError = $"MaxScore must be greater than 0 at item {index}.";
                return false;
            }

            if (item.WeightPct <= 0 || item.WeightPct > 100)
            {
                validationError = $"WeightPct must be > 0 and <= 100 at item {index}.";
                return false;
            }

            if (sortOrder < 1)
            {
                validationError = $"SortOrder must be greater than or equal to 1 at item {index}.";
                return false;
            }

            normalizedCriteria.Add(new NormalizedScoringCriterion(
                CriterionCode: criterionCode,
                CriterionName: criterionName,
                Description: description,
                MaxScore: item.MaxScore,
                WeightPct: item.WeightPct,
                SortOrder: sortOrder,
                IsActive: item.IsActive));
        }

        if (normalizedEvaluationMode != EvaluationLikeOnly)
        {
            var activeCriteria = normalizedCriteria.Where(x => x.IsActive).ToList();
            if (activeCriteria.Count == 0)
            {
                validationError = "At least one active scoring criterion is required for this evaluation mode.";
                return false;
            }

            var activeWeightTotal = activeCriteria.Sum(x => x.WeightPct);
            if (Math.Abs(activeWeightTotal - 100m) > 0.001m)
            {
                validationError = "The total WeightPct of active scoring criteria must be exactly 100.";
                return false;
            }
        }

        return true;
    }

    private static DateTime EnsureUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }

    private static CompetitionResponse MapCompetition(Competition competition)
    {
        return new CompetitionResponse
        {
            CompetitionId = competition.CompetitionId,
            CompetitionCode = competition.CompetitionCode,
            Title = competition.Title,
            Summary = competition.Summary,
            Description = competition.Description,
            RulesText = competition.RulesText,
            SubmissionDriveUrl = competition.SubmissionDriveUrl,
            BannerId = competition.BannerId,
            OrganizerJudgeUserIds = competition.CompetitionOrganizerJudges
                .Select(x => x.OrganizerUserId)
                .Distinct()
                .ToList(),
            StatusCode = competition.StatusCode,
            PreviousStatusCode = competition.PreviousStatusCode,
            ParticipationModeCode = competition.ParticipationModeCode,
            EvaluationModeCode = competition.EvaluationModeCode,
            FundingSourceCode = competition.FundingSourceCode,
            TotalBudgetVnd = competition.TotalBudgetVnd,
            OrganizerWeightPct = competition.OrganizerWeightPct,
            LikeWeightPct = competition.LikeWeightPct,
            MinTeamMembers = competition.MinTeamMembers,
            MaxTeamMembers = competition.MaxTeamMembers,
            RegistrationOpenAt = competition.RegistrationOpenAt,
            RegistrationCloseAt = competition.RegistrationCloseAt,
            SubmissionOpenAt = competition.SubmissionOpenAt,
            SubmissionCloseAt = competition.SubmissionCloseAt,
            VotingOpenAt = competition.VotingOpenAt,
            VotingCloseAt = competition.VotingCloseAt,
            ResultsPublishedAt = competition.ResultsPublishedAt,
            AppealCloseAt = competition.AppealCloseAt,
            ApprovedAt = competition.ApprovedAt,
            ApprovedByUserId = competition.ApprovedByUserId,
            MentorReviewStatusCode = competition.MentorReviewStatusCode,
            MentorReviewRequestedAt = competition.MentorReviewRequestedAt,
            MentorReviewRequestedByUserId = competition.MentorReviewRequestedByUserId,
            MentorReviewedAt = competition.MentorReviewedAt,
            MentorReviewedByUserId = competition.MentorReviewedByUserId,
            MentorReviewNote = competition.MentorReviewNote,
            CreatedByUserId = competition.CreatedByUserId,
            CreatedByDisplayName = competition.CreatedByUser?.FullName,
            CreatedByEmail = competition.CreatedByUser?.Email,
            CreatedByAvatarUrl = competition.CreatedByUser?.AvatarUrl,
            UpdatedByUserId = competition.UpdatedByUserId,
            PausedAt = competition.PausedAt,
            PausedByUserId = competition.PausedByUserId,
            PauseReason = competition.PauseReason,
            CreatedAt = competition.CreatedAt,
            UpdatedAt = competition.UpdatedAt,
            VersionToken = Convert.ToBase64String(competition.RowVersion)
        };
    }

    private static ScoringCriterionResponse MapScoringCriterion(ScoringCriterion criterion)
    {
        return new ScoringCriterionResponse
        {
            CriterionId = criterion.CriterionId,
            CompetitionId = criterion.CompetitionId,
            CriterionCode = criterion.CriterionCode,
            CriterionName = criterion.CriterionName,
            Description = criterion.Description,
            MaxScore = criterion.MaxScore,
            WeightPct = criterion.WeightPct,
            SortOrder = criterion.SortOrder,
            IsActive = criterion.IsActive,
            CreatedAt = criterion.CreatedAt
        };
    }

    private static string? NullIfWhiteSpace(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static bool IsTerminalStatus(string? statusCode)
    {
        return string.Equals(statusCode, StatusClosed, StringComparison.OrdinalIgnoreCase)
            || string.Equals(statusCode, StatusCancelled, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsMentorReviewableStatus(string? statusCode)
    {
        return MentorReviewableStatuses.Contains(statusCode ?? string.Empty, StringComparer.OrdinalIgnoreCase);
    }

    private static string ResolveOrganizerDashboardGroup(string? statusCode)
    {
        if (string.Equals(statusCode, StatusClosed, StringComparison.OrdinalIgnoreCase)
            || string.Equals(statusCode, StatusCancelled, StringComparison.OrdinalIgnoreCase))
        {
            return "completed";
        }

        if (IsOrganizerDashboardOngoingStatus(statusCode))
        {
            return "ongoing";
        }

        return "draft";
    }

    private static bool IsOrganizerDashboardOngoingStatus(string? statusCode)
    {
        return string.Equals(statusCode, StatusRegistrationOpen, StringComparison.OrdinalIgnoreCase)
            || string.Equals(statusCode, StatusSubmissionOpen, StringComparison.OrdinalIgnoreCase)
            || string.Equals(statusCode, StatusJudging, StringComparison.OrdinalIgnoreCase)
            || string.Equals(statusCode, StatusResultsPublished, StringComparison.OrdinalIgnoreCase)
            || string.Equals(statusCode, StatusAppealOpen, StringComparison.OrdinalIgnoreCase)
            || string.Equals(statusCode, StatusAwarding, StringComparison.OrdinalIgnoreCase)
            || string.Equals(statusCode, StatusPaused, StringComparison.OrdinalIgnoreCase);
    }

    private static int CalculateTimelineProgressPct(
        DateTime registrationOpenAt,
        DateTime submissionCloseAt,
        DateTime nowUtc)
    {
        if (submissionCloseAt <= registrationOpenAt)
        {
            return 0;
        }

        if (nowUtc <= registrationOpenAt)
        {
            return 0;
        }

        if (nowUtc >= submissionCloseAt)
        {
            return 100;
        }

        var totalWindow = submissionCloseAt - registrationOpenAt;
        if (totalWindow.TotalSeconds <= 0)
        {
            return 0;
        }

        var elapsed = nowUtc - registrationOpenAt;
        var ratio = elapsed.TotalSeconds / totalWindow.TotalSeconds;
        var clamped = Math.Clamp(ratio, 0d, 1d);
        return (int)Math.Round(clamped * 100d, MidpointRounding.AwayFromZero);
    }

    private static bool RequiresOrganizerScoringCriteria(string? evaluationModeCode)
    {
        return !string.Equals(evaluationModeCode, EvaluationLikeOnly, StringComparison.OrdinalIgnoreCase);
    }

    private static CompetitionConcurrencyException BuildConcurrencyException(Competition competition)
    {
        return new CompetitionConcurrencyException(
            message: "Competition was updated by another user. Refresh to load the latest data.",
            currentUpdatedAt: competition.UpdatedAt,
            currentVersionToken: Convert.ToBase64String(competition.RowVersion));
    }

    private static bool TryParseVersionToken(string? versionToken, out byte[] rowVersion)
    {
        rowVersion = [];
        if (string.IsNullOrWhiteSpace(versionToken))
        {
            return false;
        }

        try
        {
            rowVersion = Convert.FromBase64String(versionToken.Trim());
            return rowVersion.Length > 0;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool IsExpectedVersion(byte[] actualRowVersion, byte[] expectedRowVersion)
    {
        return actualRowVersion.Length == expectedRowVersion.Length
            && actualRowVersion.SequenceEqual(expectedRowVersion);
    }

    private static bool IsVisibleToAuthUser(string? statusCode)
    {
        return !string.Equals(statusCode, StatusDraft, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(statusCode, StatusPendingMentorReview, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsResultsVisibleForAuthUser(string? statusCode, DateTime? resultsPublishedAt, DateTime nowUtc)
    {
        if (resultsPublishedAt.HasValue && resultsPublishedAt.Value <= nowUtc)
        {
            return true;
        }

        return string.Equals(statusCode, StatusResultsPublished, StringComparison.OrdinalIgnoreCase)
            || string.Equals(statusCode, StatusAppealOpen, StringComparison.OrdinalIgnoreCase)
            || string.Equals(statusCode, StatusAwarding, StringComparison.OrdinalIgnoreCase)
            || string.Equals(statusCode, StatusClosed, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsEndedCompetition(string? statusCode, DateTime? closedAt, DateTime nowUtc)
    {
        return string.Equals(statusCode, StatusClosed, StringComparison.OrdinalIgnoreCase)
            || string.Equals(statusCode, StatusCancelled, StringComparison.OrdinalIgnoreCase)
            || (closedAt.HasValue && closedAt.Value <= nowUtc);
    }

    private static bool HasValidTimelineForAuthList(AuthCompetitionSummaryResponse competition)
    {
        if (competition.RegistrationOpenAt >= competition.RegistrationCloseAt)
        {
            return false;
        }

        if (competition.SubmissionOpenAt >= competition.SubmissionCloseAt)
        {
            return false;
        }

        return competition.SubmissionOpenAt >= competition.RegistrationOpenAt;
    }

    private static CompetitionParticipantSummaryResponse NormalizeParticipantSummary(CompetitionParticipantSummaryResponse summary)
    {
        var normalizedStatus = NormalizeParticipantStatusCode(summary.RegistrationStatusCode);
        return new CompetitionParticipantSummaryResponse
        {
            ParticipantId = summary.ParticipantId,
            CompetitionId = summary.CompetitionId,
            UserId = summary.UserId,
            DisplayName = summary.DisplayName,
            Email = summary.Email,
            AvatarUrl = summary.AvatarUrl,
            RegistrationStatusCode = normalizedStatus,
            RegisteredAt = summary.RegisteredAt,
            WithdrawnAt = summary.WithdrawnAt,
            DisqualifiedAt = summary.DisqualifiedAt,
            Notes = summary.Notes,
            TeamId = summary.TeamId,
            TeamName = summary.TeamName,
            IsActiveTeamMember = summary.IsActiveTeamMember,
            IsTeamLeader = summary.IsTeamLeader
        };
    }

    private static string NormalizeParticipantStatusCode(string? statusCode)
    {
        if (string.Equals(statusCode, ParticipantLegacyApproved, StringComparison.OrdinalIgnoreCase))
        {
            return ParticipantRegistered;
        }

        return NullIfWhiteSpace(statusCode)?.ToUpperInvariant() ?? string.Empty;
    }

    private static void ApplySubmissionRemovalStatus(
        Submission submission,
        string removalType,
        string reason,
        DateTime now,
        Guid actorUserId)
    {
        if (string.Equals(removalType, ParticipantWithdrawn, StringComparison.OrdinalIgnoreCase))
        {
            submission.StatusCode = SubmissionStatusWithdrawn;
            submission.WithdrawnAt = now;
            submission.DisqualifiedReason = null;
        }
        else
        {
            submission.StatusCode = SubmissionStatusDisqualified;
            submission.DisqualifiedReason = reason;
            submission.WithdrawnAt = null;
        }

        submission.UpdatedByUserId = actorUserId;
        submission.UpdatedAt = now;
    }

    private async Task<CompetitionTeamActionResponse> ApplyTeamActionAsync(
        Guid competitionId,
        Guid teamId,
        Guid currentUserId,
        CompetitionTeamActionRequest request,
        string actionCode,
        string participantStatusApplied,
        byte teamStatusCode,
        string teamSubmissionStatusCode,
        string auditActionCode,
        CancellationToken cancellationToken)
    {
        var reason = NullIfWhiteSpace(request?.Reason);
        if (reason is null)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "Reason is required.");
        }

        if (reason.Length > 1000)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "Reason must be 1000 characters or fewer.");
        }

        var competition = await _competitionRepository.GetCompetitionAsync(competitionId, cancellationToken);
        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        if (IsTerminalStatus(competition.StatusCode))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Cannot perform team action because competition is CLOSED or CANCELLED.");
        }

        if (!string.Equals(competition.ParticipationModeCode, ParticipationTeam, StringComparison.OrdinalIgnoreCase))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Team actions are only supported when ParticipationModeCode is TEAM.");
        }

        var team = await _competitionRepository.GetTeamByIdAsync(
            competitionId,
            teamId,
            cancellationToken);
        if (team is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound, "Team not found.");
        }

        if (team.Status == TeamStatusCode.Deleted)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Team is already deleted.");
        }

        var activeTeamMembers = await _competitionRepository.GetActiveTeamMembersAsync(teamId, cancellationToken);
        if (activeTeamMembers.Count == 0)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Team has no active members.");
        }

        var activeMemberUserIds = activeTeamMembers
            .Select(x => x.UserId)
            .Where(x => x != Guid.Empty)
            .Distinct()
            .ToList();

        var participantsByUser = await _competitionRepository.GetParticipantsByUserIdsAsync(
            competitionId,
            activeMemberUserIds,
            cancellationToken);

        var participantsToUpdate = participantsByUser
            .Where(x => IsParticipantActiveForAction(x.RegistrationStatusCode))
            .ToList();
        if (participantsToUpdate.Count == 0)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Team has no active participants to process.");
        }

        var now = DateTime.UtcNow;
        string? submissionStatusApplied = null;

        await using var transaction = await _competitionRepository.BeginTransactionAsync(cancellationToken);
        try
        {
            foreach (var participant in participantsToUpdate)
            {
                participant.RegistrationStatusCode = participantStatusApplied;
                participant.Notes = reason;

                if (string.Equals(participantStatusApplied, ParticipantWithdrawn, StringComparison.OrdinalIgnoreCase))
                {
                    participant.WithdrawnAt = now;
                    participant.DisqualifiedAt = null;
                }
                else
                {
                    participant.DisqualifiedAt = now;
                    participant.WithdrawnAt = null;
                }
            }

            foreach (var teamMember in activeTeamMembers)
            {
                teamMember.State = false;
                teamMember.IsLeader = false;
            }

            var teamSubmission = await _competitionRepository.GetTeamSubmissionAsync(
                competitionId,
                teamId,
                cancellationToken);
            if (teamSubmission is not null)
            {
                if (string.Equals(teamSubmissionStatusCode, SubmissionStatusWithdrawn, StringComparison.OrdinalIgnoreCase))
                {
                    teamSubmission.StatusCode = SubmissionStatusWithdrawn;
                    teamSubmission.WithdrawnAt = now;
                    teamSubmission.DisqualifiedReason = null;
                }
                else
                {
                    teamSubmission.StatusCode = SubmissionStatusDisqualified;
                    teamSubmission.DisqualifiedReason = reason;
                    teamSubmission.WithdrawnAt = null;
                }

                teamSubmission.UpdatedByUserId = currentUserId;
                teamSubmission.UpdatedAt = now;
                submissionStatusApplied = teamSubmission.StatusCode;
            }

            var previousTeamStatus = team.Status;
            team.Status = teamStatusCode;
            team.UpdatedAt = now;

            _competitionRepository.AddAuditLog(BuildAuditLog(
                actorUserId: currentUserId,
                actionCode: auditActionCode,
                entityId: team.TeamId,
                competitionId: competition.CompetitionId,
                details: new
                {
                    ActionCode = actionCode,
                    TeamId = team.TeamId,
                    TeamName = team.TeamName,
                    TeamPreviousStatus = previousTeamStatus,
                    TeamNewStatus = teamStatusCode,
                    AffectedParticipantCount = participantsToUpdate.Count,
                    ParticipantStatusApplied = participantStatusApplied,
                    TeamSubmissionStatusApplied = submissionStatusApplied,
                    Reason = reason
                }));

            await _competitionRepository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        try
        {
            var notificationMessage = string.Equals(actionCode, TeamActionSuspend, StringComparison.OrdinalIgnoreCase)
                ? $"Your team in {competition.CompetitionCode} - {competition.Title} was suspended."
                : $"Your team in {competition.CompetitionCode} - {competition.Title} was removed.";
            var notificationPayload = participantsToUpdate
                .Select(x => (
                    userId: x.UserId,
                    data: new Dictionary<string, string>
                    {
                        ["CompetitionName"] = competition.Title,
                        ["CompetitionCode"] = competition.CompetitionCode,
                        ["RemovalType"] = participantStatusApplied,
                        ["Reason"] = reason,
                        ["title"] = "Team participation updated",
                        ["message"] = notificationMessage
                    }))
                .ToList();

            await _notificationService.NotifyBulkAsync(
                payloads: notificationPayload,
                type: NotificationTypes.ParticipantRemoved,
                sendEmail: true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to send team action notifications. CompetitionId={CompetitionId}, TeamId={TeamId}, Action={ActionCode}",
                competitionId,
                teamId,
                actionCode);
        }

        return new CompetitionTeamActionResponse
        {
            CompetitionId = competitionId,
            TeamId = teamId,
            ActionCode = actionCode,
            AffectedParticipantCount = participantsToUpdate.Count,
            ParticipantStatusApplied = participantStatusApplied,
            TeamStatusCode = teamStatusCode,
            TeamSubmissionStatusCode = submissionStatusApplied,
            OccurredAtUtc = now
        };
    }

    private static bool IsParticipantActiveForAction(string? registrationStatusCode)
    {
        return string.Equals(registrationStatusCode, ParticipantRegistered, StringComparison.OrdinalIgnoreCase)
               || string.Equals(registrationStatusCode, ParticipantLegacyApproved, StringComparison.OrdinalIgnoreCase);
    }

    private async Task NotifyCompetitionMonitorStatusChangedAsync(
        Competition competition,
        Guid actorUserId,
        bool isSuspended,
        string previousStatus,
        string newStatus,
        string? note,
        CancellationToken cancellationToken)
    {
        try
        {
            var organizerIds = await _competitionRepository.GetActiveOrganizerUserIdsAsync(cancellationToken);
            var participantIds = await _competitionRepository.GetActiveParticipantUserIdsAsync(
                competition.CompetitionId,
                cancellationToken);

            var recipientIds = organizerIds
                .Concat(participantIds)
                .Distinct()
                .ToList();

            if (recipientIds.Count == 0)
            {
                return;
            }

            var notificationType = isSuspended
                ? NotificationTypes.CompetitionSuspended
                : NotificationTypes.CompetitionResumed;

            var actionLabel = isSuspended ? "suspended" : "resumed";
            var message = $"Competition {competition.CompetitionCode} - {competition.Title} was {actionLabel}. Status {previousStatus} -> {newStatus}.";
            if (!string.IsNullOrWhiteSpace(note))
            {
                message += $" Note: {note}";
            }

            var notificationData = new Dictionary<string, string>
            {
                ["CompetitionName"] = competition.Title,
                ["PreviousStatus"] = previousStatus,
                ["CurrentStatus"] = newStatus,
                ["ActionBy"] = actorUserId.ToString(),
                ["AtUtc"] = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss 'UTC'"),
                ["Note"] = note ?? string.Empty,
                ["title"] = isSuspended ? "Competition Suspended" : "Competition Resumed",
                ["message"] = message
            };

            var payloads = recipientIds
                .Select(userId => (
                    userId: userId,
                    data: new Dictionary<string, string>(notificationData)))
                .ToList();

            await _notificationService.NotifyBulkAsync(
                payloads: payloads,
                type: notificationType,
                sendEmail: true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to dispatch monitor status notifications for competition {CompetitionId}.",
                competition.CompetitionId);
        }
    }

    private static AuditLog BuildAuditLog(
        Guid actorUserId,
        string actionCode,
        Guid entityId,
        Guid? competitionId,
        object? details)
    {
        return new AuditLog
        {
            AuditLogId = Guid.NewGuid(),
            ActorUserId = actorUserId,
            ActionCode = actionCode,
            EntityTypeCode = "Competition",
            EntityId = entityId,
            CompetitionId = competitionId,
            CorrelationId = Guid.NewGuid(),
            DetailsJson = details is null ? null : JsonSerializer.Serialize(details),
            OccurredAt = DateTime.UtcNow
        };
    }

    private sealed record ConfigurationPolicyViolation(
        int StatusCode,
        string Message);

    private sealed record ConfigurationChangeSet(
        bool IsCompetitionCodeChanged,
        bool IsTitleChanged,
        bool IsSummaryChanged,
        bool IsDescriptionChanged,
        bool IsRulesTextChanged,
        bool IsSubmissionDriveUrlChanged,
        bool IsBannerIdChanged,
        bool IsOrganizerJudgeAssignmentsChanged,
        bool IsParticipationModeChanged,
        bool IsEvaluationModeChanged,
        bool IsFundingSourceChanged,
        bool IsTotalBudgetChanged,
        bool IsOrganizerWeightChanged,
        bool IsLikeWeightChanged,
        bool IsMinTeamMembersChanged,
        bool IsMaxTeamMembersChanged,
        bool IsRegistrationOpenChanged,
        bool IsRegistrationCloseChanged,
        bool IsSubmissionOpenChanged,
        bool IsSubmissionCloseChanged,
        bool IsVotingOpenChanged,
        bool IsVotingCloseChanged,
        bool IsResultsPublishedChanged,
        bool IsAppealCloseChanged,
        bool IsCriteriaChanged)
    {
        public bool IsTextFieldChanged =>
            IsTitleChanged || IsSummaryChanged || IsDescriptionChanged || IsRulesTextChanged;

        public bool IsOnlyTextFieldChanged =>
            IsTextFieldChanged
            && !IsCompetitionCodeChanged
            && !IsSubmissionDriveUrlChanged
            && !IsBannerIdChanged
            && !IsOrganizerJudgeAssignmentsChanged
            && !IsParticipationModeChanged
            && !IsEvaluationModeChanged
            && !IsFundingSourceChanged
            && !IsTotalBudgetChanged
            && !IsOrganizerWeightChanged
            && !IsLikeWeightChanged
            && !IsMinTeamMembersChanged
            && !IsMaxTeamMembersChanged
            && !HasAnyTimelineChanged
            && !IsCriteriaChanged;

        public bool HasAnyTimelineChanged =>
            IsRegistrationOpenChanged
            || IsRegistrationCloseChanged
            || IsSubmissionOpenChanged
            || IsSubmissionCloseChanged
            || IsVotingOpenChanged
            || IsVotingCloseChanged
            || IsResultsPublishedChanged
            || IsAppealCloseChanged;

        public bool IsDraftOnlyFieldChanged =>
            IsCompetitionCodeChanged
            || IsParticipationModeChanged;

        public bool IsEvaluationOrWeightChanged =>
            IsEvaluationModeChanged
            || IsOrganizerWeightChanged
            || IsLikeWeightChanged;

        public bool HasAnyChanged =>
            IsCompetitionCodeChanged
            || IsTitleChanged
            || IsSummaryChanged
            || IsDescriptionChanged
            || IsRulesTextChanged
            || IsSubmissionDriveUrlChanged
            || IsBannerIdChanged
            || IsOrganizerJudgeAssignmentsChanged
            || IsParticipationModeChanged
            || IsEvaluationModeChanged
            || IsFundingSourceChanged
            || IsTotalBudgetChanged
            || IsOrganizerWeightChanged
            || IsLikeWeightChanged
            || IsMinTeamMembersChanged
            || IsMaxTeamMembersChanged
            || HasAnyTimelineChanged
            || IsCriteriaChanged;
    }

    private sealed record NormalizedCompetitionRequest(
        string CompetitionCode,
        string Title,
        string? Summary,
        string? Description,
        string? RulesText,
        string SubmissionDriveUrl,
        Guid? BannerId,
        IReadOnlyCollection<Guid> OrganizerJudgeUserIds,
        string ParticipationModeCode,
        string EvaluationModeCode,
        string FundingSourceCode,
        decimal TotalBudgetVnd,
        decimal OrganizerWeightPct,
        decimal LikeWeightPct,
        byte? MinTeamMembers,
        byte? MaxTeamMembers,
        DateTime RegistrationOpenAt,
        DateTime RegistrationCloseAt,
        DateTime SubmissionOpenAt,
        DateTime SubmissionCloseAt,
        DateTime? VotingOpenAt,
        DateTime? VotingCloseAt,
        DateTime? ResultsPublishedAt,
        DateTime? AppealCloseAt);

    private sealed record NormalizedScoringCriterion(
        string CriterionCode,
        string CriterionName,
        string? Description,
        decimal MaxScore,
        decimal WeightPct,
        int SortOrder,
        bool IsActive);
}
