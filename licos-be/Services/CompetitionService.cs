using System.Text.Json;
using licos_be.Constants;
using licos_be.DTOs;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Services;

public sealed class CompetitionService(
    ICompetitionRepository competitionRepository,
    IParticipantRepository participantRepository,
    INotificationService notificationService,
    ILogger<CompetitionService> logger,
    ITeamService teamService,
    IMediaService mediaService) : ICompetitionService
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
    private const string StatusAwarded = "AWARDED";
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
    private const string MentorReviewExpiredMessage =
        "Yêu cầu mentor duyệt đã hết hạn do quá thời điểm mở đăng ký. Organizer cần cập nhật timeline và gửi yêu cầu duyệt lại.";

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

    private const string AppealStatusProcessed = "PROCESSED";
    private const string AppealStatusRejected = "REJECTED";
    private const string AppealStatusClosed = "CLOSED";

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
    private readonly IParticipantRepository _participantRepository = participantRepository;
    private readonly INotificationService _notificationService = notificationService;
    private readonly ILogger<CompetitionService> _logger = logger;
    private readonly ITeamService _teamService = teamService;
    private readonly IMediaService _mediaService = mediaService;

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
                "Chỉ các cuộc thi đang diễn ra mới có thể được giám sát.");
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

    public async Task<MentorClosedCompetitionReportResponse> GetMentorClosedReportAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        var competition = await _competitionRepository.GetCompetitionAsync(competitionId, cancellationToken);
        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        if (!string.Equals(competition.StatusCode, StatusClosed, StringComparison.OrdinalIgnoreCase))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Chỉ cuộc thi đã đóng (CLOSED) mới có thể xem báo cáo tổng kết cho mentor.");
        }

        var prizesTask = _competitionRepository.GetMentorClosedReportPrizesAsync(
            competitionId,
            cancellationToken);
        var awardEvidencesTask = _competitionRepository.GetMentorClosedReportAwardEvidencesAsync(
            competitionId,
            cancellationToken);

        await Task.WhenAll(prizesTask, awardEvidencesTask);

        var prizes = prizesTask.Result;
        var awardEvidences = awardEvidencesTask.Result;
        var actualUsedBudgetVnd = awardEvidences
            .Where(x => x.IsAwarded)
            .Sum(x => x.CalculatedAwardValueVnd);

        return new MentorClosedCompetitionReportResponse
        {
            GeneratedAtUtc = DateTime.UtcNow,
            Competition = new MentorClosedCompetitionHeaderResponse
            {
                CompetitionId = competition.CompetitionId,
                CompetitionCode = competition.CompetitionCode,
                Title = competition.Title,
                StatusCode = competition.StatusCode,
                ClosedAt = competition.ClosedAt
            },
            ApprovedBudgetVnd = competition.TotalBudgetVnd,
            ActualUsedBudgetVnd = actualUsedBudgetVnd,
            Prizes = prizes,
            AwardEvidences = awardEvidences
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
                IsCreator = competition.IsCreator,
                IsAssignedJudge = competition.IsAssignedJudge,
                CreatedAt = competition.CreatedAt,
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
            .ThenBy(competition => competition.CreatedAt)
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
                "Mã loại loại bỏ phải là WITHDRAWN (Rút lui) hoặc DISQUALIFIED (Bị loại).");
        }

        var reason = NullIfWhiteSpace(request?.Reason);
        if (reason is null)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "Lý do là bắt buộc.");
        }

        if (reason.Length > 1000)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "Lý do không được vượt quá 1000 ký tự.");
        }

        var competition = await _competitionRepository.GetCompetitionAsync(competitionId, cancellationToken);
        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        if (IsParticipantTeamActionLockedStatus(competition.StatusCode, competition.PreviousStatusCode))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Không thể loại bỏ người tham gia vì cuộc thi đã ở giai đoạn AWARDING trở đi.");
        }

        var participant = await _competitionRepository.GetParticipantByIdAsync(
            competitionId,
            participantId,
            cancellationToken);
        if (participant is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound, "Không tìm thấy người tham gia.");
        }

        var previousStatus = NormalizeParticipantStatusCode(participant.RegistrationStatusCode);
        if (!string.Equals(previousStatus, ParticipantRegistered, StringComparison.OrdinalIgnoreCase))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Người tham gia đã rút lui hoặc đã bị loại.");
        }

        var now = DateTime.UtcNow;
        var teamMemberDeactivated = false;
        var captainReassigned = false;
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
                    "Người tham gia có nhiều tư cách thành viên nhóm đang hoạt động. Hãy giải quyết sự nhất quán dữ liệu trước khi loại bỏ.");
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
                            "ReplacementCaptainUserId là bắt buộc khi loại bỏ đội trưởng nhóm đang hoạt động.");
                    }

                    if (request.ReplacementCaptainUserId.Value == participant.UserId)
                    {
                        throw new CompetitionServiceException(
                            StatusCodes.Status400BadRequest,
                            "Đội trưởng thay thế phải là người dùng khác.");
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
                            "Đội trưởng thay thế phải là thành viên đang hoạt động của cùng một nhóm.");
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
                            "Đội trưởng thay thế phải có trạng thái người tham gia đang hoạt động.");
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
            // TEAM mode: remove-participant deactivates membership only.
            // Team-level submission status updates are handled by explicit team actions.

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
                    CaptainReassigned = captainReassigned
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
            var notificationMessage = $"Tư cách tham gia của bạn trong cuộc thi {competition.CompetitionCode} - {competition.Title} đã được đánh dấu là {removalType}.";
            await _notificationService.NotifyAsync(
                participant.UserId,
                NotificationTypes.ParticipantRemoved,
                new Dictionary<string, string>
                {
                    ["CompetitionName"] = competition.Title,
                    ["CompetitionCode"] = competition.CompetitionCode,
                    ["RemovalType"] = removalType,
                    ["Reason"] = reason,
                    ["title"] = "Tư cách tham gia đã bị loại bỏ",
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
                TeamStatusCode = null,
                IsActiveTeamMember = false,
                IsTeamLeader = false
            }),
            PreviousParticipantStatusCode = previousStatus,
            NewParticipantStatusCode = removalType,
            TeamMemberDeactivated = teamMemberDeactivated,
            CaptainReassigned = captainReassigned,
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
        Guid? currentUserId,
        CancellationToken cancellationToken)
    {
        var normalizedStatus = NullIfWhiteSpace(status)?.ToUpperInvariant();
        var nowUtc = DateTime.UtcNow;
        var competitions = await _competitionRepository.GetAuthSummariesAsync(
            normalizedStatus,
            currentUserId,
            cancellationToken);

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
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var orderedOngoing = ongoing
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var orderedEnded = ended
            .OrderByDescending(x => x.CreatedAt)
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

        if (string.Equals(competition.ParticipationModeCode, ParticipationIndividual, StringComparison.OrdinalIgnoreCase))
        {
            competition.ApprovedCount = await _participantRepository.CountApprovedParticipantsAsync(competitionId);
            competition.RegisteredCount = await _participantRepository.CountTotalRegisteredParticipantsAsync(competitionId);
        }

        var isResultsPublished = IsResultsVisibleForAuthUser(competition.StatusCode);
        var prizes = await _competitionRepository.GetPrizesAsync(competitionId, cancellationToken);
        var mediaItems = await _competitionRepository.GetMediaAsync(competitionId, cancellationToken);
        var filteredGallery = mediaItems
            .Where(m => m.Type == MediaTypes.GalleryImage || m.Type == MediaTypes.GalleryVideo || m.Type == "image" || m.Type == "video")
            .ToList();
        IReadOnlyCollection<CompetitionResultItemResponse> ranking = null;
        try
        {
            ranking = isResultsPublished
                ? await _competitionRepository.GetRankingAsync(competitionId, cancellationToken)
                : [];
        }catch(Exception ex)
        {
            string a = ex.Message;
        }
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
                "Cấu hình cuộc thi bị khóa khi trạng thái là ĐÓNG hoặc HỦY.");
        }

        var effectiveStatus = GetEffectiveStatusCode(competition.StatusCode, competition.PreviousStatusCode);
        if (!IsSupportedEffectiveStatus(effectiveStatus))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                $"Cấu hình cuộc thi bị khóa khi trạng thái hiệu dụng là {effectiveStatus}.");
        }

        if (IsSubmissionOpenOrLater(effectiveStatus))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "Tiêu chí chấm điểm chỉ có thể được chỉnh sửa trước khi trạng thái hiệu dụng đạt SUBMISSION_OPEN.");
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
                    "Người tạo cuộc thi phải là người dùng đang hoạt động với vai trò TỔ CHỨC.");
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
            MaxTeams = normalized.MaxTeams,
            RegistrationOpenAt = normalized.RegistrationOpenAt,
            RegistrationCloseAt = normalized.RegistrationCloseAt,
            SubmissionOpenAt = normalized.SubmissionOpenAt,
            SubmissionCloseAt = normalized.SubmissionCloseAt,
            ExpectedResultsPublishedAt = normalized.ExpectedResultsPublishedAt,
            AppealReceptionDays = normalized.AppealReceptionDays,
            VotingOpenAt = normalized.VotingOpenAt,
            VotingCloseAt = normalized.VotingCloseAt,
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
                "Cấu hình cuộc thi bị khóa khi trạng thái là ĐÓNG hoặc HỦY.");
        }

        await ValidateBannerPolicyForCreateOrUpdateAsync(
            competitionId,
            normalized.BannerId,
            StatusCodes.Status409Conflict,
            cancellationToken);

        var organizerJudgeAssignmentsForPersistence = NormalizeOrganizerJudgeAssignmentsForEvaluationMode(
            normalized.EvaluationModeCode,
            normalized.OrganizerJudgeUserIds);

        await ValidateOrganizerJudgeAssignmentsAsync(
            normalized.EvaluationModeCode,
            organizerJudgeAssignmentsForPersistence,
            cancellationToken);

        await EnsureTeamSizeRulesCanBeUpdatedAsync(
            competition,
            normalized,
            cancellationToken);

        var isOrganizerJudgeAssignmentsChanged = RequiresOrganizerJudgeAssignments(normalized.EvaluationModeCode)
            && !HaveSameOrganizerJudgeAssignments(
                competition.CompetitionOrganizerJudges,
                organizerJudgeAssignmentsForPersistence);

        var committedPrizeMonetaryTotal = await _competitionRepository.GetCommittedPrizeMonetaryTotalAsync(
            competitionId,
            cancellationToken);
        var policyViolation = GetConfigurationEditPolicyViolation(
            competition,
            normalized,
            isCriteriaChanged: false,
            isOrganizerJudgeAssignmentsChanged,
            committedPrizeMonetaryTotal);
        if (policyViolation is not null)
        {
            throw new CompetitionServiceException(
                policyViolation.StatusCode,
                policyViolation.Message);
        }

        if (!TryValidateVotingTimelineAgainstExistingResults(
                normalized.ExpectedResultsPublishedAt,
                normalized.VotingCloseAt,
                out var votingTimelineError))
        {
            throw new CompetitionServiceException(StatusCodes.Status400BadRequest, votingTimelineError);
        }

        var settingsAuditDetails = BuildSettingsUpdateAuditDetails(
            competition,
            normalized,
            isCriteriaChanged: false,
            isOrganizerJudgeAssignmentsChanged,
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
        competition.MaxTeams = normalized.MaxTeams;
        competition.RegistrationOpenAt = normalized.RegistrationOpenAt;
        competition.RegistrationCloseAt = normalized.RegistrationCloseAt;
        competition.SubmissionOpenAt = normalized.SubmissionOpenAt;
        competition.SubmissionCloseAt = normalized.SubmissionCloseAt;
        competition.ExpectedResultsPublishedAt = normalized.ExpectedResultsPublishedAt;
        competition.AppealReceptionDays = normalized.AppealReceptionDays;
        competition.VotingOpenAt = normalized.VotingOpenAt;
        competition.VotingCloseAt = normalized.VotingCloseAt;
        competition.UpdatedByUserId = currentUserId;
        competition.UpdatedAt = DateTime.UtcNow;

        await SyncOrganizerJudgeAssignmentsAsync(
            competitionId,
            currentUserId,
            organizerJudgeAssignmentsForPersistence,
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
            throw new CompetitionServiceException(StatusCodes.Status400BadRequest, "Cài đặt là bắt buộc.");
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
                "ExpectedVersionToken là bắt buộc và phải là mã base64 hợp lệ.");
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

        var organizerJudgeAssignmentsForPersistence = NormalizeOrganizerJudgeAssignmentsForEvaluationMode(
            normalized.EvaluationModeCode,
            normalized.OrganizerJudgeUserIds);

        await ValidateOrganizerJudgeAssignmentsAsync(
            normalized.EvaluationModeCode,
            organizerJudgeAssignmentsForPersistence,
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
        var isOrganizerJudgeAssignmentsChanged = RequiresOrganizerJudgeAssignments(normalized.EvaluationModeCode)
            && !HaveSameOrganizerJudgeAssignments(
                competition.CompetitionOrganizerJudges,
                organizerJudgeAssignmentsForPersistence);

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
                normalized.ExpectedResultsPublishedAt,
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
            competition.MaxTeams = normalized.MaxTeams;
            competition.RegistrationOpenAt = normalized.RegistrationOpenAt;
            competition.RegistrationCloseAt = normalized.RegistrationCloseAt;
            competition.SubmissionOpenAt = normalized.SubmissionOpenAt;
            competition.SubmissionCloseAt = normalized.SubmissionCloseAt;
            competition.ExpectedResultsPublishedAt = normalized.ExpectedResultsPublishedAt;
            competition.AppealReceptionDays = normalized.AppealReceptionDays;
            competition.VotingOpenAt = normalized.VotingOpenAt;
            competition.VotingCloseAt = normalized.VotingCloseAt;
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
                organizerJudgeAssignmentsForPersistence,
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
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw await BuildLatestConcurrencyExceptionAsync(competitionId, cancellationToken);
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
            var organizerJudgeAssignments = competition.CompetitionOrganizerJudges.ToList();
            if (organizerJudgeAssignments.Count > 0)
            {
                _competitionRepository.RemoveOrganizerJudgeAssignments(organizerJudgeAssignments);
            }

            _competitionRepository.AddAuditLog(BuildAuditLog(
                actorUserId: currentUserId,
                actionCode: "COMPETITION_DRAFT_DELETED",
                entityId: competition.CompetitionId,
                competitionId: null,
                details: new { competition.StatusCode }));

            var mediaIds = await _competitionRepository.GetCompetitionMediaIdsAsync(competition.CompetitionId, cancellationToken);
            if (mediaIds.Any())
            {
                await _mediaService.DeleteCompetitionMediaBatchAsync(mediaIds);
            }

            var scoringCriteria = await _competitionRepository.GetScoringCriteriaEntitiesAsync(competition.CompetitionId, cancellationToken);
            if (scoringCriteria.Any())
            {
                _competitionRepository.RemoveScoringCriteria(scoringCriteria);
            }

            var auditLogs = await _competitionRepository.GetAuditLogEntitiesAsync(competition.CompetitionId, cancellationToken);
            if (auditLogs.Any())
            {
                _competitionRepository.RemoveAuditLogs(auditLogs);
            }

            _competitionRepository.RemoveCompetition(competition);
            await _competitionRepository.SaveChangesAsync(cancellationToken);
            return (true, null);
        }

        if (IsTerminalStatus(competition.StatusCode))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Các cuộc thi đã đóng hoặc bị hủy không thể hủy bỏ.");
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
                "Chỉ các cuộc thi ở trạng thái DRAFT mới có thể được gửi để cố vấn xem xét.");
        }

        if (!competition.BannerId.HasValue)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "BannerId là bắt buộc trước khi yêu cầu cố vấn xem xét.");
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
                    "Cần ít nhất một tiêu chí chấm điểm đang hoạt động trước khi yêu cầu cố vấn xem xét.");
            }

            var activeWeightTotal = activeCriteria.Sum();
            if (Math.Abs(activeWeightTotal - 100m) > 0.001m)
            {
                throw new CompetitionServiceException(
                    StatusCodes.Status400BadRequest,
                    "Tổng trọng số của các tiêu chí chấm điểm đang hoạt động phải bằng đúng 100 trước khi yêu cầu cố vấn xem xét.");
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
                "Chỉ các cuộc thi đang chờ cố vấn xem xét mới có thể được phê duyệt.");
        }

        if (!IsMentorReviewableStatus(competition.StatusCode))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Hành động xem xét của cố vấn không còn hợp lệ cho trạng thái cuộc thi hiện tại.");
        }

        var now = DateTime.UtcNow;
        if (IsExpiredLabMentorReviewRequest(competition, now))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                MentorReviewExpiredMessage);
        }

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
            throw new CompetitionServiceException(StatusCodes.Status400BadRequest, "Lý do từ chối là bắt buộc.");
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
                "Chỉ các cuộc thi đang chờ cố vấn xem xét mới có thể bị từ chối.");
        }

        if (!IsMentorReviewableStatus(competition.StatusCode))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Hành động xem xét của cố vấn không còn hợp lệ cho trạng thái cuộc thi hiện tại.");
        }

        var now = DateTime.UtcNow;
        if (IsExpiredLabMentorReviewRequest(competition, now))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                MentorReviewExpiredMessage);
        }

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
                "Cuộc thi đã bị tạm dừng.");
        }

        if (!MentorMonitorStatuses.Contains(currentStatus, StringComparer.OrdinalIgnoreCase))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Chỉ các cuộc thi đang diễn ra mới có thể bị tạm dừng.");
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
                "Chỉ các cuộc thi đang tạm dừng mới có thể được tiếp tục.");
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
                "Cuộc thi đang tạm dừng không thể tiếp tục vì trạng thái trước đó bị thiếu hoặc không hợp lệ.");
        }

        var resumedStatus = previousStatus!;
        var normalizedNote = NullIfWhiteSpace(note);
        var now = DateTime.UtcNow;
        var pausedAtSnapshot = competition.PausedAt;
        var pauseDuration = TimeSpan.Zero;
        var shiftedTimelineFields = new List<string>();
        var timelineShiftApplied = false;

        if (pausedAtSnapshot.HasValue)
        {
            var pausedAtUtc = EnsureUtc(pausedAtSnapshot.Value);
            if (now > pausedAtUtc)
            {
                pauseDuration = now - pausedAtUtc;
                timelineShiftApplied = ShiftPlanningTimelineAfterPause(
                    competition,
                    pausedAtUtc,
                    pauseDuration,
                    shiftedTimelineFields);
            }
        }
        else
        {
            _logger.LogWarning(
                "Paused competition {CompetitionId} has null PausedAt. Continue will resume without timeline shift.",
                competition.CompetitionId);
        }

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
                PauseStartedAt = pausedAtSnapshot,
                PauseDurationSeconds = (long)Math.Floor(pauseDuration.TotalSeconds),
                TimelineShiftApplied = timelineShiftApplied,
                ShiftedTimelineFields = shiftedTimelineFields,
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

    public async Task<CompetitionForceCloseAppealsResult> ForceCloseAppealsForProceedAsync(
        Guid competitionId,
        Guid currentUserId,
        CompetitionForceCloseAppealsProceedRequest request,
        CancellationToken cancellationToken)
    {
        var reason = NullIfWhiteSpace(request.Reason);
        if (reason is null)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "Lý do force close appeals là bắt buộc.");
        }

        if (reason.Length > 1000)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "Lý do force close appeals không được vượt quá 1000 ký tự.");
        }

        var competition = await _competitionRepository.GetCompetitionAsync(competitionId, cancellationToken);
        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        if (competition.CreatedByUserId != currentUserId)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status403Forbidden,
                "Chỉ organizer tạo cuộc thi mới được phép force close appeals.");
        }

        if (!string.Equals(competition.StatusCode, StatusAppealOpen, StringComparison.OrdinalIgnoreCase))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Chỉ có thể force close appeals khi cuộc thi đang ở trạng thái APPEAL_OPEN.");
        }

        if (!competition.AppealCloseAt.HasValue)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Không thể force close appeals vì cuộc thi chưa có mốc AppealCloseAt.");
        }

        var now = DateTime.UtcNow;
        var appealCloseAtUtc = EnsureUtc(competition.AppealCloseAt.Value);
        if (now < appealCloseAtUtc)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Chỉ được force close appeals khi đã qua thời điểm AppealCloseAt.");
        }

        var unresolvedAppeals = await _competitionRepository.GetUnresolvedAppealCasesAsync(
            competitionId,
            cancellationToken);
        if (unresolvedAppeals.Count == 0)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Không còn appeal chưa xử lý để force close.");
        }

        var summaryReason = $"Force-close bởi organizer sau hạn appeal: {reason}";
        var appealEvents = new List<AppealEvent>(unresolvedAppeals.Count);
        foreach (var appeal in unresolvedAppeals)
        {
            appeal.StatusCode = AppealStatusRejected;
            appeal.ResolutionSummary = summaryReason;
            appeal.ResolvedAt = now;
            appeal.ClosedAt = now;
            appeal.UpdatedAt = now;

            appealEvents.Add(new AppealEvent
            {
                AppealEventId = Guid.NewGuid(),
                AppealCaseId = appeal.AppealCaseId,
                EventTypeCode = AppealStatusRejected,
                EventByUserId = currentUserId,
                EventAt = now,
                EventNote = summaryReason,
                OldValue = appeal.OfficialScore?.FinalScore.ToString(),
                NewValue = appeal.OfficialScore?.FinalScore.ToString()
            });
        }

        _competitionRepository.AddAppealEvents(appealEvents);
        _competitionRepository.AddAuditLog(BuildAuditLog(
            actorUserId: currentUserId,
            actionCode: "COMPETITION_APPEALS_FORCE_CLOSED",
            entityId: competitionId,
            competitionId: competitionId,
            details: new
            {
                Reason = reason,
                ForceClosedAppealCount = unresolvedAppeals.Count,
                AppealCaseIds = unresolvedAppeals.Select(x => x.AppealCaseId).Take(50).ToList(),
                RemainingIdsTruncated = unresolvedAppeals.Count > 50
            }));

        await _competitionRepository.SaveChangesAsync(cancellationToken);

        var notifiedRequesterIds = unresolvedAppeals
            .Select(x => x.RequesterUserId)
            .Where(x => x != Guid.Empty)
            .Distinct()
            .ToList();
        foreach (var requesterUserId in notifiedRequesterIds)
        {
            try
            {
                await _notificationService.NotifyAsync(
                    requesterUserId,
                    NotificationTypes.SystemAlert,
                    new Dictionary<string, string>
                    {
                        ["title"] = "Khiếu nại đã được đóng cưỡng bức",
                        ["message"] = $"Khiếu nại của bạn tại cuộc thi {competition.CompetitionCode} - {competition.Title} đã được organizer đóng cưỡng bức sau hạn với lý do: {reason}",
                        ["CompetitionName"] = competition.Title
                    });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Failed to send force-close appeal notification. CompetitionId={CompetitionId}, RequesterUserId={RequesterUserId}",
                    competitionId,
                    requesterUserId);
            }
        }

        return new CompetitionForceCloseAppealsResult
        {
            CompetitionId = competitionId,
            PreviousStatus = competition.StatusCode,
            ForceClosedAppealCount = unresolvedAppeals.Count
        };
    }

    private static bool ShiftPlanningTimelineAfterPause(
        Competition competition,
        DateTime pausedAtUtc,
        TimeSpan pauseDuration,
        ICollection<string> shiftedFieldNames)
    {
        if (pauseDuration <= TimeSpan.Zero)
        {
            return false;
        }

        var anyShifted = false;
        anyShifted |= TryShiftDateTimeFieldAfterPause(
            "RegistrationOpenAt",
            competition.RegistrationOpenAt,
            pausedAtUtc,
            pauseDuration,
            shiftedFieldNames,
            out var shiftedRegistrationOpenAt);
        competition.RegistrationOpenAt = shiftedRegistrationOpenAt;

        anyShifted |= TryShiftDateTimeFieldAfterPause(
            "RegistrationCloseAt",
            competition.RegistrationCloseAt,
            pausedAtUtc,
            pauseDuration,
            shiftedFieldNames,
            out var shiftedRegistrationCloseAt);
        competition.RegistrationCloseAt = shiftedRegistrationCloseAt;

        anyShifted |= TryShiftDateTimeFieldAfterPause(
            "SubmissionOpenAt",
            competition.SubmissionOpenAt,
            pausedAtUtc,
            pauseDuration,
            shiftedFieldNames,
            out var shiftedSubmissionOpenAt);
        competition.SubmissionOpenAt = shiftedSubmissionOpenAt;

        anyShifted |= TryShiftDateTimeFieldAfterPause(
            "SubmissionCloseAt",
            competition.SubmissionCloseAt,
            pausedAtUtc,
            pauseDuration,
            shiftedFieldNames,
            out var shiftedSubmissionCloseAt);
        competition.SubmissionCloseAt = shiftedSubmissionCloseAt;

        anyShifted |= TryShiftDateTimeFieldAfterPause(
            "ExpectedResultsPublishedAt",
            competition.ExpectedResultsPublishedAt,
            pausedAtUtc,
            pauseDuration,
            shiftedFieldNames,
            out var shiftedExpectedResultsPublishedAt);
        competition.ExpectedResultsPublishedAt = shiftedExpectedResultsPublishedAt;

        anyShifted |= TryShiftNullableDateTimeFieldAfterPause(
            "VotingOpenAt",
            competition.VotingOpenAt,
            pausedAtUtc,
            pauseDuration,
            shiftedFieldNames,
            out var shiftedVotingOpenAt);
        competition.VotingOpenAt = shiftedVotingOpenAt;

        anyShifted |= TryShiftNullableDateTimeFieldAfterPause(
            "VotingCloseAt",
            competition.VotingCloseAt,
            pausedAtUtc,
            pauseDuration,
            shiftedFieldNames,
            out var shiftedVotingCloseAt);
        competition.VotingCloseAt = shiftedVotingCloseAt;

        return anyShifted;
    }

    private static bool TryShiftDateTimeFieldAfterPause(
        string fieldName,
        DateTime currentValue,
        DateTime pausedAtUtc,
        TimeSpan pauseDuration,
        ICollection<string> shiftedFieldNames,
        out DateTime shiftedValue)
    {
        if (currentValue <= pausedAtUtc)
        {
            shiftedValue = currentValue;
            return false;
        }

        shiftedValue = currentValue.Add(pauseDuration);
        shiftedFieldNames.Add(fieldName);
        return true;
    }

    private static bool TryShiftNullableDateTimeFieldAfterPause(
        string fieldName,
        DateTime? currentValue,
        DateTime pausedAtUtc,
        TimeSpan pauseDuration,
        ICollection<string> shiftedFieldNames,
        out DateTime? shiftedValue)
    {
        if (!currentValue.HasValue || currentValue.Value <= pausedAtUtc)
        {
            shiftedValue = currentValue;
            return false;
        }

        shiftedValue = currentValue.Value.Add(pauseDuration);
        shiftedFieldNames.Add(fieldName);
        return true;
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
            validationError = "Mã cuộc thi là bắt buộc.";
            return false;
        }
        if (competitionCode.Length > 40)
        {
            validationError = "Mã cuộc thi phải có tối đa 40 ký tự.";
            return false;
        }

        if (title is null)
        {
            validationError = "Tiêu đề là bắt buộc.";
            return false;
        }
        if (title.Length > 200)
        {
            validationError = "Tiêu đề phải có tối đa 200 ký tự.";
            return false;
        }

        var summary = NullIfWhiteSpace(request.Summary);
        if (summary is not null && summary.Length > 1000)
        {
            validationError = "Tóm tắt phải có tối đa 1000 ký tự.";
            return false;
        }

        var submissionDriveUrl = NullIfWhiteSpace(request.SubmissionDriveUrl);
        if (submissionDriveUrl is null)
        {
            validationError = "URL Drive nộp bài là bắt buộc.";
            return false;
        }

        if (submissionDriveUrl.Length > 1000)
        {
            validationError = "URL Drive nộp bài phải có tối đa 1000 ký tự.";
            return false;
        }

        if (!Uri.TryCreate(submissionDriveUrl, UriKind.Absolute, out var driveUri)
            || !string.Equals(driveUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            validationError = "URL Drive nộp bài phải là một URL HTTPS hợp lệ.";
            return false;
        }

        var organizerJudgeUserIds = (request.OrganizerJudgeUserIds ?? [])
            .Distinct()
            .ToList();

        if (organizerJudgeUserIds.Any(x => x == Guid.Empty))
        {
            validationError = "Danh sách ID giám khảo tổ chức chứa ID người dùng không hợp lệ.";
            return false;
        }

        if (participationModeCode is not ParticipationIndividual and not ParticipationTeam)
        {
            validationError = "Chế độ tham gia phải là INDIVIDUAL hoặc TEAM.";
            return false;
        }

        if (evaluationModeCode is not EvaluationOrganizerOnly and not EvaluationLikeOnly and not EvaluationWeighted)
        {
            validationError = "Chế độ đánh giá phải là ORGANIZER_ONLY, LIKE_ONLY, hoặc WEIGHTED.";
            return false;
        }

        if (!RequiresOrganizerJudgeAssignments(evaluationModeCode))
        {
            organizerJudgeUserIds = [];
        }

        if (fundingSourceCode is not FundingLab and not FundingSelfRaised)
        {
            validationError = "Nguồn tài trợ phải là LAB hoặc SELF_RAISED.";
            return false;
        }

        if (request.TotalBudgetVnd < 0m)
        {
            validationError = "Tổng ngân sách phải lớn hơn hoặc bằng 0.";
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
                    validationError = "Đối với chế độ WEIGHTED, trọng số của tổ chức và lượt thích phải > 0 và có tổng bằng 100.";
                    return false;
                }

                break;
        }

        byte? minTeamMembers = request.MinTeamMembers;
        byte? maxTeamMembers = request.MaxTeamMembers;
        int? maxTeams = request.MaxTeams;
        if (participationModeCode == ParticipationIndividual)
        {
            minTeamMembers = null;
            maxTeamMembers = null;
            maxTeams = null;
        }
        else
        {
            if (!minTeamMembers.HasValue || !maxTeamMembers.HasValue)
            {
                validationError = "Chế độ TEAM yêu cầu số lượng thành viên tối thiểu và tối đa.";
                return false;
            }

            if (minTeamMembers < 1 || maxTeamMembers < minTeamMembers)
            {
                validationError = "Chế độ TEAM yêu cầu số lượng thành viên tối thiểu >= 1 và tối đa >= tối thiểu.";
                return false;
            }

            if (maxTeams.HasValue && maxTeams.Value <= 0)
            {
                validationError = "Giới hạn số lượng đội tối đa phải là số dương.";
                return false;
            }
        }

        var registrationOpenAt = EnsureUtc(request.RegistrationOpenAt);
        var registrationCloseAt = EnsureUtc(request.RegistrationCloseAt);
        var submissionOpenAt = EnsureUtc(request.SubmissionOpenAt);
        var submissionCloseAt = EnsureUtc(request.SubmissionCloseAt);
        var votingOpenAt = request.VotingOpenAt.HasValue ? EnsureUtc(request.VotingOpenAt.Value) : (DateTime?)null;
        var votingCloseAt = request.VotingCloseAt.HasValue ? EnsureUtc(request.VotingCloseAt.Value) : (DateTime?)null;
        var expectedResultsPublishedAt = EnsureUtc(request.ExpectedResultsPublishedAt);
        var appealReceptionDays = request.AppealReceptionDays;

        if (request.ExpectedResultsPublishedAt == default)
        {
            validationError = "Thời gian dự kiến công bố kết quả là bắt buộc.";
            return false;
        }

        if (registrationOpenAt >= registrationCloseAt)
        {
            validationError = "Thời gian mở đăng ký phải sớm hơn thời gian đóng đăng ký.";
            return false;
        }

        if (submissionOpenAt >= submissionCloseAt)
        {
            validationError = "Thời gian mở nộp bài phải sớm hơn thời gian đóng nộp bài.";
            return false;
        }

        if (submissionOpenAt < registrationOpenAt)
        {
            validationError = "Thời gian mở nộp bài phải vào hoặc sau thời gian mở đăng ký.";
            return false;
        }

        if (votingOpenAt.HasValue != votingCloseAt.HasValue)
        {
            validationError = "Thời gian mở và đóng bình chọn phải được cung cấp cùng nhau hoặc cùng để trống.";
            return false;
        }

        if (votingOpenAt.HasValue && votingCloseAt.HasValue && votingOpenAt.Value > votingCloseAt.Value)
        {
            validationError = "Thời gian mở bình chọn phải sớm hơn hoặc bằng thời gian đóng bình chọn.";
            return false;
        }

        if (votingOpenAt.HasValue && votingOpenAt.Value < submissionCloseAt)
        {
            validationError = "Thời gian mở bình chọn phải vào hoặc sau thời gian đóng nộp bài.";
            return false;
        }

        if (!appealReceptionDays.HasValue)
        {
            validationError = "Số ngày tiếp nhận khiếu nại là bắt buộc.";
            return false;
        }

        if (appealReceptionDays.Value <= 0)
        {
            validationError = "Số ngày tiếp nhận khiếu nại phải là số dương.";
            return false;
        }

        if (expectedResultsPublishedAt < submissionCloseAt)
        {
            validationError = "Thời gian dự kiến công bố kết quả phải vào hoặc sau thời gian đóng nộp bài.";
            return false;
        }

        if (votingCloseAt.HasValue && votingCloseAt.Value > expectedResultsPublishedAt)
        {
            validationError = "Thời gian đóng bình chọn phải vào hoặc trước thời gian dự kiến công bố kết quả.";
            return false;
        }

        if (evaluationModeCode == EvaluationOrganizerOnly && (votingOpenAt.HasValue || votingCloseAt.HasValue))
        {
            validationError = "Thời gian bình chọn phải để trống khi chế độ đánh giá là ORGANIZER_ONLY.";
            return false;
        }

        if ((evaluationModeCode == EvaluationLikeOnly || evaluationModeCode == EvaluationWeighted)
            && (!votingOpenAt.HasValue || !votingCloseAt.HasValue))
        {
            validationError = "Thời gian bình chọn là bắt buộc khi chế độ đánh giá là LIKE_ONLY hoặc WEIGHTED.";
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
            MaxTeams: maxTeams,
            RegistrationOpenAt: registrationOpenAt,
            RegistrationCloseAt: registrationCloseAt,
            SubmissionOpenAt: submissionOpenAt,
            SubmissionCloseAt: submissionCloseAt,
            VotingOpenAt: votingOpenAt,
            VotingCloseAt: votingCloseAt,
            ExpectedResultsPublishedAt: expectedResultsPublishedAt,
            AppealReceptionDays: appealReceptionDays);

        return true;
    }

    private static bool TryValidateVotingTimelineAgainstExistingResults(
        DateTime expectedResultsPublishedAt,
        DateTime? votingCloseAt,
        out string? validationError)
    {
        validationError = null;
        if (votingCloseAt.HasValue && votingCloseAt.Value > expectedResultsPublishedAt)
        {
            validationError = "Thời gian đóng bình chọn phải vào hoặc trước thời gian dự kiến công bố kết quả.";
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
                $"{BannerPolicyViolationCode}: BannerId không tồn tại.");
        }

        if (competitionId.HasValue && media.CompetitionId != competitionId.Value)
        {
            throw new CompetitionServiceException(
                statusCodeForViolation,
                $"{BannerPolicyViolationCode}: BannerId phải tham chiếu đến phương tiện được tải lên cho cùng một cuộc thi.");
        }

        var mediaType = NullIfWhiteSpace(media.Type)?.ToUpperInvariant();
        if (mediaType is not MediaTypes.GalleryImage and not "IMAGE")
        {
            throw new CompetitionServiceException(
                statusCodeForViolation,
                $"{BannerPolicyViolationCode}: BannerId phải tham chiếu đến hình ảnh PNG/JPEG được tải lên từ quy trình phương tiện của cuộc thi.");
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
                $"{OrganizerJudgesRequiredForScoringCode}: Cần ít nhất một giám khảo tổ chức cho chế độ chấm điểm của tổ chức.");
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
                $"{OrganizerJudgeInvalidUserCode}: Một hoặc nhiều giám khảo tổ chức được chỉ định không hợp lệ hoặc không hoạt động.");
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

    private static IReadOnlyCollection<Guid> NormalizeOrganizerJudgeAssignmentsForEvaluationMode(
        string? evaluationModeCode,
        IReadOnlyCollection<Guid> organizerJudgeUserIds)
    {
        if (!RequiresOrganizerJudgeAssignments(evaluationModeCode))
        {
            return [];
        }

        return organizerJudgeUserIds
            .Distinct()
            .ToList();
    }

    private async Task EnsureTeamSizeRulesCanBeUpdatedAsync(
        Competition competition,
        NormalizedCompetitionRequest normalized,
        CancellationToken cancellationToken)
    {
        var isMinTeamMembersChanged = competition.MinTeamMembers != normalized.MinTeamMembers;
        var isMaxTeamMembersChanged = competition.MaxTeamMembers != normalized.MaxTeamMembers;
        var isMaxTeamsChanged = competition.MaxTeams != normalized.MaxTeams;
        if (!isMinTeamMembersChanged && !isMaxTeamMembersChanged && !isMaxTeamsChanged)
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
                $"{TeamSizeRuleLockedAfterSubmissionOpenCode}: MinTeamMembers, MaxTeamMembers và MaxTeams không thể thay đổi khi trạng thái hiệu dụng là {effectiveStatus}.");
        }

        var isTighteningMin = normalized.MinTeamMembers.HasValue
            && (!competition.MinTeamMembers.HasValue || normalized.MinTeamMembers.Value > competition.MinTeamMembers.Value);
        var isTighteningMax = normalized.MaxTeamMembers.HasValue
            && (!competition.MaxTeamMembers.HasValue || normalized.MaxTeamMembers.Value < competition.MaxTeamMembers.Value);
        var isTighteningMaxTeams = normalized.MaxTeams.HasValue
            && (!competition.MaxTeams.HasValue || normalized.MaxTeams.Value < competition.MaxTeams.Value);
        if (!isTighteningMin && !isTighteningMax && !isTighteningMaxTeams)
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
                $"{TeamSizeRuleTighteningConflictCode}: Yêu cầu thắt chặt số lượng thành viên tối thiểu/tối đa vi phạm quy định của {violatingTeamCount} nhóm tham gia. Không có thay đổi nào được áp dụng.");
        }

        if (isTighteningMaxTeams && normalized.MaxTeams.HasValue)
        {
            var activeTeamCount = await _competitionRepository.CountActiveTeamsAsync(
                competition.CompetitionId,
                cancellationToken);

            if (activeTeamCount > normalized.MaxTeams.Value)
            {
                throw new CompetitionServiceException(
                    StatusCodes.Status409Conflict,
                    $"{TeamSizeRuleTighteningConflictCode}: Yêu cầu giảm MaxTeams xuống {normalized.MaxTeams.Value} nhỏ hơn số lượng đội đang hoạt động ({activeTeamCount}). Không có thay đổi nào được áp dụng.");
            }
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
                $"Cấu hình cuộc thi bị khóa khi trạng thái hiệu dụng là {effectiveStatus}.");
        }

        if (IsTerminalStatus(competition.StatusCode))
        {
            if (changes.IsOnlyTextFieldChanged)
            {
                return new ConfigurationPolicyViolation(
                    StatusCodes.Status400BadRequest,
                    "Tiêu đề, Tóm tắt, Mô tả và Quy tắc chỉ có thể được chỉnh sửa khi cuộc thi ở trạng thái không kết thúc.");
            }

            return new ConfigurationPolicyViolation(
                StatusCodes.Status409Conflict,
                "Cấu hình cuộc thi bị khóa khi trạng thái là ĐÓNG hoặc HỦY.");
        }

        if (changes.HasAnyTimelineChanged)
        {
            if (IsTimelineFrozenStatus(effectiveStatus))
            {
                return new ConfigurationPolicyViolation(
                    StatusCodes.Status409Conflict,
                    "Các trường thời gian bị khóa đối với trạng thái hiệu dụng hiện tại.");
            }

            if (string.Equals(effectiveStatus, StatusRegistrationOpen, StringComparison.OrdinalIgnoreCase))
            {
                if (changes.IsRegistrationOpenChanged)
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "Chỉ có thể cập nhật thời gian đóng đăng ký, mở nộp bài, đóng nộp bài, mở bình chọn, đóng bình chọn, dự kiến công bố kết quả và số ngày tiếp nhận khiếu nại khi trạng thái hiệu dụng là REGISTRATION_OPEN.");
                }

                if (changes.IsRegistrationCloseChanged && normalized.RegistrationCloseAt < competition.RegistrationCloseAt)
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "Thời gian đóng đăng ký chỉ có thể được dời lại muộn hơn hoặc giữ nguyên khi trạng thái hiệu dụng là REGISTRATION_OPEN.");
                }

                if (changes.IsSubmissionOpenChanged && normalized.SubmissionOpenAt < competition.SubmissionOpenAt)
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "Thời gian mở nộp bài chỉ có thể được dời lại muộn hơn hoặc giữ nguyên khi trạng thái hiệu dụng là REGISTRATION_OPEN.");
                }

                if (changes.IsSubmissionCloseChanged && normalized.SubmissionCloseAt < competition.SubmissionCloseAt)
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "Thời gian đóng nộp bài chỉ có thể được dời lại muộn hơn hoặc giữ nguyên khi trạng thái hiệu dụng là REGISTRATION_OPEN.");
                }

                if (changes.IsVotingOpenChanged && !IsNullableDateMovedLaterOrEqual(competition.VotingOpenAt, normalized.VotingOpenAt))
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "Thời gian mở bình chọn chỉ có thể được dời lại muộn hơn hoặc giữ nguyên khi trạng thái hiệu dụng là REGISTRATION_OPEN.");
                }

                if (changes.IsVotingCloseChanged && !IsNullableDateMovedLaterOrEqual(competition.VotingCloseAt, normalized.VotingCloseAt))
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "Thời gian đóng bình chọn chỉ có thể được dời lại muộn hơn hoặc giữ nguyên khi trạng thái hiệu dụng là REGISTRATION_OPEN.");
                }

                if (changes.IsExpectedResultsPublishedChanged
                    && normalized.ExpectedResultsPublishedAt < competition.ExpectedResultsPublishedAt)
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "Thời gian dự kiến công bố kết quả chỉ có thể được dời lại muộn hơn hoặc giữ nguyên khi trạng thái hiệu dụng là REGISTRATION_OPEN.");
                }

                if (changes.IsAppealReceptionDaysChanged
                    && !IsNullableIntMovedLaterOrEqual(competition.AppealReceptionDays, normalized.AppealReceptionDays))
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "Số ngày tiếp nhận khiếu nại chỉ có thể tăng hoặc giữ nguyên khi trạng thái hiệu dụng là REGISTRATION_OPEN.");
                }
            }

            if (string.Equals(effectiveStatus, StatusSubmissionOpen, StringComparison.OrdinalIgnoreCase))
            {
                if (changes.IsRegistrationOpenChanged || changes.IsRegistrationCloseChanged || changes.IsSubmissionOpenChanged)
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "Chỉ có thể cập nhật thời gian đóng nộp bài, mở bình chọn, đóng bình chọn, dự kiến công bố kết quả và số ngày tiếp nhận khiếu nại khi trạng thái hiệu dụng là SUBMISSION_OPEN.");
                }

                if (changes.IsSubmissionCloseChanged && normalized.SubmissionCloseAt < competition.SubmissionCloseAt)
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "Thời gian đóng nộp bài chỉ có thể được dời lại muộn hơn hoặc giữ nguyên khi trạng thái hiệu dụng là SUBMISSION_OPEN.");
                }

                if (changes.IsVotingOpenChanged && !IsNullableDateMovedLaterOrEqual(competition.VotingOpenAt, normalized.VotingOpenAt))
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "Thời gian mở bình chọn chỉ có thể được dời lại muộn hơn hoặc giữ nguyên khi trạng thái hiệu dụng là SUBMISSION_OPEN.");
                }

                if (changes.IsVotingCloseChanged && !IsNullableDateMovedLaterOrEqual(competition.VotingCloseAt, normalized.VotingCloseAt))
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "Thời gian đóng bình chọn chỉ có thể được dời lại muộn hơn hoặc giữ nguyên khi trạng thái hiệu dụng là SUBMISSION_OPEN.");
                }

                if (changes.IsExpectedResultsPublishedChanged
                    && normalized.ExpectedResultsPublishedAt < competition.ExpectedResultsPublishedAt)
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "Thời gian dự kiến công bố kết quả chỉ có thể được dời lại muộn hơn hoặc giữ nguyên khi trạng thái hiệu dụng là SUBMISSION_OPEN.");
                }

                if (changes.IsAppealReceptionDaysChanged
                    && !IsNullableIntMovedLaterOrEqual(competition.AppealReceptionDays, normalized.AppealReceptionDays))
                {
                    return new ConfigurationPolicyViolation(
                        StatusCodes.Status409Conflict,
                        "Số ngày tiếp nhận khiếu nại chỉ có thể tăng hoặc giữ nguyên khi trạng thái hiệu dụng là SUBMISSION_OPEN.");
                }
            }
        }

        if (changes.IsDraftOnlyFieldChanged
            && !string.Equals(effectiveStatus, StatusDraft, StringComparison.OrdinalIgnoreCase))
        {
            return new ConfigurationPolicyViolation(
                StatusCodes.Status409Conflict,
                "Mã cuộc thi và chế độ tham gia chỉ có thể được chỉnh sửa khi trạng thái hiệu dụng là DRAFT.");
        }

        if (changes.IsSubmissionDriveUrlChanged
            && !string.Equals(effectiveStatus, StatusDraft, StringComparison.OrdinalIgnoreCase))
        {
            return new ConfigurationPolicyViolation(
                StatusCodes.Status409Conflict,
                $"{SubmissionDriveUrlLockedAfterDraftCode}: URL Drive nộp bài chỉ có thể được chỉnh sửa khi trạng thái hiệu dụng là DRAFT.");
        }

        if (changes.IsOrganizerJudgeAssignmentsChanged
            && !string.Equals(effectiveStatus, StatusDraft, StringComparison.OrdinalIgnoreCase))
        {
            return new ConfigurationPolicyViolation(
                StatusCodes.Status409Conflict,
                $"{OrganizerJudgeAssignmentLockedAfterDraftCode}: Chỉ định giám khảo tổ chức chỉ có thể được chỉnh sửa khi trạng thái hiệu dụng là DRAFT.");
        }

        if (changes.IsBannerIdChanged
            && !string.Equals(effectiveStatus, StatusDraft, StringComparison.OrdinalIgnoreCase))
        {
            return new ConfigurationPolicyViolation(
                StatusCodes.Status409Conflict,
                $"{BannerLockedAfterDraftCode}: BannerId chỉ có thể được chỉnh sửa khi trạng thái hiệu dụng là DRAFT.");
        }

        if (changes.IsEvaluationOrWeightChanged && IsSubmissionOpenOrLater(effectiveStatus))
        {
            return new ConfigurationPolicyViolation(
                StatusCodes.Status409Conflict,
                "Chế độ đánh giá và trọng số bị khóa từ trạng thái SUBMISSION_OPEN trở đi.");
        }

        if (changes.IsCriteriaChanged && IsSubmissionOpenOrLater(effectiveStatus))
        {
            return new ConfigurationPolicyViolation(
                StatusCodes.Status409Conflict,
                "Tiêu chí chấm điểm chỉ có thể được chỉnh sửa trước khi trạng thái hiệu dụng đạt SUBMISSION_OPEN.");
        }

        if (changes.IsFundingSourceChanged && HasFirstMentorReviewRequestRecorded(competition))
        {
            return new ConfigurationPolicyViolation(
                StatusCodes.Status409Conflict,
                "Nguồn tài trợ không thể thay đổi sau khi yêu cầu xem xét của cố vấn đầu tiên đã được ghi nhận.");
        }

        if (changes.IsTotalBudgetChanged
            && normalized.TotalBudgetVnd < competition.TotalBudgetVnd
            && normalized.TotalBudgetVnd < committedPrizeMonetaryTotal)
        {
            return new ConfigurationPolicyViolation(
                StatusCodes.Status400BadRequest,
                "Tổng ngân sách không thể giảm xuống dưới tổng giá trị giải thưởng đã cam kết.");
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
            IsMaxTeamsChanged: competition.MaxTeams != normalized.MaxTeams,
            IsRegistrationOpenChanged: competition.RegistrationOpenAt != normalized.RegistrationOpenAt,
            IsRegistrationCloseChanged: competition.RegistrationCloseAt != normalized.RegistrationCloseAt,
            IsSubmissionOpenChanged: competition.SubmissionOpenAt != normalized.SubmissionOpenAt,
            IsSubmissionCloseChanged: competition.SubmissionCloseAt != normalized.SubmissionCloseAt,
            IsVotingOpenChanged: competition.VotingOpenAt != normalized.VotingOpenAt,
            IsVotingCloseChanged: competition.VotingCloseAt != normalized.VotingCloseAt,
            IsExpectedResultsPublishedChanged: competition.ExpectedResultsPublishedAt != normalized.ExpectedResultsPublishedAt,
            IsAppealReceptionDaysChanged: competition.AppealReceptionDays != normalized.AppealReceptionDays,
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
        if (changes.IsMaxTeamsChanged) codes.Add("MaxTeams");
        if (changes.IsRegistrationOpenChanged) codes.Add("RegistrationOpenAt");
        if (changes.IsRegistrationCloseChanged) codes.Add("RegistrationCloseAt");
        if (changes.IsSubmissionOpenChanged) codes.Add("SubmissionOpenAt");
        if (changes.IsSubmissionCloseChanged) codes.Add("SubmissionCloseAt");
        if (changes.IsVotingOpenChanged) codes.Add("VotingOpenAt");
        if (changes.IsVotingCloseChanged) codes.Add("VotingCloseAt");
        if (changes.IsExpectedResultsPublishedChanged) codes.Add("ExpectedResultsPublishedAt");
        if (changes.IsAppealReceptionDaysChanged) codes.Add("AppealReceptionDays");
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
               || string.Equals(effectiveStatus, StatusAwarded, StringComparison.OrdinalIgnoreCase)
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
               || string.Equals(effectiveStatus, StatusAwarded, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusClosed, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusCancelled, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsTeamSizeRuleLockedStatus(string effectiveStatus)
    {
        return string.Equals(effectiveStatus, StatusSubmissionOpen, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusJudging, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusResultsPublished, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusAppealOpen, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusAwarding, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusAwarded, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsSubmissionOpenOrLater(string effectiveStatus)
    {
        return string.Equals(effectiveStatus, StatusSubmissionOpen, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusJudging, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusResultsPublished, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusAppealOpen, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusAwarding, StringComparison.OrdinalIgnoreCase)
               || string.Equals(effectiveStatus, StatusAwarded, StringComparison.OrdinalIgnoreCase)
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

    private static bool IsNullableIntMovedLaterOrEqual(int? current, int? requested)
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
                validationError = $"Mã tiêu chí là bắt buộc tại mục {index}.";
                return false;
            }
            if (criterionCode.Length > 40)
            {
                validationError = $"Mã tiêu chí phải có tối đa 40 ký tự tại mục {index}.";
                return false;
            }
            if (!duplicateCodeGuard.Add(criterionCode))
            {
                validationError = $"Mã tiêu chí '{criterionCode}' bị trùng lặp.";
                return false;
            }

            if (criterionName is null)
            {
                validationError = $"Tên tiêu chí là bắt buộc tại mục {index}.";
                return false;
            }
            if (criterionName.Length > 200)
            {
                validationError = $"Tên tiêu chí phải có tối đa 200 ký tự tại mục {index}.";
                return false;
            }

            if (description is not null && description.Length > 1000)
            {
                validationError = $"Mô tả phải có tối đa 1000 ký tự tại mục {index}.";
                return false;
            }

            if (item.MaxScore <= 0)
            {
                validationError = $"Điểm tối đa phải lớn hơn 0 tại mục {index}.";
                return false;
            }

            if (item.WeightPct <= 0 || item.WeightPct > 100)
            {
                validationError = $"Trọng số phải > 0 và <= 100 tại mục {index}.";
                return false;
            }

            if (sortOrder < 1)
            {
                validationError = $"Thứ tự sắp xếp phải lớn hơn hoặc bằng 1 tại mục {index}.";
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
                validationError = "Cần ít nhất một tiêu chí chấm điểm đang hoạt động cho chế độ đánh giá này.";
                return false;
            }

            var activeWeightTotal = activeCriteria.Sum(x => x.WeightPct);
            if (Math.Abs(activeWeightTotal - 100m) > 0.001m)
            {
                validationError = "Tổng trọng số của các tiêu chí chấm điểm đang hoạt động phải bằng đúng 100.";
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
            MaxTeams = competition.MaxTeams,
            RegistrationOpenAt = competition.RegistrationOpenAt,
            RegistrationCloseAt = competition.RegistrationCloseAt,
            SubmissionOpenAt = competition.SubmissionOpenAt,
            SubmissionCloseAt = competition.SubmissionCloseAt,
            ExpectedResultsPublishedAt = competition.ExpectedResultsPublishedAt,
            AppealReceptionDays = competition.AppealReceptionDays,
            VotingOpenAt = competition.VotingOpenAt,
            VotingCloseAt = competition.VotingCloseAt,
            ResultsPublishedAt = competition.ResultsPublishedAt,
            AppealCloseAt = competition.AppealCloseAt,
            ClosedAt = competition.ClosedAt,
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

    private static bool IsParticipantTeamActionLockedStatus(string? statusCode, string? previousStatusCode)
    {
        var effectiveStatus = GetEffectiveStatusCode(statusCode, previousStatusCode);
        return string.Equals(effectiveStatus, StatusAwarding, StringComparison.OrdinalIgnoreCase)
            || string.Equals(effectiveStatus, StatusAwarded, StringComparison.OrdinalIgnoreCase)
            || string.Equals(effectiveStatus, StatusClosed, StringComparison.OrdinalIgnoreCase)
            || string.Equals(effectiveStatus, StatusCancelled, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsMentorReviewableStatus(string? statusCode)
    {
        return MentorReviewableStatuses.Contains(statusCode ?? string.Empty, StringComparer.OrdinalIgnoreCase);
    }

    private static bool IsExpiredLabMentorReviewRequest(Competition competition, DateTime nowUtc)
    {
        if (!string.Equals(competition.StatusCode, StatusPendingMentorReview, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!string.Equals(competition.FundingSourceCode, FundingLab, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return nowUtc >= competition.RegistrationOpenAt;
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
               || string.Equals(statusCode, StatusAwarded, StringComparison.OrdinalIgnoreCase)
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
            message: "Cuộc thi đã được cập nhật bởi người dùng khác. Hãy làm mới để tải dữ liệu mới nhất.",
            currentUpdatedAt: competition.UpdatedAt,
            currentVersionToken: Convert.ToBase64String(competition.RowVersion));
    }

    private static CompetitionConcurrencyException BuildConcurrencyException(CompetitionResponse? competition)
    {
        return new CompetitionConcurrencyException(
            message: "Cuộc thi đã được cập nhật bởi người dùng khác. Hãy làm mới để tải dữ liệu mới nhất.",
            currentUpdatedAt: competition?.UpdatedAt,
            currentVersionToken: competition?.VersionToken);
    }

    private async Task<CompetitionConcurrencyException> BuildLatestConcurrencyExceptionAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        var current = await _competitionRepository.GetByIdAsync(competitionId, cancellationToken);
        return BuildConcurrencyException(current);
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

    private static bool IsResultsVisibleForAuthUser(string? statusCode)
    {
        return string.Equals(statusCode, StatusResultsPublished, StringComparison.OrdinalIgnoreCase)
               || string.Equals(statusCode, StatusAppealOpen, StringComparison.OrdinalIgnoreCase)
               || string.Equals(statusCode, StatusAwarding, StringComparison.OrdinalIgnoreCase)
               || string.Equals(statusCode, StatusAwarded, StringComparison.OrdinalIgnoreCase)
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
            TeamStatusCode = summary.TeamStatusCode,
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
                "Lý do là bắt buộc.");
        }

        if (reason.Length > 1000)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "Lý do phải có tối đa 1000 ký tự.");
        }

        var competition = await _competitionRepository.GetCompetitionAsync(competitionId, cancellationToken);
        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound);
        }

        if (IsParticipantTeamActionLockedStatus(competition.StatusCode, competition.PreviousStatusCode))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Không thể thực hiện hành động nhóm vì cuộc thi đã ở giai đoạn AWARDING trở đi.");
        }

        if (!string.Equals(competition.ParticipationModeCode, ParticipationTeam, StringComparison.OrdinalIgnoreCase))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Hành động nhóm chỉ được hỗ trợ khi chế độ tham gia là TEAM.");
        }

        var team = await _competitionRepository.GetTeamByIdAsync(
            competitionId,
            teamId,
            cancellationToken);
        if (team is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound, "Không tìm thấy thông tin đăng ký.");
        }

        if (team.Status == TeamStatusCode.Deleted)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Nhóm đã bị xóa.");
        }

        var activeTeamMembers = await _competitionRepository.GetActiveTeamMembersAsync(teamId, cancellationToken);
        if (activeTeamMembers.Count == 0)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Nhóm không có thành viên nào đang hoạt động.");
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
                "Nhóm không có người tham gia nào đang hoạt động để xử lý.");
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

            // If a participating team was removed/suspended, promote the next team from waitlist
            if (previousTeamStatus == TeamStatusCode.Participating && team.Status != TeamStatusCode.Participating)
            {
                await _teamService.PromoteNextWaitlistedTeamAsync(competitionId);
            }
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        try
        {
            var notificationMessage = string.Equals(actionCode, "SUSPEND", StringComparison.OrdinalIgnoreCase)
                ? $"Tài khoản tham gia của bạn trong cuộc thi {competition.CompetitionCode} - {competition.Title} đã bị tạm đình chỉ."
                : $"Tài khoản tham gia của bạn trong cuộc thi {competition.CompetitionCode} - {competition.Title} đã bị loại.";
            var notificationPayload = participantsToUpdate
                .Select(x => (
                    userId: x.UserId,
                    data: new Dictionary<string, string>
                    {
                        ["CompetitionName"] = competition.Title,
                        ["CompetitionCode"] = competition.CompetitionCode,
                        ["RemovalType"] = participantStatusApplied,
                        ["Reason"] = reason,
                        ["title"] = "Cập nhật tình trạng tham gia cuộc thi",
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

            var actionLabel = isSuspended ? "tạm đình chỉ" : "tiếp tục";
            var message = $"Cuộc thi {competition.CompetitionCode} - {competition.Title} đã bị {actionLabel}. Trạng thái {previousStatus} -> {newStatus}.";
            if (!string.IsNullOrWhiteSpace(note))
            {
                message += $" Ghi chú: {note}";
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
        bool IsMaxTeamsChanged,
        bool IsRegistrationOpenChanged,
        bool IsRegistrationCloseChanged,
        bool IsSubmissionOpenChanged,
        bool IsSubmissionCloseChanged,
        bool IsVotingOpenChanged,
        bool IsVotingCloseChanged,
        bool IsExpectedResultsPublishedChanged,
        bool IsAppealReceptionDaysChanged,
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
            && !IsMaxTeamsChanged
            && !HasAnyTimelineChanged
            && !IsCriteriaChanged;

        public bool HasAnyTimelineChanged =>
            IsRegistrationOpenChanged
            || IsRegistrationCloseChanged
            || IsSubmissionOpenChanged
            || IsSubmissionCloseChanged
            || IsVotingOpenChanged
            || IsVotingCloseChanged
            || IsExpectedResultsPublishedChanged
            || IsAppealReceptionDaysChanged;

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
            || IsMaxTeamsChanged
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
        int? MaxTeams,
        DateTime RegistrationOpenAt,
        DateTime RegistrationCloseAt,
        DateTime SubmissionOpenAt,
        DateTime SubmissionCloseAt,
        DateTime? VotingOpenAt,
        DateTime? VotingCloseAt,
        DateTime ExpectedResultsPublishedAt,
        int? AppealReceptionDays);

    private sealed record NormalizedScoringCriterion(
        string CriterionCode,
        string CriterionName,
        string? Description,
        decimal MaxScore,
        decimal WeightPct,
        int SortOrder,
        bool IsActive);
}
