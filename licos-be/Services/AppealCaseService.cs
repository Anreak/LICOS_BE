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
            ?? throw new InvalidOperationException("Không tìm thấy Competition.");

        // 2) Verify appeal window is still open
        var now = DateTime.UtcNow;
        if (competition.AppealCloseAt.HasValue && now >= competition.AppealCloseAt.Value)
            throw new InvalidOperationException("Thời hạn khiếu nại cho cuộc thi này đã kết thúc.");

        // 3) Verify user has a submission in this competition
        var submission = await _db.Submissions
            .FirstOrDefaultAsync(s =>
                s.CompetitionId == dto.CompetitionId
                && s.CreatedByUserId == userId)
            ?? throw new InvalidOperationException("Bạn chưa gửi bài dự thi nào cho cuộc thi này.");

        // 4) Find the official score for this submission (nullable)
        var officialScore = await _db.OfficialScores
            .FirstOrDefaultAsync(os => os.SubmissionId == submission.SubmissionId);

        // 5) Get all OrganizerJudges for this competition
        var judges = await _db.CompetitionOrganizerJudges
            .Where(j => j.CompetitionId == dto.CompetitionId)
            .ToListAsync();

        var totalJudges = judges.Count;

        // 6) Create a Conversation for direct communication between member and organizer
        var conversationId = Guid.NewGuid();
        string rawTitle = $"Khiếu nại: {dto.TargetScoreComponent ?? "Vấn đề về điểm"} - {competition.Title}";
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

        // Add participants: requester member + competition organizer + all judges
        _db.ConversationParticipants.Add(new ConversationParticipant
        {
            ConversationParticipantId = Guid.NewGuid(),
            ConversationId = conversationId,
            UserId = userId,
            ParticipantRoleCode = "MEMBER",
            IsActive = true,
            JoinedAt = now,
        });

        // Add the competition creator (AssignedOrganizerUserId)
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

        // Add all judges to conversation
        var addedUserIds = new HashSet<Guid> { userId, competition.CreatedByUserId };
        foreach (var judge in judges)
        {
            if (addedUserIds.Add(judge.OrganizerUserId))
            {
                _db.ConversationParticipants.Add(new ConversationParticipant
                {
                    ConversationParticipantId = Guid.NewGuid(),
                    ConversationId = conversationId,
                    UserId = judge.OrganizerUserId,
                    ParticipantRoleCode = "ORGANIZER",
                    IsActive = true,
                    JoinedAt = now,
                });
            }
        }

        // 7) Create AppealCase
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
            TotalJudgesRequired = totalJudges,
            TotalJudgesResponded = 0,
            CreatedAt = now,
            UpdatedAt = now,
            OldFinalScore = officialScore?.FinalScore ?? 0m,
            OldRankNumber = officialScore?.RankNumber,
        };
        _db.AppealCases.Add(appealCase);

        // 8) Create initial AppealEvent (store original score in OldValue as baseline)
        _db.AppealEvents.Add(new AppealEvent
        {
            AppealEventId = Guid.NewGuid(),
            AppealCaseId = appealCaseId,
            EventTypeCode = "SUBMITTED",
            EventByUserId = userId,
            EventAt = now,
            EventNote = dto.TargetScoreComponent != null
                ? $"Appeal submitted targeting: {dto.TargetScoreComponent}"
                : "Đã gửi khiếu nại",
            OldValue = officialScore?.FinalScore.ToString(),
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
                    ? $"Đã gửi khiếu nại cho mục: {dto.TargetScoreComponent}"
                    : "Đã gửi khiếu nại",
                OldValue = officialScore?.FinalScore.ToString(),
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
            throw new UnauthorizedAccessException("Bạn không có quyền xem đơn kháng cáo này.");

        return MapToResponse(appeal, appeal.OfficialScore?.FinalScore, appeal.OfficialScore?.RankNumber, appeal.AppealEvents.ToList());
    }

    // ───────── Organizer: Get All Appeals across all competitions ─────────
    public async Task<List<AppealCaseResponseDto>> GetAllAppealsForOrganizerAsync(Guid organizerUserId)
    {
        // Get competition IDs where this user is either the creator OR a judge
        var ownedCompetitionIds = await _db.Competitions
            .AsNoTracking()
            .Where(c => c.CreatedByUserId == organizerUserId)
            .Select(c => c.CompetitionId)
            .ToListAsync();

        var judgeCompetitionIds = await _db.CompetitionOrganizerJudges
            .AsNoTracking()
            .Where(j => j.OrganizerUserId == organizerUserId)
            .Select(j => j.CompetitionId)
            .ToListAsync();

        var allCompetitionIds = ownedCompetitionIds.Union(judgeCompetitionIds).Distinct().ToList();

        if (allCompetitionIds.Count == 0)
            return new List<AppealCaseResponseDto>();

        var appeals = await _db.AppealCases
            .Include(a => a.AppealEvents)
                .ThenInclude(e => e.EventByUser)
            .Include(a => a.OfficialScore)
            .Include(a => a.RequesterUser)
            .Where(a => allCompetitionIds.Contains(a.CompetitionId))
            .OrderByDescending(a => a.SubmittedAt)
            .ToListAsync();

        // Load competition titles
        var competitionTitles = await _db.Competitions
            .AsNoTracking()
            .Where(c => allCompetitionIds.Contains(c.CompetitionId))
            .ToDictionaryAsync(c => c.CompetitionId, c => c.Title);

        return appeals.Select(a =>
            MapToResponse(a, a.OfficialScore?.FinalScore, a.OfficialScore?.RankNumber, a.AppealEvents.ToList(),
                competitionTitles.GetValueOrDefault(a.CompetitionId), organizerUserId)
        ).ToList();
    }

    // ───────── Organizer: Get Appeals by Competition ─────────
    public async Task<List<AppealCaseResponseDto>> GetAppealsByCompetitionAsync(Guid organizerUserId, Guid competitionId)
    {
        var competition = await _db.Competitions
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CompetitionId == competitionId)
            ?? throw new InvalidOperationException("Không tìm thấy cuộc thi.");

        // Allow competition owner OR assigned judges
        var isOwner = competition.CreatedByUserId == organizerUserId;
        var isJudge = await _db.CompetitionOrganizerJudges
            .AnyAsync(j => j.CompetitionId == competitionId && j.OrganizerUserId == organizerUserId);

        if (!isOwner && !isJudge)
            throw new UnauthorizedAccessException("Chỉ người tổ chức cuộc thi hoặc các giám khảo được chỉ định mới có thể xem xét đơn khiếu nại.");

        var appeals = await _db.AppealCases
            .Include(a => a.AppealEvents)
                .ThenInclude(e => e.EventByUser)
            .Include(a => a.OfficialScore)
            .Include(a => a.RequesterUser)
            .Where(a => a.CompetitionId == competitionId)
            .OrderByDescending(a => a.SubmittedAt)
            .ToListAsync();

        return appeals.Select(a =>
            MapToResponse(a, a.OfficialScore?.FinalScore, a.OfficialScore?.RankNumber, a.AppealEvents.ToList(), competition.Title, organizerUserId)
        ).ToList();
    }

    // ───────── Organizer Judge: Resolve Appeal ─────────
    public async Task<AppealCaseResponseDto> ResolveAppealAsync(
        Guid organizerUserId, Guid appealCaseId, ResolveAppealCaseDto dto)
    {
        var appeal = await _db.AppealCases
            .Include(a => a.AppealEvents)
                .ThenInclude(e => e.EventByUser)
            .Include(a => a.OfficialScore)
            .Include(a => a.RequesterUser)
            .FirstOrDefaultAsync(a => a.AppealCaseId == appealCaseId)
            ?? throw new InvalidOperationException("Không tìm thấy trường hợp khiếu nại.");

        // Verify appeal is still PROCESSING
        if (appeal.StatusCode is "PROCESSED" or "REJECTED" or "CLOSED")
            throw new InvalidOperationException($"Trường hợp khiếu nại đã ở trạng thái {appeal.StatusCode}.");

        // Verify user is a judge for this competition
        var isJudge = await _db.CompetitionOrganizerJudges
            .AnyAsync(j => j.CompetitionId == appeal.CompetitionId && j.OrganizerUserId == organizerUserId);

        if (!isJudge)
            throw new UnauthorizedAccessException("Chỉ những giám khảo được chỉ định mới có thể giải quyết khiếu nại này.");

        // Verify this judge has not already processed this appeal
        var alreadyProcessed = appeal.AppealEvents
            .Any(e => e.EventByUserId == organizerUserId
                && (e.EventTypeCode == "APPROVED" || e.EventTypeCode == "REJECTED"));

        if (alreadyProcessed)
            throw new InvalidOperationException("Bạn đã xử lý khiếu nại này rồi.");

        var now = DateTime.UtcNow;

        // The current OfficialScore.FinalScore is the LATEST value
        // (may have been updated by Grade page for APPROVED flow)
        var currentFinalScore = appeal.OfficialScore?.FinalScore;

        // Read the SUBMITTED event as a fallback baseline
        var submittedEvent = appeal.AppealEvents
            .FirstOrDefault(e => e.EventTypeCode == "SUBMITTED");

        // Determine event type
        var eventTypeCode = dto.ActionTaken?.ToUpperInvariant() switch
        {
            "REJECTED" => "REJECTED",
            _ => "APPROVED"
        };

        // Determine OldValue and NewValue based on action:
        string? oldValue;
        string? newValue;

        if (eventTypeCode == "APPROVED")
        {
            // APPROVED: Grade page already re-graded and updated OfficialScore.FinalScore.
            // OldValue = the FinalScore BEFORE the Grade page changed it (passed from frontend).
            // Fallback to SUBMITTED event's OldValue if not provided.
            oldValue = dto.OriginalFinalScore?.ToString()
                       ?? submittedEvent?.OldValue;

            // NewValue = current FinalScore (after re-grade by Grade page)
            newValue = currentFinalScore?.ToString();

            // Update SUBMITTED event's OldValue to keep the baseline in sync
            // (captures the true pre-change score for subsequent organizers)
            if (dto.OriginalFinalScore.HasValue && submittedEvent != null)
            {
                submittedEvent.OldValue = dto.OriginalFinalScore.Value.ToString();
            }
        }
        else
        {
            // REJECTED: score doesn't change, use current FinalScore as both
            oldValue = currentFinalScore?.ToString();
            newValue = currentFinalScore?.ToString();
        }

        // Create resolution event for this judge
        _db.AppealEvents.Add(new AppealEvent
        {
            AppealEventId = Guid.NewGuid(),
            AppealCaseId = appealCaseId,
            EventTypeCode = eventTypeCode,
            EventByUserId = organizerUserId,
            EventAt = now,
            EventNote = dto.ResolutionSummary,
            OldValue = oldValue,
            NewValue = newValue,
        });

        // Update judge count
        appeal.TotalJudgesResponded += 1;
        appeal.UpdatedAt = now;

        // Check if all judges have responded
        if (appeal.TotalJudgesResponded >= appeal.TotalJudgesRequired && appeal.TotalJudgesRequired > 0)
        {
            // Reload events to include the new one we just added
            var allResolutionEvents = appeal.AppealEvents
                .Where(e => e.EventTypeCode == "APPROVED" || e.EventTypeCode == "REJECTED")
                .ToList();

            // Add current event to the in-memory list
            allResolutionEvents.Add(new AppealEvent
            {
                EventTypeCode = eventTypeCode,
                OldValue = oldValue,
                NewValue = newValue,
            });

            // Calculate final score:
            // REJECTED → use old score, APPROVED → use new score
            // Average of all scores
            var allScores = new List<decimal>();
            foreach (var ev in allResolutionEvents)
            {
                if (ev.EventTypeCode == "REJECTED")
                {
                    // Use old score
                    if (decimal.TryParse(ev.OldValue, out var oldScore))
                        allScores.Add(oldScore);
                }
                else if (ev.EventTypeCode == "APPROVED")
                {
                    // Use new score
                    if (decimal.TryParse(ev.NewValue, out var newScore))
                        allScores.Add(newScore);
                }
            }

            if (allScores.Count > 0)
            {
                var finalResolvedScore = allScores.Average();
                appeal.FinalResolvedScore = Math.Round((decimal)finalResolvedScore, 2);

                // Update OfficialScore if exists
                if (appeal.OfficialScore != null)
                {
                    appeal.OfficialScore.FinalScore = appeal.FinalResolvedScore.Value;
                    appeal.OfficialScore.UpdatedAt = now;
                    appeal.OfficialScore.UpdatedByUserId = organizerUserId;
                    
                    // As requested: assign the latest OfficialScore to AppealCase
                    appeal.OldFinalScore = appeal.OfficialScore.FinalScore;
                    appeal.OldRankNumber = appeal.OfficialScore.RankNumber;
                }
            }

            // Determine final status: if all REJECTED, mark as REJECTED; otherwise PROCESSED
            var hasAnyApproved = allResolutionEvents.Any(e => e.EventTypeCode == "APPROVED");
            appeal.StatusCode = hasAnyApproved ? "PROCESSED" : "REJECTED";
            appeal.ResolutionSummary = hasAnyApproved
                ? $"Điểm cuối cùng sau khi xử lý khiếu nại: {appeal.FinalResolvedScore:0.##}"
                : "Tất cả giám khảo đã từ chối khiếu nại. Giữ nguyên điểm cũ.";
            appeal.ResolvedAt = now;
            appeal.ClosedAt = now;
        }

        await _db.SaveChangesAsync();

        return MapToResponse(appeal, appeal.OfficialScore?.FinalScore, appeal.OfficialScore?.RankNumber,
            appeal.AppealEvents.ToList(), null, organizerUserId);
    }

    // ───────── Mappers ─────────
    private static AppealCaseResponseDto MapToResponse(
        AppealCase appealCase, decimal? officialScoreValue, int? rankNumber, List<AppealEvent> events,
        string? competitionTitle = null, Guid? currentUserId = null)
    {
        // For blind review: only show events by current user or system events (SUBMITTED)
        var visibleEvents = events;
        if (currentUserId.HasValue)
        {
            visibleEvents = events
                .Where(e => e.EventByUserId == currentUserId.Value
                    || e.EventByUserId == null
                    || e.EventTypeCode == "SUBMITTED")
                .ToList();
        }

        // Check if current user has already resolved
        var currentUserEvent = currentUserId.HasValue
            ? events.FirstOrDefault(e => e.EventByUserId == currentUserId.Value
                && (e.EventTypeCode == "APPROVED" || e.EventTypeCode == "REJECTED"))
            : null;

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
            OldFinalScore = appealCase.OldFinalScore,
            OldRankNumber = appealCase.OldRankNumber,
            RowVersion = appealCase.RowVersion,
            ConversationId = appealCase.DirectConversationId,
            RequesterUserName = appealCase.RequesterUser?.FullName,
            RequesterEmail = appealCase.RequesterUser?.Email,
            SubmittedAt = appealCase.SubmittedAt,
            ResolvedAt = appealCase.ResolvedAt,
            ClosedAt = appealCase.ClosedAt,
            CreatedAt = appealCase.CreatedAt,
            FinalResolvedScore = appealCase.FinalResolvedScore,
            TotalJudgesRequired = appealCase.TotalJudgesRequired,
            TotalJudgesResponded = appealCase.TotalJudgesResponded,
            CurrentUserHasResolved = currentUserEvent != null,
            CurrentUserEventTypeCode = currentUserEvent?.EventTypeCode,
            Events = visibleEvents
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
            appeal.FinalResolvedScore = null;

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
