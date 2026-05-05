using System.Security.Claims;
using licos_be.DTOs;
using licos_be.Hubs;
using licos_be.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Controllers;

[ApiController]
[Route("api/competitions")]
[Authorize]
public sealed class CompetitionsController(
    ICompetitionService competitionService,
    ICompetitionStatusUpdateService competitionStatusUpdateService,
    IHubContext<NotificationHub> hubContext,
    ILogger<CompetitionsController> logger) : ControllerBase
{
    private const string RoleOrganizer = "ORGANIZER";
    private const string RoleMentor = "MENTOR";
    private const string RoleAdmin = "ADMIN";

    private readonly ICompetitionService _competitionService = competitionService;
    private readonly ICompetitionStatusUpdateService _competitionStatusUpdateService = competitionStatusUpdateService;
    private readonly IHubContext<NotificationHub> _hubContext = hubContext;
    private readonly ILogger<CompetitionsController> _logger = logger;

    [HttpGet]
    [Authorize(Roles = RoleOrganizer + "," + RoleMentor)]
    public async Task<ActionResult<IReadOnlyCollection<CompetitionResponse>>> ListAsync(
        [FromQuery] string? status,
        [FromQuery] bool mine = false,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        var competitions = await _competitionService.ListAsync(currentUserId, status, mine, cancellationToken);
        return Ok(competitions);
    }

    [HttpGet("mentor-review-queue")]
    [Authorize(Roles = RoleMentor)]
    public async Task<ActionResult<IReadOnlyCollection<CompetitionResponse>>> GetMentorReviewQueueAsync(
        CancellationToken cancellationToken)
    {
        var queue = await _competitionService.GetMentorReviewQueueAsync(cancellationToken);
        return Ok(queue);
    }

    [HttpGet("mentor-monitor")]
    [Authorize(Roles = RoleMentor)]
    public async Task<ActionResult<IReadOnlyCollection<CompetitionResponse>>> GetMentorMonitorQueueAsync(
        CancellationToken cancellationToken)
    {
        var queue = await _competitionService.GetMentorMonitorQueueAsync(cancellationToken);
        return Ok(queue);
    }

    [HttpGet("organizer/dashboard")]
    [Authorize(Roles = RoleOrganizer)]
    public async Task<ActionResult<OrganizerDashboardResponse>> GetOrganizerDashboardAsync(
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        var dashboard = await _competitionService.GetOrganizerDashboardAsync(currentUserId, cancellationToken);
        return Ok(dashboard);
    }

    [HttpGet("organizer-judge-candidates")]
    [Authorize(Roles = RoleOrganizer + "," + RoleAdmin)]
    public async Task<ActionResult<IReadOnlyCollection<OrganizerJudgeCandidateResponse>>> GetOrganizerJudgeCandidatesAsync(
        CancellationToken cancellationToken)
    {
        var candidates = await _competitionService.GetOrganizerJudgeCandidatesAsync(cancellationToken);
        return Ok(candidates);
    }

    [HttpGet("{competitionId:guid}/participants")]
    [Authorize(Roles = RoleOrganizer + "," + RoleAdmin)]
    public async Task<ActionResult<IReadOnlyCollection<CompetitionParticipantSummaryResponse>>> GetParticipantsAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        try
        {
            var participants = await _competitionService.GetParticipantsAsync(competitionId, cancellationToken);
            return Ok(participants);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
    }

    [HttpPost("{competitionId:guid}/participants/{participantId:guid}/remove")]
    [Authorize(Roles = RoleOrganizer + "," + RoleAdmin)]
    public async Task<ActionResult<CompetitionParticipantRemoveResponse>> RemoveParticipantAsync(
        Guid competitionId,
        Guid participantId,
        [FromBody] CompetitionParticipantRemoveRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        try
        {
            var result = await _competitionService.RemoveParticipantAsync(
                competitionId,
                participantId,
                currentUserId,
                request,
                cancellationToken);

            return Ok(result);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Không thể xóa người tham gia.");
        }
    }

    [HttpPost("{competitionId:guid}/teams/{teamId:guid}/suspend")]
    [Authorize(Roles = RoleOrganizer + "," + RoleAdmin)]
    public async Task<ActionResult<CompetitionTeamActionResponse>> SuspendTeamAsync(
        Guid competitionId,
        Guid teamId,
        [FromBody] CompetitionTeamActionRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        try
        {
            var result = await _competitionService.SuspendTeamAsync(
                competitionId,
                teamId,
                currentUserId,
                request,
                cancellationToken);

            return Ok(result);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Không thể tạm hoãn đội thi.");
        }
    }

    [HttpPost("{competitionId:guid}/teams/{teamId:guid}/remove")]
    [Authorize(Roles = RoleOrganizer + "," + RoleAdmin)]
    public async Task<ActionResult<CompetitionTeamActionResponse>> RemoveTeamAsync(
        Guid competitionId,
        Guid teamId,
        [FromBody] CompetitionTeamActionRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        try
        {
            var result = await _competitionService.RemoveTeamAsync(
                competitionId,
                teamId,
                currentUserId,
                request,
                cancellationToken);

            return Ok(result);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Không thể xóa đội thi.");
        }
    }

    [HttpGet("{competitionId:guid}", Name = "GetCompetitionById")]
    [Authorize(Roles = RoleOrganizer + "," + RoleMentor)]
    public async Task<ActionResult<CompetitionResponse>> GetByIdAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        try
        {
            var competition = await _competitionService.GetByIdAsync(competitionId, cancellationToken);
            return Ok(competition);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
    }

    [HttpGet("{competitionId:guid}/mentor-monitor")]
    [Authorize(Roles = RoleMentor)]
    public async Task<ActionResult<MentorMonitorDetailResponse>> GetMentorMonitorDetailAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        try
        {
            var detail = await _competitionService.GetMentorMonitorDetailAsync(competitionId, cancellationToken);
            return Ok(detail);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
    }

    [HttpGet("{competitionId:guid}/mentor-closed-report")]
    [Authorize(Roles = RoleMentor)]
    public async Task<ActionResult<MentorClosedCompetitionReportResponse>> GetMentorClosedReportAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        try
        {
            var report = await _competitionService.GetMentorClosedReportAsync(competitionId, cancellationToken);
            return Ok(report);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
    }

    [HttpGet("auth/list")]
    public async Task<ActionResult<AuthCompetitionGroupedListResponse>> GetAuthCompetitionListAsync(
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var currentUserId = TryGetCurrentUserId(out var parsedUserId)
            ? parsedUserId
            : (Guid?)null;

        var response = await _competitionService.GetAuthCompetitionListAsync(
            status,
            currentUserId,
            cancellationToken);
        return Ok(response);
    }

    [HttpGet("{competitionId:guid}/auth/detail")]
    public async Task<ActionResult<AuthCompetitionDetailResponse>> GetAuthCompetitionDetailAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        var currentUserId = TryGetCurrentUserId(out var parsedUserId) ? parsedUserId : (Guid?)null;

        try
        {
            var response = await _competitionService.GetAuthCompetitionDetailAsync(competitionId, currentUserId, cancellationToken);
            return Ok(response);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
    }

    [HttpGet("{competitionId:guid}/scoring-criteria")]
    [Authorize(Roles = RoleOrganizer + "," + RoleMentor)]
    public async Task<ActionResult<IReadOnlyCollection<ScoringCriterionResponse>>> GetScoringCriteriaAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        try
        {
            var criteria = await _competitionService.GetScoringCriteriaAsync(competitionId, cancellationToken);
            return Ok(criteria);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
    }

    [HttpPut("{competitionId:guid}/scoring-criteria")]
    [Authorize(Roles = RoleOrganizer)]
    public async Task<ActionResult<IReadOnlyCollection<ScoringCriterionResponse>>> ReplaceScoringCriteriaAsync(
        Guid competitionId,
        [FromBody] ScoringCriteriaReplaceRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        try
        {
            var payload = await _competitionService.ReplaceScoringCriteriaAsync(
                competitionId,
                currentUserId,
                request,
                cancellationToken);

            await BroadcastCompetitionConfigurationUpdatedAsync(competitionId, currentUserId, cancellationToken);
            return Ok(payload);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
        catch (DbUpdateConcurrencyException)
        {
            return await HandleDbConcurrencyExceptionAsync(
                competitionId,
                "Cuộc thi đã được người khác sửa đổi trong khi đang cập nhật tiêu chí chấm điểm.",
                cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Không thể cập nhật tiêu chí chấm điểm.");
        }
    }

    [HttpPost]
    [Authorize(Roles = RoleOrganizer)]
    public async Task<ActionResult<CompetitionResponse>> CreateDraftAsync(
        [FromBody] CompetitionUpsertRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        try
        {
            var competition = await _competitionService.CreateDraftAsync(currentUserId, request, cancellationToken);
            return CreatedAtRoute(
                "GetCompetitionById",
                new { competitionId = competition.CompetitionId },
                competition);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Không thể tạo bản thảo cuộc thi.");
        }
    }

    [HttpPut("{competitionId:guid}")]
    [Authorize(Roles = RoleOrganizer)]
    public async Task<ActionResult<CompetitionResponse>> UpdateCompetitionSettingsAsync(
        Guid competitionId,
        [FromBody] CompetitionUpsertRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        try
        {
            var competition = await _competitionService.UpdateCompetitionSettingsAsync(
                competitionId,
                currentUserId,
                request,
                cancellationToken);

            await BroadcastCompetitionConfigurationUpdatedAsync(competitionId, currentUserId, cancellationToken);
            return Ok(competition);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
        catch (DbUpdateConcurrencyException)
        {
            return await HandleDbConcurrencyExceptionAsync(
                competitionId,
                "Cuộc thi đã được người khác sửa đổi trong khi đang cập nhật cài đặt.",
                cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Không thể cập nhật cài đặt cuộc thi.");
        }
    }

    [HttpPut("{competitionId:guid}/configuration")]
    [Authorize(Roles = RoleOrganizer)]
    public async Task<ActionResult<CompetitionResponse>> UpdateCompetitionConfigurationAsync(
        Guid competitionId,
        [FromBody] CompetitionConfigurationUpdateRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        try
        {
            var competition = await _competitionService.UpdateCompetitionConfigurationAsync(
                competitionId,
                currentUserId,
                request,
                cancellationToken);

            await BroadcastCompetitionConfigurationUpdatedAsync(competitionId, currentUserId, cancellationToken);
            return Ok(competition);
        }
        catch (CompetitionConcurrencyException ex)
        {
            return Conflict(new CompetitionConcurrencyConflictResponse
            {
                Message = ex.Message,
                CurrentUpdatedAt = ex.CurrentUpdatedAt,
                CurrentVersionToken = ex.CurrentVersionToken
            });
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
        catch (DbUpdateConcurrencyException)
        {
            return await HandleDbConcurrencyExceptionAsync(
                competitionId,
                "Cuộc thi đã được người khác sửa đổi trong khi đang lưu cấu hình.",
                cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Không thể cập nhật cấu hình cuộc thi.");
        }
    }

    [HttpDelete("{competitionId:guid}")]
    [Authorize(Roles = RoleOrganizer)]
    public async Task<IActionResult> DeleteOrCancelAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        try
        {
            var result = await _competitionService.DeleteOrCancelAsync(competitionId, currentUserId, cancellationToken);
            if (result.IsDeleted)
            {
                return NoContent();
            }

            return Ok(result.Competition);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Không thể hủy cuộc thi.");
        }
    }

    [HttpPost("{competitionId:guid}/submit-mentor-review")]
    [Authorize(Roles = RoleOrganizer)]
    public async Task<ActionResult<CompetitionResponse>> SubmitMentorReviewAsync(
        Guid competitionId,
        [FromBody] CompetitionWorkflowActionRequest? request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        try
        {
            var competition = await _competitionService.SubmitMentorReviewAsync(
                competitionId,
                currentUserId,
                request?.Note,
                cancellationToken);

            return Ok(competition);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Không thể gửi cuộc thi để xét duyệt.");
        }
    }

    [HttpPost("{competitionId:guid}/mentor-approve")]
    [Authorize(Roles = RoleMentor)]
    public async Task<ActionResult<CompetitionResponse>> MentorApproveAsync(
        Guid competitionId,
        [FromBody] CompetitionWorkflowActionRequest? request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        try
        {
            var competition = await _competitionService.MentorApproveAsync(
                competitionId,
                currentUserId,
                request?.Note,
                cancellationToken);

            return Ok(competition);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Không thể phê duyệt cuộc thi.");
        }
    }

    [HttpPost("{competitionId:guid}/mentor-reject")]
    [Authorize(Roles = RoleMentor)]
    public async Task<ActionResult<CompetitionResponse>> MentorRejectAsync(
        Guid competitionId,
        [FromBody] CompetitionMentorRejectRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        try
        {
            var competition = await _competitionService.MentorRejectAsync(
                competitionId,
                currentUserId,
                request.Reason,
                cancellationToken);

            return Ok(competition);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Không thể từ chối cuộc thi.");
        }
    }

    [HttpPost("{competitionId:guid}/mentor-suspend")]
    [Authorize(Roles = RoleMentor)]
    public async Task<ActionResult<CompetitionResponse>> MentorSuspendAsync(
        Guid competitionId,
        [FromBody] CompetitionWorkflowActionRequest? request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        try
        {
            var competition = await _competitionService.MentorSuspendAsync(
                competitionId,
                currentUserId,
                request?.Note,
                cancellationToken);

            await BroadcastCompetitionStatusChangedAsync(
                competitionId: competition.CompetitionId,
                previousStatusCode: competition.PreviousStatusCode ?? string.Empty,
                newStatusCode: competition.StatusCode,
                ruleCode: "MANUAL_MENTOR_SUSPEND",
                cancellationToken: cancellationToken);

            return Ok(competition);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Không thể tạm hoãn cuộc thi.");
        }
    }

    [HttpPost("{competitionId:guid}/mentor-continue")]
    [Authorize(Roles = RoleMentor)]
    public async Task<ActionResult<CompetitionResponse>> MentorContinueAsync(
        Guid competitionId,
        [FromBody] CompetitionWorkflowActionRequest? request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        try
        {
            var competition = await _competitionService.MentorContinueAsync(
                competitionId,
                currentUserId,
                request?.Note,
                cancellationToken);

            await BroadcastCompetitionStatusChangedAsync(
                competitionId: competition.CompetitionId,
                previousStatusCode: "PAUSED",
                newStatusCode: competition.StatusCode,
                ruleCode: "MANUAL_MENTOR_CONTINUE",
                cancellationToken: cancellationToken);

            return Ok(competition);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Không thể tiếp tục cuộc thi.");
        }
    }

    [HttpPost("{competitionId:guid}/force-close-appeals-proceed")]
    [Authorize(Roles = RoleOrganizer)]
    public async Task<ActionResult<CompetitionForceCloseAppealsProceedResponse>> ForceCloseAppealsAndProceedAsync(
        Guid competitionId,
        [FromBody] CompetitionForceCloseAppealsProceedRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        try
        {
            var closeResult = await _competitionService.ForceCloseAppealsForProceedAsync(
                competitionId,
                currentUserId,
                request,
                cancellationToken);

            var updateSummary = await _competitionStatusUpdateService.UpdateCompetitionStatusesAsync(
                cancellationToken,
                competitionId);
            var detail = updateSummary.Details.FirstOrDefault(x => x.CompetitionId == competitionId);
            var latestCompetition = await _competitionService.GetByIdAsync(competitionId, cancellationToken);

            return Ok(new CompetitionForceCloseAppealsProceedResponse
            {
                CompetitionId = competitionId,
                PreviousStatus = closeResult.PreviousStatus,
                CurrentStatus = latestCompetition.StatusCode,
                ForceClosedAppealCount = closeResult.ForceClosedAppealCount,
                TransitionApplied = detail?.Transitioned ?? false,
                RuleCode = detail?.RuleCode,
                WarningCode = detail?.WarningCode,
                WarningMessage = detail?.WarningMessage,
                OccurredAtUtc = DateTime.UtcNow
            });
        }
        catch (CompetitionServiceException ex) when (ex.StatusCode == StatusCodes.Status403Forbidden)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Không thể force close appeals và chuyển tiếp trạng thái cuộc thi.");
        }
    }

    [HttpPost("internal/status-update-cycle")]
    [Authorize(Roles = RoleAdmin + "," + RoleMentor)]
    public async Task<ActionResult<CompetitionStatusUpdateSummary>> TriggerStatusUpdateCycleAsync(
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        try
        {
            var summary = await _competitionStatusUpdateService.UpdateCompetitionStatusesAsync(cancellationToken);
            _logger.LogInformation(
                "Manual competition status update cycle triggered by user {UserId}. Evaluated={EvaluatedCount}, Transitioned={TransitionedCount}, Warnings={WarningCount}, EvaluatedAtUtc={EvaluatedAtUtc:O}",
                currentUserId,
                summary.EvaluatedCount,
                summary.TransitionedCount,
                summary.WarningCount,
                summary.EvaluatedAtUtc);

            return Ok(summary);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Manual competition status update cycle failed. TriggeredBy={UserId}", currentUserId);
            return Problem(
                title: "Chu kỳ cập nhật trạng thái thủ công thất bại.",
                detail: ex.GetBaseException().Message,
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    private ActionResult HandleServiceException(CompetitionServiceException ex)
    {
        return ex.StatusCode switch
        {
            StatusCodes.Status400BadRequest => BadRequest(ex.Message),
            StatusCodes.Status403Forbidden => Forbid(),
            StatusCodes.Status404NotFound => NotFound(),
            StatusCodes.Status409Conflict => Conflict(ex.Message),
            _ => StatusCode(ex.StatusCode, ex.Message)
        };
    }

    private ActionResult HandleDbUpdateException(DbUpdateException ex, string title)
    {
        var sqlException = ex.GetBaseException() as SqlException;
        if (sqlException is not null)
        {
            if (sqlException.Number is 2601 or 2627)
            {
                if (sqlException.Message.Contains("UQ_ScoringCriteria_CompetitionCode", StringComparison.OrdinalIgnoreCase))
                {
                    return Conflict("Mã tiêu chí (CriterionCode) phải là duy nhất trong cuộc thi.");
                }

                return Conflict("Mã cuộc thi (CompetitionCode) đã tồn tại.");
            }

            if (sqlException.Number is >= 50010 and <= 50099)
            {
                if (sqlException.Number is 50019
                    or 50020
                    or 50021
                    or 50022
                    or 50023
                    or 50024
                    or 50025
                    or 50026
                    or 50029
                    or 50030
                    or 50031
                    or 50034
                    or 50035)
                {
                    return Conflict(sqlException.Message);
                }

                return BadRequest(sqlException.Message);
            }

            if (sqlException.Message.Contains("CK_Competitions", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(sqlException.Message);
            }

            if (sqlException.Message.Contains("CK_ScoringCriteria", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(sqlException.Message);
            }
        }

        _logger.LogError(ex, "{Title}", title);
        return Problem(
            title: title,
            detail: ex.GetBaseException().Message,
            statusCode: StatusCodes.Status500InternalServerError);
    }

    private async Task<ActionResult> HandleDbConcurrencyExceptionAsync(
        Guid competitionId,
        string message,
        CancellationToken cancellationToken)
    {
        _logger.LogWarning("DbUpdateConcurrencyException on CompetitionId={CompetitionId}. Message={Message}", competitionId, message);
        try
        {
            var current = await _competitionService.GetByIdAsync(competitionId, cancellationToken);
            return Conflict(new CompetitionConcurrencyConflictResponse
            {
                Message = message,
                CurrentUpdatedAt = current.UpdatedAt,
                CurrentVersionToken = current.VersionToken
            });
        }
        catch (CompetitionServiceException ex) when (ex.StatusCode == StatusCodes.Status404NotFound)
        {
            return Conflict(new CompetitionConcurrencyConflictResponse
            {
                Message = message
            });
        }
    }

    private async Task BroadcastCompetitionConfigurationUpdatedAsync(
        Guid competitionId,
        Guid updatedByUserId,
        CancellationToken cancellationToken)
    {
        try
        {
            await _hubContext.Clients.Group(NotificationHub.GetCompetitionGroupName(competitionId)).SendAsync(
                "competition-config-updated",
                new
                {
                    CompetitionId = competitionId,
                    UpdatedByUserId = updatedByUserId,
                    OccurredAtUtc = DateTime.UtcNow
                },
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to push competition configuration update event. CompetitionId={CompetitionId}, UpdatedBy={UpdatedByUserId}",
                competitionId,
                updatedByUserId);
        }
    }

    private async Task BroadcastCompetitionStatusChangedAsync(
        Guid competitionId,
        string previousStatusCode,
        string newStatusCode,
        string ruleCode,
        CancellationToken cancellationToken)
    {
        try
        {
            await _hubContext.Clients.All.SendAsync(
                "CompetitionStatusChanged",
                new
                {
                    CompetitionId = competitionId,
                    PreviousStatusCode = previousStatusCode,
                    NewStatusCode = newStatusCode,
                    RuleCode = ruleCode,
                    OccurredAtUtc = DateTime.UtcNow
                },
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to push competition status changed event. CompetitionId={CompetitionId}, PreviousStatus={PreviousStatus}, NewStatus={NewStatus}",
                competitionId,
                previousStatusCode,
                newStatusCode);
        }
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return Guid.TryParse(userIdClaim, out userId);
    }
}
