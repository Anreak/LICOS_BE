using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using licos_be.DTOs.Submission;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Services;
using licos_be.Models;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using licos_be.Constants;

namespace licos_be.Services;

public class SubmissionService : ISubmissionService
{
    private const string SubmissionStatusDisqualified = "DISQUALIFIED";
    private const string SubmissionStatusWithdrawn = "WITHDRAWN";
    private const string UserStatusActive = "ACTIVE";
    private const string VoteActionToggle = "TOGGLE";
    private const string VoteActionLike = "LIKE";
    private const string VoteActionUnlike = "UNLIKE";

    private readonly LicosDbContext _db;

    public SubmissionService(LicosDbContext db)
    {
        _db = db;
    }

    // ───────── Create Submission (first time) ─────────
    public async Task<SubmissionResponseDto> CreateSubmissionAsync(Guid userId, CreateSubmissionDto dto)
    {
        // 1) Verify competition exists and submission is open
        var competition = await _db.Competitions
            .FirstOrDefaultAsync(c => c.CompetitionId == dto.CompetitionId)
            ?? throw new InvalidOperationException("Không tìm thấy cuộc thi");

        if (competition.StatusCode == CompetitionStatusCode.Closed)
            throw new InvalidOperationException("Cuộc thi đã đóng");

        var now = DateTime.UtcNow;
        if (now < competition.SubmissionOpenAt)
            throw new InvalidOperationException("Thời gian nộp bài chưa bắt đầu.");
        if (now > competition.SubmissionCloseAt)
            throw new InvalidOperationException("Hạn nộp bài đã hết.");

        // 2) Verify user is an approved participant
        var participant = await _db.CompetitionParticipants
            .FirstOrDefaultAsync(p =>
                p.CompetitionId == dto.CompetitionId
                && p.UserId == userId);

        if (participant == null)
            throw new InvalidOperationException("Bạn không phải là người tham gia trong cuộc thi này.");

        var isTeamCompetition = string.Equals(competition.ParticipationModeCode, "TEAM", StringComparison.OrdinalIgnoreCase);

        if (participant.RegistrationStatusCode == ParticipantRegistrationStatus.Withdrawn)
            throw new InvalidOperationException(
                isTeamCompetition
                    ? "Bạn đã rút khỏi cuộc thi. Không thể nộp bài cho đội."
                    : "Bạn đã rút khỏi cuộc thi. Không thể nộp bài.");

        if (participant.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified)
            throw new InvalidOperationException(
                isTeamCompetition
                    ? "Bạn đã bị tước quyền tham gia. Không thể nộp bài cho đội."
                    : "Bạn đã bị tước quyền tham gia. Không thể nộp bài.");

        if (participant.RegistrationStatusCode != ParticipantRegistrationStatus.Approved)
            throw new InvalidOperationException("Bạn không phải là người tham gia tích cực trong cuộc thi này.");
        Guid? teamId = null;
        string ownerTypeCode = "INDIVIDUAL";

        if (isTeamCompetition)
        {
            // Find user's team in this competition
            var teamMember = await _db.TeamMembers
                .Include(tm => tm.Team)
                .FirstOrDefaultAsync(tm =>
                    tm.Team.CompetitionId == dto.CompetitionId
                    && tm.UserId == userId
                    && tm.State);

            if (teamMember == null)
                throw new InvalidOperationException("Bạn không phải là thành viên của bất kỳ đội nào trong cuộc thi này.");

            if (!teamMember.IsLeader)
                throw new UnauthorizedAccessException("Chỉ trưởng nhóm mới có thể nộp bài thay mặt nhóm.");

            if (teamMember.Team.Status != TeamStatusCode.Participating)
                throw new InvalidOperationException("Chỉ những đội đang chính thức tham gia (Participating) mới được phép nộp bài.");

            teamId = teamMember.TeamId;
            ownerTypeCode = "TEAM";

            // Check if team already has a submission
            var existingTeamSubmission = await _db.Submissions
                .FirstOrDefaultAsync(s =>
                    s.CompetitionId == dto.CompetitionId
                    && s.TeamId == teamId);

            if (existingTeamSubmission != null)
                throw new InvalidOperationException("Nhóm của bạn đã có bài dự thi cho cuộc thi này rồi. Hãy sử dụng điểm cuối cập nhật để gửi phiên bản mới.");
        }
        else
        {
            // Individual: check if user already has a submission
            var existingSubmission = await _db.Submissions
                .FirstOrDefaultAsync(s =>
                    s.CompetitionId == dto.CompetitionId
                    && s.CreatedByUserId == userId);

            if (existingSubmission != null)
                throw new InvalidOperationException("Bạn đã có bài dự thi cho cuộc thi này rồi. Hãy sử dụng điểm cuối cập nhật để gửi phiên bản mới.");
        }

        // 4) Create submission
        var submissionId = Guid.NewGuid();
        var submission = new Submission
        {
            SubmissionId = submissionId,
            CompetitionId = dto.CompetitionId,
            ParticipantId = participant.ParticipantId,
            TeamId = teamId,
            OwnerTypeCode = ownerTypeCode,
            Title = dto.Title,
            StatusCode = "SUBMITTED",
            LastVersionNumber = 1,
            LatestSubmittedAt = now,
            CreatedByUserId = userId,
            CreatedAt = now,
            UpdatedAt = now,
        };

        // 5) Create first version
        var version = new SubmissionVersion
        {
            SubmissionVersionId = Guid.NewGuid(),
            SubmissionId = submissionId,
            VersionNumber = 1,
            SubmittedByUserId = userId,
            SubmittedAt = now,
            VersionLabel = "v1",
            Title = dto.Title,
            Summary = dto.Summary,
            SourceCodeUrl = dto.SourceCodeUrl,
            DemoUrl = dto.DemoUrl,
            IsValid = true,
            IsLate = now > competition.SubmissionCloseAt,
            CreatedAt = now,
        };

        _db.Submissions.Add(submission);
        _db.SubmissionVersions.Add(version);
        await _db.SaveChangesAsync();

        return MapToResponse(submission, competition.Title, version);
    }

    // ───────── Update Submission (new version) ─────────
    public async Task<SubmissionResponseDto> UpdateSubmissionAsync(Guid userId, Guid submissionId, UpdateSubmissionDto dto)
    {
        // 1) Find the submission
        var submission = await _db.Submissions
            .Include(s => s.Competition)
            .FirstOrDefaultAsync(s => s.SubmissionId == submissionId)
            ?? throw new InvalidOperationException("Không tìm thấy bài nộp.");

        if (submission.Competition.StatusCode == CompetitionStatusCode.Closed)
            throw new InvalidOperationException("Cuộc thi đã đóng ");

        // 2) Verify ownership
        if (string.Equals(submission.OwnerTypeCode, "TEAM", StringComparison.OrdinalIgnoreCase))
        {
            // For team submissions, only the team leader can update
            if (!submission.TeamId.HasValue)
                throw new InvalidOperationException("Bài nộp của nhóm thiếu thông tin nhóm.");

            var teamMember = await _db.TeamMembers
                .Include(tm => tm.Team)
                .FirstOrDefaultAsync(tm => tm.TeamId == submission.TeamId.Value
                    && tm.UserId == userId
                    && tm.IsLeader
                    && tm.State);

            if (teamMember == null)
                throw new UnauthorizedAccessException("Chỉ trưởng nhóm mới có thể cập nhật bài nộp của nhóm.");

            if (teamMember.Team.Status != TeamStatusCode.Participating)
                throw new InvalidOperationException("Chỉ những đội đang chính thức tham gia (Participating) mới được phép cập nhật bài nộp.");
        }
        else
        {
            if (submission.CreatedByUserId != userId)
                throw new UnauthorizedAccessException("Bạn không sở hữu nội dung đăng tải này.");
        }

        // 3) Check participant status (prevent WITHDRAWN/DISQUALIFIED from updating)
        var isTeamSubmission = string.Equals(submission.OwnerTypeCode, "TEAM", StringComparison.OrdinalIgnoreCase);
        var updaterParticipant = await _db.CompetitionParticipants
            .FirstOrDefaultAsync(p =>
                p.CompetitionId == submission.CompetitionId
                && p.UserId == userId);

        if (updaterParticipant != null)
        {
            if (updaterParticipant.RegistrationStatusCode == ParticipantRegistrationStatus.Withdrawn)
                throw new InvalidOperationException(
                    isTeamSubmission
                        ? "Bạn đã rút khỏi cuộc thi. Không thể cập nhật bài nộp cho đội."
                        : "Bạn đã rút khỏi cuộc thi. Không thể cập nhật bài nộp.");

            if (updaterParticipant.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified)
                throw new InvalidOperationException(
                    isTeamSubmission
                        ? "Bạn đã bị tước quyền tham gia. Không thể cập nhật bài nộp cho đội."
                        : "Bạn đã bị tước quyền tham gia. Không thể cập nhật bài nộp.");
        }

        // 4) Check deadline
        var now = DateTime.UtcNow;
        if (now > submission.Competition.SubmissionCloseAt)
            throw new InvalidOperationException("Hạn nộp bài đã hết.");

        // 5) Create new version
        var newVersionNumber = submission.LastVersionNumber + 1;
        var version = new SubmissionVersion
        {
            SubmissionVersionId = Guid.NewGuid(),
            SubmissionId = submissionId,
            VersionNumber = newVersionNumber,
            SubmittedByUserId = userId,
            SubmittedAt = now,
            VersionLabel = $"v{newVersionNumber}",
            Title = dto.Title,
            Summary = dto.Summary,
            SourceCodeUrl = dto.SourceCodeUrl,
            DemoUrl = dto.DemoUrl,
            ReleaseNotes = dto.ReleaseNotes,
            IsValid = true,
            IsLate = now > submission.Competition.SubmissionCloseAt,
            CreatedAt = now,
        };

        // 6) Update submission header
        submission.Title = dto.Title;
        submission.LastVersionNumber = newVersionNumber;
        submission.LatestSubmittedAt = now;
        submission.UpdatedByUserId = userId;
        submission.UpdatedAt = now;

        _db.SubmissionVersions.Add(version);
        await _db.SaveChangesAsync();

        return MapToResponse(submission, submission.Competition.Title, version);
    }

    // ───────── Get My Submission ─────────
    public async Task<SubmissionResponseDto?> GetMySubmissionAsync(Guid userId, Guid competitionId)
    {
        // Check if this is a team competition
        var competition = await _db.Competitions
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CompetitionId == competitionId);

        if (competition == null) return null;

        Submission? submission;

        if (string.Equals(competition.ParticipationModeCode, "TEAM", StringComparison.OrdinalIgnoreCase))
        {
            // Find user's team in this competition
            var teamMember = await _db.TeamMembers
                .AsNoTracking()
                .Include(tm => tm.Team)
                .FirstOrDefaultAsync(tm =>
                    tm.Team.CompetitionId == competitionId
                    && tm.UserId == userId
                    && tm.State);

            if (teamMember == null) return null;

            // Find the team's submission
            submission = await _db.Submissions
                .Include(s => s.Competition)
                .Include(s => s.SubmissionVersions)
                .FirstOrDefaultAsync(s =>
                    s.CompetitionId == competitionId
                    && s.TeamId == teamMember.TeamId);
        }
        else
        {
            // Individual: find user's own submission
            submission = await _db.Submissions
                .Include(s => s.Competition)
                .Include(s => s.SubmissionVersions)
                .FirstOrDefaultAsync(s =>
                    s.CompetitionId == competitionId
                    && s.CreatedByUserId == userId);
        }

        if (submission == null) return null;

        var latestVersion = submission.SubmissionVersions
            .OrderByDescending(v => v.VersionNumber)
            .FirstOrDefault();

        return MapToResponse(submission, submission.Competition.Title, latestVersion);
    }

    // ───────── Get Submission Versions ─────────
    public async Task<List<SubmissionVersionResponseDto>> GetSubmissionVersionsAsync(Guid userId, Guid submissionId)
    {
        var submission = await _db.Submissions
            .FirstOrDefaultAsync(s => s.SubmissionId == submissionId)
            ?? throw new InvalidOperationException("Không tìm thấy bài nộp.");

        if (submission.CreatedByUserId != userId)
            throw new UnauthorizedAccessException("Bạn không sở hữu nội dung đăng tải này.");

        var versions = await _db.SubmissionVersions
            .Where(v => v.SubmissionId == submissionId)
            .OrderByDescending(v => v.VersionNumber)
            .ToListAsync();

        return versions.Select(MapVersionToDto).ToList();
    }

    public async Task<CompetitionVotingListResponseDto> GetVotingSubmissionsAsync(Guid userId, Guid competitionId)
    {
        await EnsureActiveUserAsync(userId);

        var competition = await _db.Competitions
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId)
            .Select(x => new
            {
                x.CompetitionId,
                x.CompetitionCode,
                x.Title,
                x.VotingOpenAt,
                x.VotingCloseAt
            })
            .SingleOrDefaultAsync()
            ?? throw new CompetitionServiceException(StatusCodes.Status404NotFound, "không tìm thấy cuộc thi.");

        var nowUtc = DateTime.UtcNow;
        var votingConfigured = competition.VotingOpenAt.HasValue && competition.VotingCloseAt.HasValue;
        var isVotingOpenNow = votingConfigured
                              && nowUtc >= competition.VotingOpenAt!.Value
                              && nowUtc <= competition.VotingCloseAt!.Value;

        var submissions = await _db.Submissions
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId
                        && x.StatusCode != SubmissionStatusDisqualified
                        && x.StatusCode != SubmissionStatusWithdrawn)
            .Select(x => new
            {
                x.SubmissionId,
                x.Title,
                x.OwnerTypeCode,
                x.CreatedByUserId,
                x.LatestSubmittedAt
            })
            .ToListAsync();

        if (submissions.Count == 0)
        {
            return new CompetitionVotingListResponseDto
            {
                CompetitionId = competition.CompetitionId,
                CompetitionCode = competition.CompetitionCode,
                CompetitionTitle = competition.Title,
                VotingOpenAt = competition.VotingOpenAt,
                VotingCloseAt = competition.VotingCloseAt,
                IsVotingOpenNow = isVotingOpenNow,
                Submissions = []
            };
        }

        var submissionIds = submissions.Select(x => x.SubmissionId).ToList();
        var latestVersionMetadata = await _db.SubmissionVersions
            .AsNoTracking()
            .Where(x => submissionIds.Contains(x.SubmissionId))
            .Select(x => new
            {
                x.SubmissionId,
                x.VersionNumber,
                x.SubmittedAt,
                x.DemoUrl,
                x.Summary
            })
            .ToListAsync();

        var latestVersionLookup = latestVersionMetadata
            .GroupBy(x => x.SubmissionId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(x => x.VersionNumber)
                    .ThenByDescending(x => x.SubmittedAt)
                    .Select(x => new
                    {
                        x.DemoUrl,
                        x.Summary
                    })
                    .FirstOrDefault());

        var ownerUserIds = submissions
            .Select(x => x.CreatedByUserId)
            .Distinct()
            .ToList();

        var ownerAvatarLookup = await _db.Users
            .AsNoTracking()
            .Where(x => ownerUserIds.Contains(x.UserId))
            .Select(x => new
            {
                x.UserId,
                x.AvatarUrl
            })
            .ToDictionaryAsync(x => x.UserId, x => x.AvatarUrl);

        var rankingLookup = await _db.VwSubmissionRankings
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId && submissionIds.Contains(x.SubmissionId))
            .Select(x => new
            {
                x.SubmissionId,
                x.OwnerDisplayName,
                LikeCount = x.ActiveLikeCount ?? x.StoredLikeCount ?? 0
            })
            .ToDictionaryAsync(x => x.SubmissionId, x => new { x.OwnerDisplayName, x.LikeCount });

        var activeLikeSubmissionIds = await _db.SubmissionLikes
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId
                        && x.LikedByUserId == userId
                        && x.IsActive
                        && submissionIds.Contains(x.SubmissionId))
            .Select(x => x.SubmissionId)
            .ToHashSetAsync();

        var responseItems = submissions
            .Select(x =>
            {
                var rankingItem = rankingLookup.TryGetValue(x.SubmissionId, out var info) ? info : null;

                return new CompetitionVotingSubmissionDto
                {
                    SubmissionId = x.SubmissionId,
                    Title = x.Title,
                    Summary = latestVersionLookup.TryGetValue(x.SubmissionId, out var versionInfo) ? versionInfo?.Summary : null,
                    DemoUrl = versionInfo?.DemoUrl,
                    DemoThumbnailUrl = BuildYoutubeThumbnailUrl(versionInfo?.DemoUrl),
                    OwnerTypeCode = x.OwnerTypeCode,
                    OwnerDisplayName = rankingItem?.OwnerDisplayName,
                    OwnerAvatarUrl = ownerAvatarLookup.TryGetValue(x.CreatedByUserId, out var avatarUrl) ? avatarUrl : null,
                    LatestSubmittedAt = x.LatestSubmittedAt,
                    LikeCount = rankingItem?.LikeCount ?? 0,
                    IsLikedByCurrentUser = activeLikeSubmissionIds.Contains(x.SubmissionId)
                };
            })
            .OrderByDescending(x => x.LikeCount)
            .ThenBy(x => x.LatestSubmittedAt ?? DateTime.MaxValue)
            .ThenBy(x => x.SubmissionId)
            .ToList();

        return new CompetitionVotingListResponseDto
        {
            CompetitionId = competition.CompetitionId,
            CompetitionCode = competition.CompetitionCode,
            CompetitionTitle = competition.Title,
            VotingOpenAt = competition.VotingOpenAt,
            VotingCloseAt = competition.VotingCloseAt,
            IsVotingOpenNow = isVotingOpenNow,
            Submissions = responseItems
        };
    }

    public async Task<VoteSubmissionResponseDto> VoteSubmissionAsync(Guid userId, Guid submissionId, VoteSubmissionRequestDto dto)
    {
        await EnsureActiveUserAsync(userId);

        var submission = await _db.Submissions
            .FirstOrDefaultAsync(x => x.SubmissionId == submissionId)
            ?? throw new CompetitionServiceException(StatusCodes.Status404NotFound, "Không tìm thấy bài nộp.");

        if (string.Equals(submission.StatusCode, SubmissionStatusDisqualified, StringComparison.OrdinalIgnoreCase)
            || string.Equals(submission.StatusCode, SubmissionStatusWithdrawn, StringComparison.OrdinalIgnoreCase))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Bài dự thi này không đủ điều kiện để bình chọn.");
        }

        var competition = await _db.Competitions
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.CompetitionId == submission.CompetitionId)
            ?? throw new CompetitionServiceException(StatusCodes.Status404NotFound, "Không tìm thấy Cuộc thi.");

        if (competition.StatusCode == CompetitionStatusCode.Closed)
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Cuộc thi đã đóng.");

        var nowUtc = DateTime.UtcNow;
        ValidateVotingWindow(nowUtc, competition.VotingOpenAt, competition.VotingCloseAt);

        if (await IsSelfOwnedSubmissionAsync(submission, userId))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Bạn không thể bình chọn cho bài dự thi của chính mình.");
        }

        var normalizedAction = NormalizeVoteAction(dto?.Action);

        var existingLike = await _db.SubmissionLikes
            .Where(x => x.SubmissionId == submission.SubmissionId
                        && x.CompetitionId == submission.CompetitionId
                        && x.LikedByUserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync();

        var targetLikeState = normalizedAction switch
        {
            VoteActionLike => true,
            VoteActionUnlike => false,
            _ => existingLike is null || !existingLike.IsActive
        };

        var actionResult = "NO_CHANGE";

        if (targetLikeState)
        {
            if (existingLike is null)
            {
                _db.SubmissionLikes.Add(new SubmissionLike
                {
                    SubmissionLikeId = Guid.NewGuid(),
                    SubmissionId = submission.SubmissionId,
                    CompetitionId = submission.CompetitionId,
                    LikedByUserId = userId,
                    IsActive = true,
                    LikedAt = nowUtc,
                    UnlikedAt = null,
                    CreatedAt = nowUtc
                });
                actionResult = "LIKED";
            }
            else if (!existingLike.IsActive)
            {
                existingLike.IsActive = true;
                existingLike.LikedAt = nowUtc;
                existingLike.UnlikedAt = null;
                actionResult = "LIKED";
            }
            else
            {
                actionResult = "NO_CHANGE_ALREADY_LIKED";
            }
        }
        else
        {
            if (existingLike is not null && existingLike.IsActive)
            {
                existingLike.IsActive = false;
                existingLike.UnlikedAt = nowUtc;
                actionResult = "UNLIKED";
            }
            else
            {
                actionResult = "NO_CHANGE_ALREADY_UNLIKED";
            }
        }

        var auditActionCode = actionResult switch
        {
            "LIKED" => "SUBMISSION_LIKED",
            "UNLIKED" => "SUBMISSION_UNLIKED",
            _ => "SUBMISSION_VOTE_NO_CHANGE"
        };

        _db.AuditLogs.Add(new AuditLog
        {
            AuditLogId = Guid.NewGuid(),
            ActorUserId = userId,
            ActionCode = auditActionCode,
            EntityTypeCode = "SubmissionLike",
            EntityId = submission.SubmissionId,
            CompetitionId = submission.CompetitionId,
            CorrelationId = Guid.NewGuid(),
            DetailsJson = JsonSerializer.Serialize(new
            {
                RequestedAction = normalizedAction,
                ActionResult = actionResult
            }),
            OccurredAt = nowUtc
        });

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (TryMapVoteDbException(ex, out var mappedMessage))
        {
            throw new CompetitionServiceException(StatusCodes.Status409Conflict, mappedMessage);
        }

        var likeCount = await _db.SubmissionLikes
            .LongCountAsync(x => x.SubmissionId == submission.SubmissionId && x.IsActive);

        var isLiked = await _db.SubmissionLikes
            .AnyAsync(x => x.SubmissionId == submission.SubmissionId
                           && x.CompetitionId == submission.CompetitionId
                           && x.LikedByUserId == userId
                           && x.IsActive);

        return new VoteSubmissionResponseDto
        {
            CompetitionId = submission.CompetitionId,
            SubmissionId = submission.SubmissionId,
            IsLiked = isLiked,
            LikeCount = likeCount,
            ActionResult = actionResult,
            ProcessedAt = nowUtc,
            VotingOpenAt = competition.VotingOpenAt,
            VotingCloseAt = competition.VotingCloseAt
        };
    }

    // ───────── Get User Team Role ─────────
    public async Task<TeamRoleDto> GetUserTeamRoleAsync(Guid userId, Guid competitionId)
    {
        var competition = await _db.Competitions
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CompetitionId == competitionId)
            ?? throw new InvalidOperationException("Không tìm thấy sự cạnh tranh.");

        if (!string.Equals(competition.ParticipationModeCode, "TEAM", StringComparison.OrdinalIgnoreCase))
        {
            return new TeamRoleDto
            {
                IsTeamCompetition = false,
                IsInTeam = false,
                IsLeader = false,
                TeamId = null
            };
        }

        var teamMember = await _db.TeamMembers
            .AsNoTracking()
            .Include(tm => tm.Team)
            .FirstOrDefaultAsync(tm =>
                tm.Team.CompetitionId == competitionId
                && tm.UserId == userId
                && tm.State);

        return new TeamRoleDto
        {
            IsTeamCompetition = true,
            IsInTeam = teamMember != null,
            IsLeader = teamMember?.IsLeader ?? false,
            TeamId = teamMember?.TeamId
        };
    }

    // ───────── Mappers ─────────
    private static SubmissionResponseDto MapToResponse(
        Submission submission, string competitionTitle, SubmissionVersion? latestVersion)
    {
        return new SubmissionResponseDto
        {
            SubmissionId = submission.SubmissionId,
            CompetitionId = submission.CompetitionId,
            CompetitionTitle = competitionTitle,
            Title = submission.Title,
            StatusCode = submission.StatusCode,
            LastVersionNumber = submission.LastVersionNumber,
            LatestSubmittedAt = submission.LatestSubmittedAt,
            CreatedAt = submission.CreatedAt,
            LatestVersion = latestVersion != null ? MapVersionToDto(latestVersion) : null,
        };
    }

    private static SubmissionVersionResponseDto MapVersionToDto(SubmissionVersion v)
    {
        return new SubmissionVersionResponseDto
        {
            SubmissionVersionId = v.SubmissionVersionId,
            VersionNumber = v.VersionNumber,
            Title = v.Title,
            Summary = v.Summary,
            SourceCodeUrl = v.SourceCodeUrl,
            DemoUrl = v.DemoUrl,
            ReleaseNotes = v.ReleaseNotes,
            IsValid = v.IsValid,
            IsLate = v.IsLate,
            SubmittedAt = v.SubmittedAt,
            VersionLabel = v.VersionLabel,
        };
    }

    private async Task EnsureActiveUserAsync(Guid userId)
    {
        var userStatus = await _db.Users
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => x.Status)
            .SingleOrDefaultAsync();

        if (userStatus is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound, "Người dùng này không tồn tại.");
        }

        if (!string.Equals(userStatus, UserStatusActive, StringComparison.OrdinalIgnoreCase))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Chỉ những người dùng ACTIVE  mới có thể thích/bình chọn bài đăng.");
        }
    }

    private static void ValidateVotingWindow(DateTime nowUtc, DateTime? votingOpenAt, DateTime? votingCloseAt)
    {
        if (!votingOpenAt.HasValue || !votingCloseAt.HasValue)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Bình chọn chưa được thiết lập cho cuộc thi này.");
        }

        if (nowUtc < votingOpenAt.Value)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Thời gian bỏ phiếu chưa bắt đầu.");
        }

        if (nowUtc > votingCloseAt.Value)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Thời hạn bỏ phiếu đã hết.");
        }
    }

    private async Task<bool> IsSelfOwnedSubmissionAsync(Submission submission, Guid userId)
    {
        if (string.Equals(submission.OwnerTypeCode, "TEAM", StringComparison.OrdinalIgnoreCase))
        {
            if (!submission.TeamId.HasValue)
            {
                return false;
            }

            return await _db.TeamMembers
                .AsNoTracking()
                .AnyAsync(x => x.TeamId == submission.TeamId.Value && x.UserId == userId && x.State);
        }

        if (!submission.ParticipantId.HasValue)
        {
            return false;
        }

        return await _db.CompetitionParticipants
            .AsNoTracking()
            .AnyAsync(x => x.CompetitionId == submission.CompetitionId
                           && x.ParticipantId == submission.ParticipantId.Value
                           && x.UserId == userId);
    }

    private static string NormalizeVoteAction(string? action)
    {
        var normalized = string.IsNullOrWhiteSpace(action)
            ? VoteActionToggle
            : action.Trim().ToUpperInvariant();

        return normalized switch
        {
            VoteActionToggle => VoteActionToggle,
            VoteActionLike => VoteActionLike,
            VoteActionUnlike => VoteActionUnlike,
            _ => throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "Hành động phải được TOGGLE, LIKE, or UNLIKE.")
        };
    }

    private static string? BuildYoutubeThumbnailUrl(string? demoUrl)
    {
        var youtubeVideoId = ExtractYoutubeVideoId(demoUrl);
        return youtubeVideoId is null
            ? null
            : $"https://img.youtube.com/vi/{youtubeVideoId}/hqdefault.jpg";
    }

    private static string? ExtractYoutubeVideoId(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        var match = Regex.Match(
            url,
            @"(?:youtu\.be\/|youtube\.com\/(?:embed\/|v\/|watch\?v=|watch\?.+&v=))([\w-]{11})",
            RegexOptions.IgnoreCase);

        if (!match.Success || match.Groups.Count < 2)
        {
            return null;
        }

        var videoId = match.Groups[1].Value;
        return videoId.Length == 11 ? videoId : null;
    }

    private static bool TryMapVoteDbException(DbUpdateException ex, out string message)
    {
        if (ex.InnerException is SqlException sqlEx)
        {
            message = sqlEx.Number switch
            {
                50014 => "Chỉ những người dùng đang hoạt động mới có thể thích/bình chọn bài đăng.",
                50015 => "Các hành động tương tự chỉ được phép thực hiện trước thời hạn bỏ phiếu.",
                50016 => "Bạn không thể bình chọn cho bài dự thi của chính mình.",
                2601 or 2627 => "Bạn đã có một lượt thích tích cực cho bài đăng này.",
                _ => string.Empty
            };

            return !string.IsNullOrWhiteSpace(message);
        }

        message = string.Empty;
        return false;
    }
}
