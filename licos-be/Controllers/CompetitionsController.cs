using System.Security.Claims;
using System.Text.Json;
using System.Linq.Expressions;
using licos_be.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using licos_be.Constants;

namespace licos_be.Controllers;

[ApiController]
[Route("api/competitions")]
[Authorize]
public sealed class CompetitionsController(
    LicosDbContext dbContext,
    ILogger<CompetitionsController> logger) : ControllerBase
{
    private const string RoleOrganizer = "Organizer";
    private const string RoleMentor = "Mentor";

    private const string StatusDraft = "DRAFT";
    private const string StatusPendingMentorReview = "PENDING_MENTOR_REVIEW";
    private const string StatusRegistrationOpen = "REGISTRATION_OPEN";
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

    private readonly LicosDbContext _dbContext = dbContext;
    private readonly ILogger<CompetitionsController> _logger = logger;
    private static readonly Expression<Func<Competition, CompetitionResponse>> CompetitionResponseProjection = competition =>
        new CompetitionResponse
        {
            CompetitionId = competition.CompetitionId,
            CompetitionCode = competition.CompetitionCode,
            Title = competition.Title,
            Slug = competition.Slug,
            Summary = competition.Summary,
            Description = competition.Description,
            RulesText = competition.RulesText,
            StatusCode = competition.StatusCode,
            ParticipationModeCode = competition.ParticipationModeCode,
            EvaluationModeCode = competition.EvaluationModeCode,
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
            CreatedByUserId = competition.CreatedByUserId,
            UpdatedByUserId = competition.UpdatedByUserId,
            CreatedAt = competition.CreatedAt,
            UpdatedAt = competition.UpdatedAt
        };
    private static readonly Expression<Func<ScoringCriterion, ScoringCriterionResponse>> ScoringCriteriaProjection = criterion =>
        new ScoringCriterionResponse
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

        var query = _dbContext.Competitions
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim().ToUpperInvariant();
            query = query.Where(x => x.StatusCode == normalizedStatus);
        }

        if (mine)
        {
            query = query.Where(x => x.CreatedByUserId == currentUserId);
        }

        var competitions = await query
            .OrderByDescending(x => x.CreatedAt)
            .Select(CompetitionResponseProjection)
            .ToListAsync(cancellationToken);

        return Ok(competitions);
    }

    [HttpGet("{competitionId:guid}")]
    [Authorize(Roles = RoleOrganizer + "," + RoleMentor)]
    public async Task<ActionResult<CompetitionResponse>> GetByIdAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        var competition = await _dbContext.Competitions
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId)
            .Select(CompetitionResponseProjection)
            .SingleOrDefaultAsync(cancellationToken);

        if (competition is null)
        {
            return NotFound();
        }

        return Ok(competition);
    }

    [HttpGet("auth/list")]
    public async Task<ActionResult<AuthCompetitionGroupedListResponse>> GetAuthCompetitionListAsync(
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var normalizedStatus = NullIfWhiteSpace(status)?.ToUpperInvariant();
        var nowUtc = DateTime.UtcNow;

        var query = _dbContext.Competitions
            .AsNoTracking()
            .Where(x => x.StatusCode != StatusDraft && x.StatusCode != StatusPendingMentorReview);

        if (!string.IsNullOrWhiteSpace(normalizedStatus))
        {
            query = query.Where(x => x.StatusCode == normalizedStatus);
        }

        var competitions = await query
            .Select(x => new AuthCompetitionSummaryResponse
            {
                CompetitionId = x.CompetitionId,
                CompetitionCode = x.CompetitionCode,
                Title = x.Title,
                Slug = x.Slug,
                Summary = x.Summary,
                StatusCode = x.StatusCode,
                ParticipationModeCode = x.ParticipationModeCode,
                EvaluationModeCode = x.EvaluationModeCode,
                RegistrationOpenAt = x.RegistrationOpenAt,
                RegistrationCloseAt = x.RegistrationCloseAt,
                SubmissionOpenAt = x.SubmissionOpenAt,
                SubmissionCloseAt = x.SubmissionCloseAt,
                ResultsPublishedAt = x.ResultsPublishedAt,
                ClosedAt = x.ClosedAt
            })
            .ToListAsync(cancellationToken);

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

        upcoming = upcoming
            .OrderBy(x => x.RegistrationOpenAt)
            .ThenBy(x => x.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();

        ongoing = ongoing
            .OrderBy(x => x.RegistrationOpenAt)
            .ThenBy(x => x.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();

        ended = ended
            .OrderByDescending(x => x.ClosedAt ?? x.SubmissionCloseAt)
            .ThenBy(x => x.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return Ok(new AuthCompetitionGroupedListResponse
        {
            GeneratedAtUtc = nowUtc,
            Upcoming = upcoming,
            Ongoing = ongoing,
            Ended = ended
        });
    }

    [HttpGet("{competitionId:guid}/auth/detail")]
    public async Task<ActionResult<AuthCompetitionDetailResponse>> GetAuthCompetitionDetailAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        var competition = await _dbContext.Competitions
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId)
            .Select(x => new AuthCompetitionDetailResponse
            {
                CompetitionId = x.CompetitionId,
                CompetitionCode = x.CompetitionCode,
                Title = x.Title,
                Slug = x.Slug,
                Summary = x.Summary,
                Description = x.Description,
                RulesText = x.RulesText,
                StatusCode = x.StatusCode,
                ParticipationModeCode = x.ParticipationModeCode,
                EvaluationModeCode = x.EvaluationModeCode,
                OrganizerWeightPct = x.OrganizerWeightPct,
                LikeWeightPct = x.LikeWeightPct,
                MinTeamMembers = x.MinTeamMembers,
                MaxTeamMembers = x.MaxTeamMembers,
                RegistrationOpenAt = x.RegistrationOpenAt,
                RegistrationCloseAt = x.RegistrationCloseAt,
                SubmissionOpenAt = x.SubmissionOpenAt,
                SubmissionCloseAt = x.SubmissionCloseAt,
                VotingOpenAt = x.VotingOpenAt,
                VotingCloseAt = x.VotingCloseAt,
                ResultsPublishedAt = x.ResultsPublishedAt,
                AppealCloseAt = x.AppealCloseAt,
                ClosedAt = x.ClosedAt,
                BannerUrl = x.Banner != null ? x.Banner.Url : null
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (competition is null)
        {
            return NotFound();
        }

        if (!IsVisibleToAuthUser(competition.StatusCode))
        {
            return Forbid();
        }

        var nowUtc = DateTime.UtcNow;
        var isResultsPublished = IsResultsVisibleForAuthUser(competition.StatusCode, competition.ResultsPublishedAt, nowUtc);

        var prizes = await _dbContext.Prizes
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId)
            .OrderBy(x => x.RankFrom ?? int.MaxValue)
            .ThenBy(x => x.PrizeName)
            .Select(x => new CompetitionPrizeResponse
            {
                PrizeId = x.PrizeId,
                PrizeName = x.PrizeName,
                PrizeDescription = x.PrizeDescription,
                RankFrom = x.RankFrom,
                RankTo = x.RankTo,
                MonetaryValue = x.MonetaryValue,
                CertificateTemplateId = x.CertificateTemplateId,
                Rewards = x.Rewards.Select(r => new CompetitionPrizeRewardResponse
                {
                    PrizeRewardId = r.PrizeRewardId,
                    RewardName = r.RewardName,
                    Description = r.Description,
                    Quantity = r.Quantity,
                    ImageId = r.ImageId,
                    ImageUrl = r.Image != null ? r.Image.Url : null
                }).ToList()
            })
            .ToListAsync(cancellationToken);

        var mediaItems = await _dbContext.Media
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId && (
                x.Type == MediaTypes.GalleryImage || 
                x.Type == MediaTypes.GalleryVideo || 
                x.Type == "image" || 
                x.Type == "video")) // Include old types for backward compatibility
            .OrderByDescending(x => x.UploadedAt)
            .Select(x => new CompetitionMediaResponse
            {
                MediaId = x.MediaId,
                Type = x.Type,
                Url = x.Url,
                UploadedAt = x.UploadedAt
            })
            .ToListAsync(cancellationToken);

        var ranking = new List<CompetitionResultItemResponse>();
        if (isResultsPublished)
        {
            ranking = await _dbContext.VwSubmissionRankings
                .AsNoTracking()
                .Where(x => x.CompetitionId == competitionId)
                .OrderBy(x => x.CalculatedRank ?? long.MaxValue)
                .ThenByDescending(x => x.CalculatedFinalScore ?? x.StoredFinalScore)
                .ThenBy(x => x.SubmissionId)
                .Select(x => new CompetitionResultItemResponse
                {
                    SubmissionId = x.SubmissionId,
                    Rank = x.CalculatedRank,
                    OwnerDisplayName = x.OwnerDisplayName,
                    OwnerTypeCode = x.OwnerTypeCode,
                    FinalScore = x.CalculatedFinalScore ?? x.StoredFinalScore,
                    OrganizerNormalizedScore = x.StoredOrganizerNormalizedScore,
                    LikeCount = x.ActiveLikeCount ?? x.StoredLikeCount,
                    LatestSubmittedAt = x.LatestSubmittedAt
                })
                .ToListAsync(cancellationToken);
        }

        competition.Prizes = prizes;
        competition.Gallery = mediaItems;
        competition.IsResultsPublished = isResultsPublished;
        competition.Results = ranking;

        if (TryGetCurrentUserId(out var currentUserId))
        {
            var participant = await _dbContext.CompetitionParticipants
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.CompetitionId == competitionId && x.UserId == currentUserId, cancellationToken);

            if (participant != null)
            {
                competition.IsUserRegistered = true;
                competition.UserRegistrationStatus = participant.RegistrationStatusCode;
            }

            var teamInfo = await _dbContext.TeamMembers
                .AsNoTracking()
                .Where(x => x.UserId == currentUserId && x.Team.CompetitionId == competitionId && x.Team.Status != TeamStatusCode.Deleted)
                .Select(x => new { x.TeamId, x.Team.TeamName, x.Team.Status })
                .FirstOrDefaultAsync(cancellationToken);

            if (teamInfo != null)
            {
                competition.UserTeamId = teamInfo.TeamId;
                competition.UserTeamName = teamInfo.TeamName;
                competition.UserTeamStatus = teamInfo.Status;
            }

            var pendingInvites = await _dbContext.TeamInvites
                .AsNoTracking()
                .Where(x => x.ReceiverId == currentUserId && x.Team.CompetitionId == competitionId && x.State == 0) // 0: Pending
                .Select(x => new UserPendingInviteResponse
                {
                    InviteId = x.InviteId,
                    TeamId = x.TeamId,
                    TeamName = x.Team.TeamName,
                    InvitedAt = x.InvitedAt
                })
                .ToListAsync(cancellationToken);

            competition.UserPendingInvites = pendingInvites;
        }

        return Ok(competition);
    }

    [HttpGet("{competitionId:guid}/scoring-criteria")]
    [Authorize(Roles = RoleOrganizer + "," + RoleMentor)]
    public async Task<ActionResult<IReadOnlyCollection<ScoringCriterionResponse>>> GetScoringCriteriaAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        var exists = await _dbContext.Competitions
            .AsNoTracking()
            .AnyAsync(x => x.CompetitionId == competitionId, cancellationToken);
        if (!exists)
        {
            return NotFound();
        }

        var criteria = await _dbContext.ScoringCriteria
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.CriterionCode)
            .Select(ScoringCriteriaProjection)
            .ToListAsync(cancellationToken);

        return Ok(criteria);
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

        var competition = await _dbContext.Competitions
            .SingleOrDefaultAsync(x => x.CompetitionId == competitionId, cancellationToken);
        if (competition is null)
        {
            return NotFound();
        }

        if (IsTerminalStatus(competition.StatusCode))
        {
            return Conflict("Scoring criteria cannot be edited for CLOSED or CANCELLED competitions.");
        }

        if (!TryNormalizeScoringCriteria(
                request.Criteria,
                competition.EvaluationModeCode,
                out var normalizedCriteria,
                out var validationError))
        {
            return BadRequest(validationError);
        }

        var existingCriteria = await _dbContext.ScoringCriteria
            .Where(x => x.CompetitionId == competitionId)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            if (existingCriteria.Count > 0)
            {
                _dbContext.ScoringCriteria.RemoveRange(existingCriteria);
                await _dbContext.SaveChangesAsync(cancellationToken);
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
                _dbContext.ScoringCriteria.AddRange(newCriteria);
            }

            competition.UpdatedByUserId = currentUserId;
            competition.UpdatedAt = now;

            _dbContext.AuditLogs.Add(BuildAuditLog(
                actorUserId: currentUserId,
                actionCode: "COMPETITION_SCORING_CRITERIA_REPLACED",
                entityId: competition.CompetitionId,
                competitionId: competition.CompetitionId,
                details: new
                {
                    CriteriaCount = newCriteria.Count,
                    ActiveCriteriaCount = newCriteria.Count(x => x.IsActive)
                }));

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var payload = newCriteria
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.CriterionCode)
                .Select(x => new ScoringCriterionResponse
                {
                    CriterionId = x.CriterionId,
                    CompetitionId = x.CompetitionId,
                    CriterionCode = x.CriterionCode,
                    CriterionName = x.CriterionName,
                    Description = x.Description,
                    MaxScore = x.MaxScore,
                    WeightPct = x.WeightPct,
                    SortOrder = x.SortOrder,
                    IsActive = x.IsActive,
                    CreatedAt = x.CreatedAt
                })
                .ToList();

            return Ok(payload);
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            return HandleDbUpdateException(ex, "Unable to replace scoring criteria.");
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

        if (!TryNormalizeRequest(request, out var normalized, out var validationError))
        {
            return BadRequest(validationError);
        }

        var now = DateTime.UtcNow;
        var competition = new Competition
        {
            CompetitionId = Guid.NewGuid(),
            CompetitionCode = normalized.CompetitionCode,
            Title = normalized.Title,
            Slug = normalized.Slug,
            Summary = normalized.Summary,
            Description = normalized.Description,
            RulesText = normalized.RulesText,
            StatusCode = StatusDraft,
            PreviousStatusCode = null,
            ParticipationModeCode = normalized.ParticipationModeCode,
            EvaluationModeCode = normalized.EvaluationModeCode,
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
            ResultsPublishedAt = null,
            AppealCloseAt = null,
            AwardedAt = null,
            ClosedAt = null,
            ApprovedAt = null,
            ApprovedByUserId = null,
            CreatedByUserId = currentUserId,
            UpdatedByUserId = currentUserId,
            PausedAt = null,
            PausedByUserId = null,
            PauseReason = null,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.Competitions.Add(competition);
        _dbContext.AuditLogs.Add(BuildAuditLog(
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

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Unable to create competition draft.");
        }

        return CreatedAtAction(
            nameof(GetByIdAsync),
            new { competitionId = competition.CompetitionId },
            MapCompetition(competition));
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

        if (!TryNormalizeRequest(request, out var normalized, out var validationError))
        {
            return BadRequest(validationError);
        }

        var competition = await _dbContext.Competitions
            .SingleOrDefaultAsync(x => x.CompetitionId == competitionId, cancellationToken);
        if (competition is null)
        {
            return NotFound();
        }

        if (IsTerminalStatus(competition.StatusCode))
        {
            return Conflict("Closed or cancelled competitions cannot be updated.");
        }

        competition.CompetitionCode = normalized.CompetitionCode;
        competition.Title = normalized.Title;
        competition.Slug = normalized.Slug;
        competition.Summary = normalized.Summary;
        competition.Description = normalized.Description;
        competition.RulesText = normalized.RulesText;
        competition.ParticipationModeCode = normalized.ParticipationModeCode;
        competition.EvaluationModeCode = normalized.EvaluationModeCode;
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
        competition.UpdatedByUserId = currentUserId;
        competition.UpdatedAt = DateTime.UtcNow;

        _dbContext.AuditLogs.Add(BuildAuditLog(
            actorUserId: currentUserId,
            actionCode: "COMPETITION_SETTINGS_UPDATED",
            entityId: competition.CompetitionId,
            competitionId: competition.CompetitionId,
            details: new
            {
                competition.StatusCode,
                competition.ParticipationModeCode,
                competition.EvaluationModeCode
            }));

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Unable to update competition settings.");
        }

        return Ok(MapCompetition(competition));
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

        var competition = await _dbContext.Competitions
            .SingleOrDefaultAsync(x => x.CompetitionId == competitionId, cancellationToken);
        if (competition is null)
        {
            return NotFound();
        }

        if (string.Equals(competition.StatusCode, StatusDraft, StringComparison.OrdinalIgnoreCase))
        {
            _dbContext.AuditLogs.Add(BuildAuditLog(
                actorUserId: currentUserId,
                actionCode: "COMPETITION_DRAFT_DELETED",
                entityId: competition.CompetitionId,
                competitionId: null,
                details: new { competition.StatusCode }));

            _dbContext.Competitions.Remove(competition);

            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex)
            {
                return HandleDbUpdateException(ex, "Unable to delete competition draft.");
            }

            return NoContent();
        }

        if (IsTerminalStatus(competition.StatusCode))
        {
            return Conflict("Closed or cancelled competitions cannot be cancelled.");
        }

        var previousStatus = competition.StatusCode;
        var now = DateTime.UtcNow;
        competition.StatusCode = StatusCancelled;
        competition.PreviousStatusCode = null;
        competition.PausedAt = null;
        competition.PausedByUserId = null;
        competition.PauseReason = null;
        competition.UpdatedByUserId = currentUserId;
        competition.UpdatedAt = now;

        _dbContext.AuditLogs.Add(BuildAuditLog(
            actorUserId: currentUserId,
            actionCode: "COMPETITION_CANCELLED",
            entityId: competition.CompetitionId,
            competitionId: competition.CompetitionId,
            details: new
            {
                PreviousStatus = previousStatus,
                NewStatus = competition.StatusCode
            }));

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Unable to cancel competition.");
        }

        return Ok(MapCompetition(competition));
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

        var competition = await _dbContext.Competitions
            .SingleOrDefaultAsync(x => x.CompetitionId == competitionId, cancellationToken);
        if (competition is null)
        {
            return NotFound();
        }

        if (!string.Equals(competition.StatusCode, StatusDraft, StringComparison.OrdinalIgnoreCase))
        {
            return Conflict("Only DRAFT competitions can be submitted for mentor review.");
        }

        if (RequiresOrganizerScoringCriteria(competition.EvaluationModeCode))
        {
            var activeCriteria = await _dbContext.ScoringCriteria
                .AsNoTracking()
                .Where(x => x.CompetitionId == competitionId && x.IsActive)
                .Select(x => x.WeightPct)
                .ToListAsync(cancellationToken);

            if (activeCriteria.Count == 0)
            {
                return BadRequest("At least one active scoring criterion is required before requesting mentor review.");
            }

            var activeWeightTotal = activeCriteria.Sum();
            if (Math.Abs(activeWeightTotal - 100m) > 0.001m)
            {
                return BadRequest("Active scoring criteria weights must sum to exactly 100 before requesting mentor review.");
            }
        }

        competition.StatusCode = StatusPendingMentorReview;
        competition.PreviousStatusCode = null;
        competition.UpdatedByUserId = currentUserId;
        competition.UpdatedAt = DateTime.UtcNow;

        _dbContext.AuditLogs.Add(BuildAuditLog(
            actorUserId: currentUserId,
            actionCode: "COMPETITION_SUBMITTED_FOR_MENTOR_REVIEW",
            entityId: competition.CompetitionId,
            competitionId: competition.CompetitionId,
            details: new { Note = NullIfWhiteSpace(request?.Note) }));

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Unable to submit competition for mentor review.");
        }

        return Ok(MapCompetition(competition));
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

        var competition = await _dbContext.Competitions
            .SingleOrDefaultAsync(x => x.CompetitionId == competitionId, cancellationToken);
        if (competition is null)
        {
            return NotFound();
        }

        if (!string.Equals(competition.StatusCode, StatusPendingMentorReview, StringComparison.OrdinalIgnoreCase))
        {
            return Conflict("Only competitions in PENDING_MENTOR_REVIEW can be approved.");
        }

        var now = DateTime.UtcNow;
        competition.StatusCode = StatusRegistrationOpen;
        competition.PreviousStatusCode = null;
        competition.ApprovedAt = now;
        competition.ApprovedByUserId = currentUserId;
        competition.UpdatedByUserId = currentUserId;
        competition.UpdatedAt = now;
        competition.PausedAt = null;
        competition.PausedByUserId = null;
        competition.PauseReason = null;

        _dbContext.AuditLogs.Add(BuildAuditLog(
            actorUserId: currentUserId,
            actionCode: "COMPETITION_MENTOR_APPROVED",
            entityId: competition.CompetitionId,
            competitionId: competition.CompetitionId,
            details: new
            {
                NewStatus = competition.StatusCode,
                Note = NullIfWhiteSpace(request?.Note)
            }));

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Unable to approve competition.");
        }

        return Ok(MapCompetition(competition));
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

        var rejectionReason = NullIfWhiteSpace(request.Reason);
        if (rejectionReason is null)
        {
            return BadRequest("Rejection reason is required.");
        }

        var competition = await _dbContext.Competitions
            .SingleOrDefaultAsync(x => x.CompetitionId == competitionId, cancellationToken);
        if (competition is null)
        {
            return NotFound();
        }

        if (!string.Equals(competition.StatusCode, StatusPendingMentorReview, StringComparison.OrdinalIgnoreCase))
        {
            return Conflict("Only competitions in PENDING_MENTOR_REVIEW can be rejected.");
        }

        var now = DateTime.UtcNow;
        competition.StatusCode = StatusDraft;
        competition.PreviousStatusCode = null;
        competition.ApprovedAt = null;
        competition.ApprovedByUserId = null;
        competition.UpdatedByUserId = currentUserId;
        competition.UpdatedAt = now;

        _dbContext.AuditLogs.Add(BuildAuditLog(
            actorUserId: currentUserId,
            actionCode: "COMPETITION_MENTOR_REJECTED",
            entityId: competition.CompetitionId,
            competitionId: competition.CompetitionId,
            details: new
            {
                NewStatus = competition.StatusCode,
                Reason = rejectionReason
            }));

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Unable to reject competition.");
        }

        return Ok(MapCompetition(competition));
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
                    return Conflict("CriterionCode must be unique within the competition.");
                }

                return Conflict("CompetitionCode or Slug already exists.");
            }

            if (sqlException.Number is >= 50010 and <= 50099)
            {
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
        return Problem(title: title, detail: ex.GetBaseException().Message, statusCode: StatusCodes.Status500InternalServerError);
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
        var slug = NullIfWhiteSpace(request.Slug)?.ToLowerInvariant();
        var participationModeCode = NullIfWhiteSpace(request.ParticipationModeCode)?.ToUpperInvariant();
        var evaluationModeCode = NullIfWhiteSpace(request.EvaluationModeCode)?.ToUpperInvariant();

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

        if (slug is null)
        {
            validationError = "Slug is required.";
            return false;
        }
        if (slug.Length > 200)
        {
            validationError = "Slug must be 200 characters or fewer.";
            return false;
        }

        var summary = NullIfWhiteSpace(request.Summary);
        if (summary is not null && summary.Length > 1000)
        {
            validationError = "Summary must be 1000 characters or fewer.";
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

        normalized = new NormalizedCompetitionRequest(
            CompetitionCode: competitionCode,
            Title: title,
            Slug: slug,
            Summary: summary,
            Description: NullIfWhiteSpace(request.Description),
            RulesText: NullIfWhiteSpace(request.RulesText),
            ParticipationModeCode: participationModeCode,
            EvaluationModeCode: evaluationModeCode,
            OrganizerWeightPct: organizerWeightPct,
            LikeWeightPct: likeWeightPct,
            MinTeamMembers: minTeamMembers,
            MaxTeamMembers: maxTeamMembers,
            RegistrationOpenAt: registrationOpenAt,
            RegistrationCloseAt: registrationCloseAt,
            SubmissionOpenAt: submissionOpenAt,
            SubmissionCloseAt: submissionCloseAt,
            VotingOpenAt: votingOpenAt,
            VotingCloseAt: votingCloseAt);

        return true;
    }

    private static bool TryNormalizeScoringCriteria(
        IReadOnlyCollection<ScoringCriterionUpsertRequest>? criteria,
        string evaluationModeCode,
        out List<NormalizedScoringCriterion> normalizedCriteria,
        out string? validationError)
    {
        normalizedCriteria = [];
        validationError = null;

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

        var normalizedEvaluationMode = NullIfWhiteSpace(evaluationModeCode)?.ToUpperInvariant() ?? EvaluationOrganizerOnly;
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
            Slug = competition.Slug,
            Summary = competition.Summary,
            Description = competition.Description,
            RulesText = competition.RulesText,
            StatusCode = competition.StatusCode,
            ParticipationModeCode = competition.ParticipationModeCode,
            EvaluationModeCode = competition.EvaluationModeCode,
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
            CreatedByUserId = competition.CreatedByUserId,
            UpdatedByUserId = competition.UpdatedByUserId,
            CreatedAt = competition.CreatedAt,
            UpdatedAt = competition.UpdatedAt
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

    private static bool RequiresOrganizerScoringCriteria(string? evaluationModeCode)
    {
        return !string.Equals(evaluationModeCode, EvaluationLikeOnly, StringComparison.OrdinalIgnoreCase);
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

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return Guid.TryParse(userIdClaim, out userId);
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

    private sealed record NormalizedCompetitionRequest(
        string CompetitionCode,
        string Title,
        string Slug,
        string? Summary,
        string? Description,
        string? RulesText,
        string ParticipationModeCode,
        string EvaluationModeCode,
        decimal OrganizerWeightPct,
        decimal LikeWeightPct,
        byte? MinTeamMembers,
        byte? MaxTeamMembers,
        DateTime RegistrationOpenAt,
        DateTime RegistrationCloseAt,
        DateTime SubmissionOpenAt,
        DateTime SubmissionCloseAt,
        DateTime? VotingOpenAt,
        DateTime? VotingCloseAt);

    private sealed record NormalizedScoringCriterion(
        string CriterionCode,
        string CriterionName,
        string? Description,
        decimal MaxScore,
        decimal WeightPct,
        int SortOrder,
        bool IsActive);

    [HttpPost("{competitionId:guid}/test/advance-phase")]
    [AllowAnonymous]
    public async Task<ActionResult<CompetitionResponse>> AdvanceToNextPhaseAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        var competition = await _dbContext.Competitions
            .SingleOrDefaultAsync(x => x.CompetitionId == competitionId, cancellationToken);
        if (competition is null)
        {
            return NotFound();
        }

        var now = DateTime.UtcNow;
        var currentPhase = GetCurrentPhase(competition, now);
        var nextPhase = GetNextPhase(currentPhase);

        if (string.Equals(nextPhase, currentPhase, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { message = $"Competition is already in the final phase: {currentPhase}" });
        }

        ApplyCumulativePhaseTransition(competition, nextPhase, now);

        competition.UpdatedAt = now;
        _dbContext.AuditLogs.Add(BuildAuditLog(
            actorUserId: competition.CreatedByUserId,
            actionCode: "TEST_COMPETITION_PHASE_ADVANCED",
            entityId: competition.CompetitionId,
            competitionId: competition.CompetitionId,
            details: new { FromPhase = currentPhase, ToPhase = nextPhase }));

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            return HandleDbUpdateException(ex, "Unable to advance competition phase.");
        }

        return Ok(MapCompetition(competition));
    }

    private static string GetCurrentPhase(Competition c, DateTime now)
    {
        if (string.Equals(c.StatusCode, StatusDraft, StringComparison.OrdinalIgnoreCase)) return "DRAFT";
        if (string.Equals(c.StatusCode, StatusPendingMentorReview, StringComparison.OrdinalIgnoreCase)) return "PENDING_REVIEW";
        if (string.Equals(c.StatusCode, StatusClosed, StringComparison.OrdinalIgnoreCase)) return "CLOSED";
        if (string.Equals(c.StatusCode, StatusCancelled, StringComparison.OrdinalIgnoreCase)) return "CANCELLED";
        if (string.Equals(c.StatusCode, StatusAwarding, StringComparison.OrdinalIgnoreCase)) return "AWARDING";
        if (string.Equals(c.StatusCode, StatusAppealOpen, StringComparison.OrdinalIgnoreCase)) return "APPEAL_OPEN";
        if (string.Equals(c.StatusCode, StatusResultsPublished, StringComparison.OrdinalIgnoreCase)) return "RESULTS";

        if (now < c.RegistrationOpenAt) return "UPCOMING";
        if (now < c.RegistrationCloseAt) return "REG_OPEN";
        if (now < c.SubmissionCloseAt) return "SUB_OPEN";
        if (c.VotingCloseAt.HasValue && now < c.VotingCloseAt.Value) return "VOTING_OPEN";

        return "VOTING_OPEN";
    }

    private static string GetNextPhase(string current) => current switch
    {
        "DRAFT" => "PENDING_REVIEW",
        "PENDING_REVIEW" => "UPCOMING",
        "UPCOMING" => "REG_OPEN",
        "REG_OPEN" => "SUB_OPEN",
        "SUB_OPEN" => "VOTING_OPEN",
        "VOTING_OPEN" => "RESULTS",
        "RESULTS" => "APPEAL_OPEN",
        "APPEAL_OPEN" => "AWARDING",
        "AWARDING" => "CLOSED",
        _ => current
    };

    private static void ApplyCumulativePhaseTransition(Competition c, string target, DateTime now)
    {
        switch (target)
        {
            case "PENDING_REVIEW":
                c.StatusCode = StatusPendingMentorReview;
                break;
            case "UPCOMING":
                c.StatusCode = CompetitionStatusCode.Open;
                c.RegistrationOpenAt = now.AddDays(1);
                c.RegistrationCloseAt = now.AddDays(2);
                c.SubmissionOpenAt = now.AddDays(2);
                c.SubmissionCloseAt = now.AddDays(4);
                break;
            case "REG_OPEN":
                c.StatusCode = CompetitionStatusCode.Open;
                c.RegistrationOpenAt = now.AddHours(-1);
                c.RegistrationCloseAt = now.AddDays(1);
                c.SubmissionOpenAt = now.AddDays(1);
                c.SubmissionCloseAt = now.AddDays(3);
                break;
            case "SUB_OPEN":
                c.StatusCode = CompetitionStatusCode.Open;
                c.RegistrationOpenAt = now.AddDays(-2);
                c.RegistrationCloseAt = now.AddMinutes(-5);
                c.SubmissionOpenAt = now.AddMinutes(-5);
                c.SubmissionCloseAt = now.AddDays(1);
                break;
            case "VOTING_OPEN":
                c.StatusCode = CompetitionStatusCode.Open;
                c.RegistrationOpenAt = now.AddDays(-3);
                c.RegistrationCloseAt = now.AddDays(-2);
                c.SubmissionOpenAt = now.AddDays(-2);
                c.SubmissionCloseAt = now.AddMinutes(-5);
                c.VotingOpenAt = now.AddMinutes(-5);
                c.VotingCloseAt = now.AddDays(1);
                break;
            case "RESULTS":
                c.StatusCode = StatusResultsPublished;
                c.RegistrationCloseAt = now.AddDays(-4);
                c.SubmissionCloseAt = now.AddDays(-3);
                c.VotingCloseAt = now.AddMinutes(-5);
                c.ResultsPublishedAt = now.AddMinutes(-5);
                break;
            case "APPEAL_OPEN":
                c.StatusCode = StatusAppealOpen;
                c.VotingCloseAt = now.AddDays(-2);
                c.ResultsPublishedAt = now.AddDays(-1);
                c.AppealCloseAt = now.AddDays(1);
                break;
            case "AWARDING":
                c.StatusCode = StatusAwarding;
                c.AppealCloseAt = now.AddMinutes(-5);
                c.AwardedAt = now.AddMinutes(-5);
                break;
            case "CLOSED":
                c.StatusCode = StatusClosed;
                c.AwardedAt = now.AddMinutes(-5);
                c.ClosedAt = now.AddMinutes(-5);
                break;
        }
    }
}

public sealed class CompetitionUpsertRequest
{
    public required string CompetitionCode { get; init; }

    public required string Title { get; init; }

    public required string Slug { get; init; }

    public string? Summary { get; init; }

    public string? Description { get; init; }

    public string? RulesText { get; init; }

    public required string ParticipationModeCode { get; init; }

    public required string EvaluationModeCode { get; init; }

    public decimal OrganizerWeightPct { get; init; }

    public decimal LikeWeightPct { get; init; }

    public byte? MinTeamMembers { get; init; }

    public byte? MaxTeamMembers { get; init; }

    public required DateTime RegistrationOpenAt { get; init; }

    public required DateTime RegistrationCloseAt { get; init; }

    public required DateTime SubmissionOpenAt { get; init; }

    public required DateTime SubmissionCloseAt { get; init; }

    public DateTime? VotingOpenAt { get; init; }

    public DateTime? VotingCloseAt { get; init; }
}

public sealed class CompetitionWorkflowActionRequest
{
    public string? Note { get; init; }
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

    public required string Slug { get; init; }

    public string? Summary { get; init; }

    public string? Description { get; init; }

    public string? RulesText { get; init; }

    public required string StatusCode { get; init; }

    public required string ParticipationModeCode { get; init; }

    public required string EvaluationModeCode { get; init; }

    public decimal OrganizerWeightPct { get; init; }

    public decimal LikeWeightPct { get; init; }

    public byte? MinTeamMembers { get; init; }

    public byte? MaxTeamMembers { get; init; }

    public DateTime RegistrationOpenAt { get; init; }

    public DateTime RegistrationCloseAt { get; init; }

    public DateTime SubmissionOpenAt { get; init; }

    public DateTime SubmissionCloseAt { get; init; }

    public DateTime? VotingOpenAt { get; init; }

    public DateTime? VotingCloseAt { get; init; }

    public DateTime? ResultsPublishedAt { get; init; }

    public DateTime? AppealCloseAt { get; init; }

    public DateTime? ApprovedAt { get; init; }

    public Guid? ApprovedByUserId { get; init; }

    public required Guid CreatedByUserId { get; init; }

    public Guid? UpdatedByUserId { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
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

    public required string Slug { get; init; }

    public string? Summary { get; init; }

    public required string StatusCode { get; init; }

    public required string ParticipationModeCode { get; init; }

    public required string EvaluationModeCode { get; init; }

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

    public required string Slug { get; init; }

    public string? Summary { get; init; }

    public string? Description { get; init; }

    public string? RulesText { get; init; }

    public required string StatusCode { get; init; }

    public required string ParticipationModeCode { get; init; }

    public required string EvaluationModeCode { get; init; }

    public decimal OrganizerWeightPct { get; init; }

    public decimal LikeWeightPct { get; init; }

    public byte? MinTeamMembers { get; init; }

    public byte? MaxTeamMembers { get; init; }

    public DateTime RegistrationOpenAt { get; init; }

    public DateTime RegistrationCloseAt { get; init; }

    public DateTime SubmissionOpenAt { get; init; }

    public DateTime SubmissionCloseAt { get; init; }

    public DateTime? VotingOpenAt { get; init; }

    public DateTime? VotingCloseAt { get; init; }

    public DateTime? ResultsPublishedAt { get; init; }

    public DateTime? AppealCloseAt { get; init; }

    public DateTime? ClosedAt { get; init; }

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
