using Microsoft.EntityFrameworkCore;
using licos_be.DTOs.Appeal;
using licos_be.Interfaces.IServices;
using licos_be.Models;

namespace licos_be.Services;

public class AppealCaseService : IAppealCaseService
{
    private readonly LicosDbContext _db;

    public AppealCaseService(LicosDbContext db)
    {
        _db = db;
    }

    // ───────── Create Appeal ─────────
    public async Task<AppealCaseResponseDto> CreateAppealAsync(Guid userId, CreateAppealCaseDto dto)
    {
        // 1) Verify competition exists
        var competition = await _db.Competitions
            .FirstOrDefaultAsync(c => c.CompetitionId == dto.CompetitionId)
            ?? throw new InvalidOperationException("Competition not found.");

        // 2) Verify appeal window is still open
        var now = DateTime.UtcNow;
        if (competition.AppealCloseAt.HasValue && now > competition.AppealCloseAt.Value)
            throw new InvalidOperationException("The appeal window for this competition has closed.");

        // 3) Verify user has a submission in this competition
        var submission = await _db.Submissions
            .FirstOrDefaultAsync(s =>
                s.CompetitionId == dto.CompetitionId
                && s.CreatedByUserId == userId)
            ?? throw new InvalidOperationException("You do not have a submission in this competition.");

        // 4) Find the official score for this submission (nullable)
        var officialScore = await _db.OfficialScores
            .FirstOrDefaultAsync(os => os.SubmissionId == submission.SubmissionId);

        // 5) Create a Conversation for direct communication between member and organizer
        var conversationId = Guid.NewGuid();
        string rawTitle = $"Appeal: {dto.TargetScoreComponent ?? "Score Issue"} - {competition.Title}";
        string safeTitle = rawTitle.Length > 200 ? rawTitle.Substring(0, 197) + "..." : rawTitle;

        var conversation = new Conversation
        {
            ConversationId = conversationId,
            CompetitionId = dto.CompetitionId,
            ConversationTypeCode = "APPEAL",
            Title = safeTitle,
            InitiatorUserId = userId,
            CreatedByUserId = userId,
            IsClosed = false,
            CreatedAt = now,
            UpdatedAt = now,
        };
        _db.Conversations.Add(conversation);

        // Add participants: requester member + competition organizer
        _db.ConversationParticipants.Add(new ConversationParticipant
        {
            ConversationParticipantId = Guid.NewGuid(),
            ConversationId = conversationId,
            UserId = userId,
            ParticipantRoleCode = "MEMBER",
            IsActive = true,
            JoinedAt = now,
        });

        if (userId != competition.CreatedByUserId)
        {
            _db.ConversationParticipants.Add(new ConversationParticipant
            {
                ConversationParticipantId = Guid.NewGuid(),
                ConversationId = conversationId,
                UserId = competition.CreatedByUserId,
                ParticipantRoleCode = "ORGANIZER",
                IsActive = true,
                JoinedAt = now,
            });
        }

        // 6) Create AppealCase
        var appealCaseId = Guid.NewGuid();
        var appealCase = new AppealCase
        {
            AppealCaseId = appealCaseId,
            CompetitionId = dto.CompetitionId,
            SubmissionId = submission.SubmissionId,
            RequesterUserId = userId,
            DirectConversationId = conversationId,
            OfficialScoreId = officialScore?.OfficialScoreId,
            StatusCode = "PROCESSING",
            SubmittedAt = now,
            DueAt = competition.AppealCloseAt,
            AssignedOrganizerUserId = competition.CreatedByUserId,
            AppealReason = dto.AppealReason,
            CreatedAt = now,
            UpdatedAt = now,
        };
        _db.AppealCases.Add(appealCase);

        // 7) Create initial AppealEvent
        _db.AppealEvents.Add(new AppealEvent
        {
            AppealEventId = Guid.NewGuid(),
            AppealCaseId = appealCaseId,
            EventTypeCode = "SUBMITTED",
            EventByUserId = userId,
            EventAt = now,
            EventNote = dto.TargetScoreComponent != null
                ? $"Appeal submitted targeting: {dto.TargetScoreComponent}"
                : "Appeal submitted",
        });

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException($"Lỗi cơ sở dữ liệu: {ex.InnerException?.Message ?? ex.Message}");
        }

        return MapToResponse(appealCase, officialScore?.FinalScore, officialScore?.RankNumber, new List<AppealEvent>
        {
            new()
            {
                AppealEventId = Guid.NewGuid(),
                EventTypeCode = "SUBMITTED",
                EventAt = now,
                EventNote = dto.TargetScoreComponent != null
                    ? $"Appeal submitted targeting: {dto.TargetScoreComponent}"
                    : "Appeal submitted",
            }
        });
    }

    // ───────── Get My Appeals for a Competition ─────────
    public async Task<List<AppealCaseResponseDto>> GetMyAppealsAsync(Guid userId, Guid competitionId)
    {
        var appeals = await _db.AppealCases
            .Include(a => a.AppealEvents)
                .ThenInclude(e => e.EventByUser)
            .Include(a => a.OfficialScore)
            .Where(a => a.CompetitionId == competitionId && a.RequesterUserId == userId)
            .OrderByDescending(a => a.SubmittedAt)
            .ToListAsync();

        return appeals.Select(a =>
            MapToResponse(a, a.OfficialScore?.FinalScore, a.OfficialScore?.RankNumber, a.AppealEvents.ToList())
        ).ToList();
    }

    // ───────── Get Appeal Detail by ID ─────────
    public async Task<AppealCaseResponseDto?> GetAppealByIdAsync(Guid userId, Guid appealCaseId)
    {
        var appeal = await _db.AppealCases
            .Include(a => a.AppealEvents)
                .ThenInclude(e => e.EventByUser)
            .Include(a => a.OfficialScore)
            .FirstOrDefaultAsync(a => a.AppealCaseId == appealCaseId);

        if (appeal == null) return null;

        // Only the requester can view their own appeal
        if (appeal.RequesterUserId != userId)
            throw new UnauthorizedAccessException("You do not have permission to view this appeal.");

        return MapToResponse(appeal, appeal.OfficialScore?.FinalScore, appeal.OfficialScore?.RankNumber, appeal.AppealEvents.ToList());
    }

    // ───────── Organizer: Get All Appeals across all competitions ─────────
    public async Task<List<AppealCaseResponseDto>> GetAllAppealsForOrganizerAsync(Guid organizerUserId)
    {
        // Get all competition IDs owned by this organizer
        var orgCompetitionIds = await _db.Competitions
            .AsNoTracking()
            .Where(c => c.CreatedByUserId == organizerUserId)
            .Select(c => c.CompetitionId)
            .ToListAsync();

        if (orgCompetitionIds.Count == 0)
            return new List<AppealCaseResponseDto>();

        var appeals = await _db.AppealCases
            .Include(a => a.AppealEvents)
                .ThenInclude(e => e.EventByUser)
            .Include(a => a.OfficialScore)
            .Include(a => a.RequesterUser)
            .Where(a => orgCompetitionIds.Contains(a.CompetitionId))
            .OrderByDescending(a => a.SubmittedAt)
            .ToListAsync();

        // Load competition titles
        var competitionTitles = await _db.Competitions
            .AsNoTracking()
            .Where(c => orgCompetitionIds.Contains(c.CompetitionId))
            .ToDictionaryAsync(c => c.CompetitionId, c => c.Title);

        return appeals.Select(a =>
            MapToResponse(a, a.OfficialScore?.FinalScore, a.OfficialScore?.RankNumber, a.AppealEvents.ToList(),
                competitionTitles.GetValueOrDefault(a.CompetitionId))
        ).ToList();
    }

    // ───────── Organizer: Get Appeals by Competition ─────────
    public async Task<List<AppealCaseResponseDto>> GetAppealsByCompetitionAsync(Guid organizerUserId, Guid competitionId)
    {
        var competition = await _db.Competitions
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CompetitionId == competitionId)
            ?? throw new InvalidOperationException("Competition not found.");

        if (competition.CreatedByUserId != organizerUserId)
            throw new UnauthorizedAccessException("Only the competition organizer can view appeals.");

        var appeals = await _db.AppealCases
            .Include(a => a.AppealEvents)
                .ThenInclude(e => e.EventByUser)
            .Include(a => a.OfficialScore)
            .Include(a => a.RequesterUser)
            .Where(a => a.CompetitionId == competitionId)
            .OrderByDescending(a => a.SubmittedAt)
            .ToListAsync();

        return appeals.Select(a =>
            MapToResponse(a, a.OfficialScore?.FinalScore, a.OfficialScore?.RankNumber, a.AppealEvents.ToList(), competition.Title)
        ).ToList();
    }

    // ───────── Organizer: Resolve Appeal ─────────
    public async Task<AppealCaseResponseDto> ResolveAppealAsync(
        Guid organizerUserId, Guid appealCaseId, ResolveAppealCaseDto dto)
    {
        var appeal = await _db.AppealCases
            .Include(a => a.AppealEvents)
                .ThenInclude(e => e.EventByUser)
            .Include(a => a.OfficialScore)
            .Include(a => a.RequesterUser)
            .FirstOrDefaultAsync(a => a.AppealCaseId == appealCaseId)
            ?? throw new InvalidOperationException("Appeal case not found.");

        // Only the assigned organizer can resolve
        if (appeal.AssignedOrganizerUserId != organizerUserId)
            throw new UnauthorizedAccessException("Only the assigned organizer can resolve this appeal.");

        if (appeal.StatusCode is "PROCESSED" or "REJECTED" or "CLOSED")
            throw new InvalidOperationException($"Appeal case is already {appeal.StatusCode}.");

        // Concurrency check
        if (dto.RowVersion == null || !appeal.RowVersion.SequenceEqual(dto.RowVersion))
            throw new InvalidOperationException("Khiếu nại này đã được thao tác bởi một Tổ chức khác. Vui lòng tải lại danh sách.");

        var now = DateTime.UtcNow;

        // Determine new status based on action
        var newStatus = dto.ActionTaken?.ToUpperInvariant() switch
        {
            "REJECTED" => "REJECTED",
            _ => "PROCESSED"
        };

        // Capture old score before any changes
        var oldFinalScore = appeal.OfficialScore?.FinalScore;

        appeal.StatusCode = newStatus;
        appeal.ResolutionSummary = dto.ResolutionSummary;
        appeal.ResolvedAt = now;
        appeal.ClosedAt = now;
        appeal.UpdatedAt = now;

        // Create resolution event with old/new score values
        _db.AppealEvents.Add(new AppealEvent
        {
            AppealEventId = Guid.NewGuid(),
            AppealCaseId = appealCaseId,
            EventTypeCode = newStatus == "REJECTED" ? "REJECTED" : "APPROVED",
            EventByUserId = organizerUserId,
            EventAt = now,
            EventNote = dto.ResolutionSummary,
            OldValue = oldFinalScore?.ToString(),
            NewValue = newStatus == "REJECTED" ? oldFinalScore?.ToString() : null,
        });

        await _db.SaveChangesAsync();

        return MapToResponse(appeal, appeal.OfficialScore?.FinalScore, appeal.OfficialScore?.RankNumber, appeal.AppealEvents.ToList());
    }

    // ───────── Mappers ─────────
    private static AppealCaseResponseDto MapToResponse(
        AppealCase appealCase, decimal? officialScoreValue, int? rankNumber, List<AppealEvent> events,
        string? competitionTitle = null)
    {
        return new AppealCaseResponseDto
        {
            AppealCaseId = appealCase.AppealCaseId,
            CompetitionId = appealCase.CompetitionId,
            CompetitionTitle = competitionTitle,
            SubmissionId = appealCase.SubmissionId,
            StatusCode = appealCase.StatusCode,
            AppealReason = appealCase.AppealReason,
            ResolutionSummary = appealCase.ResolutionSummary,
            OfficialScoreValue = officialScoreValue,
            RankNumber = rankNumber,
            RowVersion = appealCase.RowVersion,
            ConversationId = appealCase.DirectConversationId,
            RequesterUserName = appealCase.RequesterUser?.FullName,
            RequesterEmail = appealCase.RequesterUser?.Email,
            SubmittedAt = appealCase.SubmittedAt,
            ResolvedAt = appealCase.ResolvedAt,
            ClosedAt = appealCase.ClosedAt,
            CreatedAt = appealCase.CreatedAt,
            Events = events
                .OrderByDescending(e => e.EventAt)
                .Select(e => new AppealEventResponseDto
                {
                    AppealEventId = e.AppealEventId,
                    EventTypeCode = e.EventTypeCode,
                    EventAt = e.EventAt,
                    EventNote = e.EventNote,
                    EventByUserId = e.EventByUserId,
                    EventByUserName = e.EventByUser?.FullName,
                    OldValue = e.OldValue,
                    NewValue = e.NewValue,
                }).ToList(),
        };
    }

    // ───────── Auto Reject Appeals ─────────
    public async Task AutoRejectOverdueAppealsAsync()
    {
        var now = DateTime.UtcNow;

        var overdueAppeals = await _db.AppealCases
            .Include(a => a.OfficialScore)
            .Where(a => a.StatusCode == "PROCESSING" && a.DueAt.HasValue && a.DueAt.Value < now)
            .ToListAsync();

        if (overdueAppeals.Count == 0)
            return;

        foreach (var appeal in overdueAppeals)
        {
            appeal.StatusCode = "REJECTED";
            appeal.ResolutionSummary = "Hệ thống tự động từ chối khiếu nại do đã quá thời hạn giải quyết.";
            appeal.ResolvedAt = now;
            appeal.ClosedAt = now;
            appeal.UpdatedAt = now;

            _db.AppealEvents.Add(new AppealEvent
            {
                AppealEventId = Guid.NewGuid(),
                AppealCaseId = appeal.AppealCaseId,
                EventTypeCode = "REJECTED",
                EventByUserId = null,
                EventAt = now,
                EventNote = "Hệ thống tự động từ chối khiếu nại do đã quá thời hạn giải quyết.",
                OldValue = appeal.OfficialScore?.FinalScore.ToString(),
                NewValue = appeal.OfficialScore?.FinalScore.ToString(),
            });
        }

        await _db.SaveChangesAsync();
    }
}
