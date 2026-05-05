using licos_be.Constants;
using licos_be.DTOs;
using licos_be.Interfaces.IRepositories;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Linq.Expressions;

namespace licos_be.Repositories;

public sealed class CompetitionRepository(LicosDbContext dbContext) : ICompetitionRepository
{
    private readonly LicosDbContext _dbContext = dbContext;

    private static readonly Expression<Func<Competition, CompetitionResponse>> CompetitionResponseProjection = competition =>
        new CompetitionResponse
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
                .Select(j => j.OrganizerUserId)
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
            CreatedByDisplayName = competition.CreatedByUser.FullName,
            CreatedByEmail = competition.CreatedByUser.Email,
            CreatedByAvatarUrl = competition.CreatedByUser.AvatarUrl,
            UpdatedByUserId = competition.UpdatedByUserId,
            PausedAt = competition.PausedAt,
            PausedByUserId = competition.PausedByUserId,
            PauseReason = competition.PauseReason,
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

    public async Task<Competition?> GetByIdAsync(Guid competitionId)
    {
        return await _dbContext.Competitions
            .FirstOrDefaultAsync(x => x.CompetitionId == competitionId);
    }

    public async Task<IReadOnlyCollection<CompetitionResponse>> ListAsync(
        string? normalizedStatus,
        bool mine,
        Guid currentUserId,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Competitions
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(normalizedStatus))
        {
            query = query.Where(x => x.StatusCode == normalizedStatus);
        }

        if (mine)
        {
            query = query.Where(x => x.CreatedByUserId == currentUserId);
        }

        return await query
            .OrderByDescending(x => x.CreatedAt)
            .Select(CompetitionResponseProjection)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<CompetitionResponse>> GetMentorReviewQueueAsync(
        CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;
        var reviewableStatuses = new[]
        {
            "PENDING_MENTOR_REVIEW",
            "REGISTRATION_OPEN",
            "SUBMISSION_OPEN",
            "JUDGING",
            "RESULTS_PUBLISHED",
            "APPEAL_OPEN",
            "AWARDING",
            "PAUSED"
        };

        return await _dbContext.Competitions
            .AsNoTracking()
            .Where(x => x.MentorReviewStatusCode == "PENDING" && reviewableStatuses.Contains(x.StatusCode))
            .Where(x => !(x.StatusCode == "PENDING_MENTOR_REVIEW"
                           && x.FundingSourceCode == "LAB"
                           && nowUtc >= x.RegistrationOpenAt))
            .OrderBy(x => x.MentorReviewRequestedAt ?? x.UpdatedAt)
            .ThenBy(x => x.CompetitionCode)
            .Select(CompetitionResponseProjection)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<CompetitionResponse>> GetMentorMonitorQueueAsync(
        CancellationToken cancellationToken)
    {
        var monitorStatuses = new[]
        {
            "REGISTRATION_OPEN",
            "SUBMISSION_OPEN",
            "JUDGING",
            "RESULTS_PUBLISHED",
            "APPEAL_OPEN",
            "AWARDING",
            "PAUSED"
        };

        return await _dbContext.Competitions
            .AsNoTracking()
            .Where(x => monitorStatuses.Contains(x.StatusCode))
            .OrderBy(x => x.StatusCode == "PAUSED" ? 0 : 1)
            .ThenBy(x => x.SubmissionCloseAt)
            .ThenBy(x => x.CompetitionCode)
            .Select(CompetitionResponseProjection)
            .ToListAsync(cancellationToken);
    }

    public async Task<MentorMonitorMetricsData> GetMentorMonitorMetricsAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        var closedAppealStatuses = new[] { "PROCESSED", "REJECTED", "CLOSED" };

        var registeredCount = await _dbContext.CompetitionParticipants
            .AsNoTracking()
            .Where(x =>
                x.CompetitionId == competitionId
                && (x.RegistrationStatusCode == "REGISTERED" || x.RegistrationStatusCode == "APPROVED"))
            .CountAsync(cancellationToken);

        var submissionCount = await _dbContext.Submissions
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId)
            .CountAsync(cancellationToken);

        var openAppealCount = await _dbContext.AppealCases
            .AsNoTracking()
            .Where(x =>
                x.CompetitionId == competitionId
                && !closedAppealStatuses.Contains(x.StatusCode))
            .CountAsync(cancellationToken);

        return new MentorMonitorMetricsData
        {
            RegisteredCount = registeredCount,
            SubmissionCount = submissionCount,
            OpenAppealCount = openAppealCount
        };
    }

    public async Task<IReadOnlyCollection<MentorMonitorActivityLogResponse>> GetMentorMonitorActivityLogsAsync(
        Guid competitionId,
        int take,
        CancellationToken cancellationToken)
    {
        var safeTake = Math.Clamp(take, 1, 100);

        return await _dbContext.AuditLogs
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId)
            .OrderByDescending(x => x.OccurredAt)
            .Take(safeTake)
            .Select(x => new MentorMonitorActivityLogResponse
            {
                AuditLogId = x.AuditLogId,
                OccurredAtUtc = x.OccurredAt,
                ActionCode = x.ActionCode,
                ActorUserId = x.ActorUserId,
                ActorDisplayName = x.ActorUser == null ? null : x.ActorUser.FullName,
                ActorEmail = x.ActorUser == null ? null : x.ActorUser.Email,
                DetailsJson = x.DetailsJson
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<MentorClosedCompetitionPrizeResponse>> GetMentorClosedReportPrizesAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Prizes
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId)
            .OrderBy(x => x.RankFrom ?? int.MaxValue)
            .ThenBy(x => x.PrizeName)
            .Select(x => new MentorClosedCompetitionPrizeResponse
            {
                PrizeId = x.PrizeId,
                PrizeName = x.PrizeName,
                PrizeDescription = x.PrizeDescription,
                RankFrom = x.RankFrom,
                RankTo = x.RankTo,
                MonetaryValue = x.MonetaryValue,
                Rewards = x.Rewards
                    .OrderBy(r => r.RewardName)
                    .Select(r => new MentorClosedCompetitionPrizeRewardResponse
                    {
                        PrizeRewardId = r.PrizeRewardId,
                        RewardName = r.RewardName,
                        Description = r.Description,
                        Quantity = r.Quantity,
                        Value = r.Value,
                        ImageUrl = r.Image != null ? r.Image.Url : null
                    })
                    .ToList()
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<MentorClosedCompetitionAwardEvidenceResponse>> GetMentorClosedReportAwardEvidencesAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.PrizeAwards
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId)
            .OrderByDescending(x => x.AwardedAt)
            .ThenBy(x => x.Prize.PrizeName)
            .Select(x => new MentorClosedCompetitionAwardEvidenceResponse
            {
                PrizeAwardId = x.PrizeAwardId,
                PrizeId = x.PrizeId,
                PrizeName = x.Prize.PrizeName,
                UserId = x.UserId,
                UserName = x.User == null ? null : x.User.FullName,
                TeamId = x.TeamId,
                TeamName = x.Team == null ? null : x.Team.TeamName,
                AwardedAt = x.AwardedAt,
                AwardNote = x.AwardNote,
                MediaUrl = x.Media == null ? null : x.Media.Url,
                IsAwarded = x.IsAwarded,
                CalculatedAwardValueVnd = (x.Prize.MonetaryValue ?? 0m) + x.Prize.Rewards.Sum(r => r.Value * r.Quantity)
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<OrganizerDashboardCompetitionData>> GetOrganizerDashboardCompetitionsAsync(
        Guid organizerUserId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Competitions
            .AsNoTracking()
            .Where(x =>
                x.CreatedByUserId == organizerUserId
                || x.CompetitionOrganizerJudges.Any(j => j.OrganizerUserId == organizerUserId))
            .Select(x => new OrganizerDashboardCompetitionData
            {
                CompetitionId = x.CompetitionId,
                CompetitionCode = x.CompetitionCode,
                Title = x.Title,
                StatusCode = x.StatusCode,
                IsCreator = x.CreatedByUserId == organizerUserId,
                IsAssignedJudge = x.CompetitionOrganizerJudges.Any(j => j.OrganizerUserId == organizerUserId),
                CreatedAt = x.CreatedAt,
                RegistrationOpenAt = x.RegistrationOpenAt,
                RegistrationCloseAt = x.RegistrationCloseAt,
                SubmissionOpenAt = x.SubmissionOpenAt,
                SubmissionCloseAt = x.SubmissionCloseAt,
                ResultsPublishedAt = x.ResultsPublishedAt,
                AppealCloseAt = x.AppealCloseAt,
                ParticipantCount = x.CompetitionParticipants.Count(p =>
                    p.RegistrationStatusCode == "REGISTERED" || p.RegistrationStatusCode == "APPROVED"),
                TeamCount = x.Teams.Count(team => team.Status != TeamStatusCode.Deleted),
                SubmissionCount = x.Submissions.Count(),
                PendingSubmissionCount = x.Submissions.Count(submission => submission.StatusCode == SubmissionStatus.Submitted),
                UnreadChatCount = x.Conversations
                    .Where(conversation => conversation.ConversationParticipants.Any(participant =>
                        participant.UserId == organizerUserId
                        && participant.IsActive))
                    .SelectMany(conversation => conversation.Messages)
                    .Count(message =>
                        message.DeletedAt == null
                        && message.SenderUserId != organizerUserId
                        && !message.MessageReads.Any(read => read.UserId == organizerUserId))
            })
            .OrderByDescending(x => x.SubmissionCloseAt)
            .ThenByDescending(x => x.RegistrationOpenAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetUnreadNotificationCountAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Notifications
            .AsNoTracking()
            .Where(notification => notification.ReceiverId == userId && !notification.IsRead)
            .CountAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<CompetitionParticipantSummaryResponse>> GetParticipantSummariesAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        var participants = await _dbContext.CompetitionParticipants
            .AsNoTracking()
            .Include(x => x.User)
            .Where(x => x.CompetitionId == competitionId)
            .OrderBy(x => x.RegisteredAt)
            .ToListAsync(cancellationToken);

        var activeTeamMemberships = await _dbContext.TeamMembers
            .AsNoTracking()
            .Where(x =>
                x.State
                && x.Team.CompetitionId == competitionId
                && x.Team.Status != TeamStatusCode.Deleted)
            .Select(x => new
            {
                x.UserId,
                x.TeamId,
                x.IsLeader,
                x.Team.TeamName,
                TeamStatusCode = x.Team.Status
            })
            .ToListAsync(cancellationToken);

        var membershipByUserId = activeTeamMemberships
            .GroupBy(x => x.UserId)
            .ToDictionary(
                x => x.Key,
                x => x.OrderByDescending(member => member.IsLeader).First());

        return participants
            .Select(participant =>
            {
                membershipByUserId.TryGetValue(participant.UserId, out var membership);
                return new CompetitionParticipantSummaryResponse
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
                    TeamId = membership?.TeamId,
                    TeamName = membership?.TeamName,
                    TeamStatusCode = membership?.TeamStatusCode,
                    IsActiveTeamMember = membership is not null,
                    IsTeamLeader = membership?.IsLeader ?? false
                };
            })
            .ToList();
    }

    public async Task<CompetitionResponse?> GetByIdAsync(Guid competitionId, CancellationToken cancellationToken)
    {
        var competition = await _dbContext.Competitions
            .AsNoTracking()
            .Include(x => x.CompetitionOrganizerJudges)
            .Include(x => x.CreatedByUser)
            .SingleOrDefaultAsync(x => x.CompetitionId == competitionId, cancellationToken);

        return competition is null
            ? null
            : MapCompetitionResponseWithVersionToken(competition);
    }

    public async Task<IReadOnlyCollection<AuthCompetitionSummaryResponse>> GetAuthSummariesAsync(
        string? normalizedStatus,
        Guid? currentUserId,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Competitions
            .AsNoTracking()
            .Where(x => x.StatusCode != "DRAFT" && x.StatusCode != "PENDING_MENTOR_REVIEW");

        if (!string.IsNullOrWhiteSpace(normalizedStatus))
        {
            query = query.Where(x => x.StatusCode == normalizedStatus);
        }

        return await query
            .Select(x => new AuthCompetitionSummaryResponse
            {
                CompetitionId = x.CompetitionId,
                CompetitionCode = x.CompetitionCode,
                Title = x.Title,
                Summary = x.Summary,
                StatusCode = x.StatusCode,
                ParticipationModeCode = x.ParticipationModeCode,
                EvaluationModeCode = x.EvaluationModeCode,
                FundingSourceCode = x.FundingSourceCode,
                TotalBudgetVnd = x.TotalBudgetVnd,
                CreatedAt = x.CreatedAt,
                IsCurrentUserParticipating = currentUserId.HasValue
                    && x.CompetitionParticipants.Any(participant =>
                        participant.UserId == currentUserId.Value
                        && (participant.RegistrationStatusCode == ParticipantRegistrationStatus.Registered
                            || participant.RegistrationStatusCode == ParticipantRegistrationStatus.Approved)),
                RegistrationOpenAt = x.RegistrationOpenAt,
                RegistrationCloseAt = x.RegistrationCloseAt,
                SubmissionOpenAt = x.SubmissionOpenAt,
                SubmissionCloseAt = x.SubmissionCloseAt,
                ResultsPublishedAt = x.ResultsPublishedAt,
                ClosedAt = x.ClosedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<AuthCompetitionDetailResponse?> GetAuthDetailAsync(Guid competitionId, CancellationToken cancellationToken)
    {
        return await _dbContext.Competitions
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId)
            .Select(x => new AuthCompetitionDetailResponse
            {
                CompetitionId = x.CompetitionId,
                CompetitionCode = x.CompetitionCode,
                Title = x.Title,
                Summary = x.Summary,
                Description = x.Description,
                RulesText = x.RulesText,
                SubmissionDriveUrl = x.SubmissionDriveUrl,
                StatusCode = x.StatusCode,
                ParticipationModeCode = x.ParticipationModeCode,
                EvaluationModeCode = x.EvaluationModeCode,
                FundingSourceCode = x.FundingSourceCode,
                TotalBudgetVnd = x.TotalBudgetVnd,
                OrganizerWeightPct = x.OrganizerWeightPct,
                LikeWeightPct = x.LikeWeightPct,
                MinTeamMembers = x.MinTeamMembers,
                MaxTeamMembers = x.MaxTeamMembers,
                MaxTeams = x.MaxTeams,
                RegistrationOpenAt = x.RegistrationOpenAt,
                RegistrationCloseAt = x.RegistrationCloseAt,
                SubmissionOpenAt = x.SubmissionOpenAt,
                SubmissionCloseAt = x.SubmissionCloseAt,
                VotingOpenAt = x.VotingOpenAt,
                VotingCloseAt = x.VotingCloseAt,
                ResultsPublishedAt = x.ResultsPublishedAt,
                AppealCloseAt = x.AppealCloseAt,
                ClosedAt = x.ClosedAt,
                MentorReviewStatusCode = x.MentorReviewStatusCode,
                MentorReviewRequestedAt = x.MentorReviewRequestedAt,
                BannerUrl = x.Banner != null ? x.Banner.Url : null
            })
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<CompetitionPrizeResponse>> GetPrizesAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Prizes
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId)
            .OrderBy(x => x.RankFrom ?? int.MaxValue)
            .ThenBy(x => x.PrizeName)
            .Include(x => x.CertificateTemplate).ThenInclude(x => x.BackgroundMedia)
            .Select(x => new CompetitionPrizeResponse
            {
                PrizeId = x.PrizeId,
                PrizeName = x.PrizeName,
                PrizeDescription = x.PrizeDescription,
                RankFrom = x.RankFrom,
                RankTo = x.RankTo,
                MonetaryValue = x.MonetaryValue,
                CertificateTemplateId = x.CertificateTemplateId,
                CertificateTemplateImageUrl = x.CertificateTemplate != null && x.CertificateTemplate.BackgroundMedia != null ? x.CertificateTemplate.BackgroundMedia.Url : null,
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
    }

    public async Task<IReadOnlyCollection<CompetitionMediaResponse>> GetMediaAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Media
            .AsNoTracking()
            .Where(m => m.CompetitionId == competitionId)
            .OrderByDescending(m => m.UploadedAt)
            .Select(m => new CompetitionMediaResponse
            {
                MediaId = m.MediaId,
                Url = m.Url,
                Type = m.Type,
                UploadedAt = m.UploadedAt ?? DateTime.UtcNow
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Guid>> GetCompetitionMediaIdsAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Media
            .Where(m => m.CompetitionId == competitionId)
            .Select(m => m.MediaId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<CompetitionResultItemResponse>> GetRankingAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.VwSubmissionRankings
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId)
            .OrderBy(x => x.CalculatedRank ?? long.MaxValue)
            .ThenByDescending(x => x.StoredFinalScore ?? x.CalculatedFinalScore)
            .ThenBy(x => x.SubmissionId)
            .Select(x => new CompetitionResultItemResponse
            {
                SubmissionId = x.SubmissionId,
                Rank = x.CalculatedRank,
                OwnerDisplayName = x.OwnerDisplayName,
                OwnerTypeCode = x.OwnerTypeCode,
                FinalScore = x.StoredFinalScore ?? x.CalculatedFinalScore,
                OrganizerNormalizedScore = x.StoredOrganizerNormalizedScore,
                LikeCount = x.ActiveLikeCount ?? x.StoredLikeCount,
                LatestSubmittedAt = x.LatestSubmittedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<CompetitionParticipant?> GetParticipantAsync(
        Guid competitionId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.CompetitionParticipants
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompetitionId == competitionId && x.UserId == userId, cancellationToken);
    }

    public async Task<CompetitionParticipant?> GetParticipantByIdAsync(
        Guid competitionId,
        Guid participantId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.CompetitionParticipants
            .Include(x => x.User)
            .SingleOrDefaultAsync(
                x => x.CompetitionId == competitionId && x.ParticipantId == participantId,
                cancellationToken);
    }

    public async Task<IReadOnlyCollection<CompetitionParticipant>> GetParticipantsByUserIdsAsync(
        Guid competitionId,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
        {
            return [];
        }

        var userIdSet = userIds
            .Where(x => x != Guid.Empty)
            .Distinct()
            .ToList();

        if (userIdSet.Count == 0)
        {
            return [];
        }

        return await _dbContext.CompetitionParticipants
            .Where(x => x.CompetitionId == competitionId && userIdSet.Contains(x.UserId))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<TeamMember>> GetActiveTeamMembersByUserAsync(
        Guid competitionId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.TeamMembers
            .Include(x => x.Team)
            .Where(x =>
                x.UserId == userId
                && x.State
                && x.Team.CompetitionId == competitionId
                && x.Team.Status != TeamStatusCode.Deleted)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<TeamMember>> GetActiveTeamMembersAsync(
        Guid teamId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.TeamMembers
            .Where(x => x.TeamId == teamId && x.State)
            .ToListAsync(cancellationToken);
    }

    public async Task<Team?> GetTeamByIdAsync(
        Guid competitionId,
        Guid teamId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Teams
            .SingleOrDefaultAsync(
                x => x.CompetitionId == competitionId && x.TeamId == teamId,
                cancellationToken);
    }

    public async Task<TeamMember?> GetTeamMemberAsync(
        Guid teamId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.TeamMembers
            .Include(x => x.Team)
            .SingleOrDefaultAsync(x => x.TeamId == teamId && x.UserId == userId, cancellationToken);
    }

    public async Task<int> CountActiveTeamMembersAsync(
        Guid teamId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.TeamMembers
            .Where(x => x.TeamId == teamId && x.State)
            .CountAsync(cancellationToken);
    }

    public async Task<int> CountActiveTeamsAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Teams
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId && x.Status != TeamStatusCode.Deleted)
            .CountAsync(cancellationToken);
    }

    public async Task<int> CountParticipatingTeamsViolatingTeamSizeAsync(
        Guid competitionId,
        byte? minTeamMembers,
        byte? maxTeamMembers,
        CancellationToken cancellationToken)
    {
        var activeMemberCounts = _dbContext.TeamMembers
            .AsNoTracking()
            .Where(x => x.State)
            .GroupBy(x => x.TeamId)
            .Select(x => new
            {
                TeamId = x.Key,
                ActiveMemberCount = x.Count()
            });

        var violatingTeamQuery =
            from team in _dbContext.Teams.AsNoTracking()
            where team.CompetitionId == competitionId
                  && team.Status == TeamStatusCode.Participating
            join memberCount in activeMemberCounts
                on team.TeamId equals memberCount.TeamId into memberCountGroup
            from memberCount in memberCountGroup.DefaultIfEmpty()
            let activeMemberCount = memberCount == null ? 0 : memberCount.ActiveMemberCount
            where (!minTeamMembers.HasValue || activeMemberCount < minTeamMembers.Value)
                  || (!maxTeamMembers.HasValue || activeMemberCount > maxTeamMembers.Value)
            select team.TeamId;

        return await violatingTeamQuery.CountAsync(cancellationToken);
    }

    public async Task<Submission?> GetParticipantSubmissionAsync(
        Guid competitionId,
        Guid participantId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Submissions
            .SingleOrDefaultAsync(
                x => x.CompetitionId == competitionId && x.ParticipantId == participantId,
                cancellationToken);
    }

    public async Task<Submission?> GetTeamSubmissionAsync(
        Guid competitionId,
        Guid teamId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Submissions
            .SingleOrDefaultAsync(
                x => x.CompetitionId == competitionId && x.TeamId == teamId,
                cancellationToken);
    }

    public async Task<IReadOnlyCollection<AppealCase>> GetUnresolvedAppealCasesAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.AppealCases
            .Include(x => x.RequesterUser)
            .Include(x => x.OfficialScore)
            .Where(x =>
                x.CompetitionId == competitionId
                && x.StatusCode != "PROCESSED"
                && x.StatusCode != "REJECTED"
                && x.StatusCode != "CLOSED")
            .ToListAsync(cancellationToken);
    }

    public async Task<(Guid TeamId, string TeamName, byte TeamStatus)?> GetUserTeamInfoAsync(
        Guid competitionId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var teamInfo = await _dbContext.TeamMembers
            .AsNoTracking()
            .Where(x => x.UserId == userId && x.Team.CompetitionId == competitionId && x.Team.Status != TeamStatusCode.Deleted)
            .Select(x => new { x.TeamId, x.Team.TeamName, x.Team.Status })
            .FirstOrDefaultAsync(cancellationToken);

        if (teamInfo is null)
        {
            return null;
        }

        return (teamInfo.TeamId, teamInfo.TeamName, teamInfo.Status);
    }

    public async Task<IReadOnlyCollection<UserPendingInviteResponse>> GetPendingInvitesAsync(
        Guid competitionId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.TeamInvites
            .AsNoTracking()
            .Where(x => x.ReceiverId == userId && x.Team.CompetitionId == competitionId && x.State == 0)
            .Select(x => new UserPendingInviteResponse
            {
                InviteId = x.InviteId,
                TeamId = x.TeamId,
                TeamName = x.Team.TeamName,
                InvitedAt = x.InvitedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsAsync(Guid competitionId, CancellationToken cancellationToken)
    {
        return await _dbContext.Competitions
            .AsNoTracking()
            .AnyAsync(x => x.CompetitionId == competitionId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<ScoringCriterionResponse>> GetScoringCriteriaAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.ScoringCriteria
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.CriterionCode)
            .Select(ScoringCriteriaProjection)
            .ToListAsync(cancellationToken);
    }

    public async Task<Competition?> GetCompetitionAsync(Guid competitionId, CancellationToken cancellationToken)
    {
        return await _dbContext.Competitions
            .Include(x => x.CompetitionOrganizerJudges)
            .Include(x => x.CreatedByUser)
            .SingleOrDefaultAsync(x => x.CompetitionId == competitionId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<ScoringCriterion>> GetScoringCriteriaEntitiesAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.ScoringCriteria
            .Where(x => x.CompetitionId == competitionId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<decimal>> GetActiveScoringCriteriaWeightsAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.ScoringCriteria
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId && x.IsActive)
            .Select(x => x.WeightPct)
            .ToListAsync(cancellationToken);
    }

    public async Task<decimal> GetCommittedPrizeMonetaryTotalAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        var committedTotal = await _dbContext.Prizes
            .AsNoTracking()
            .Where(x => x.CompetitionId == competitionId)
            .SumAsync(x => (decimal?)x.MonetaryValue, cancellationToken);

        return committedTotal ?? 0m;
    }

    public async Task<IReadOnlyCollection<Guid>> GetActiveOrganizerUserIdsAsync(
        CancellationToken cancellationToken)
    {
        return await _dbContext.UserSystemRoles
            .AsNoTracking()
            .Where(x =>
                x.IsActive
                && x.Role.RoleCode == "ORGANIZER"
                && x.User.Status == "ACTIVE")
            .Select(x => x.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<OrganizerJudgeCandidateResponse>> GetOrganizerJudgeCandidatesAsync(
        CancellationToken cancellationToken)
    {
        return await _dbContext.UserSystemRoles
            .AsNoTracking()
            .Where(x =>
                x.IsActive
                && x.Role.RoleCode == "ORGANIZER"
                && x.User.Status == "ACTIVE")
            .Select(x => new
            {
                x.User.UserId,
                x.User.Email,
                x.User.FullName,
                x.User.AvatarUrl
            })
            .Distinct()
            .OrderBy(x => x.FullName ?? x.Email)
            .ThenBy(x => x.Email)
            .Select(x => new OrganizerJudgeCandidateResponse
            {
                UserId = x.UserId,
                Email = x.Email,
                FullName = x.FullName,
                AvatarUrl = x.AvatarUrl
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Guid>> GetActiveParticipantUserIdsAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.CompetitionParticipants
            .AsNoTracking()
            .Where(x =>
                x.CompetitionId == competitionId
                && (x.RegistrationStatusCode == "REGISTERED" || x.RegistrationStatusCode == "APPROVED")
                && x.User.Status == "ACTIVE")
            .Select(x => x.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<CompetitionOrganizerJudge>> GetOrganizerJudgeAssignmentsAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.CompetitionOrganizerJudges
            .Where(x => x.CompetitionId == competitionId)
            .ToListAsync(cancellationToken);
    }

    public async Task<Media?> GetMediaByIdAsync(
        Guid mediaId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Media
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.MediaId == mediaId, cancellationToken);
    }

    public void AddCompetition(Competition competition)
    {
        _dbContext.Competitions.Add(competition);
    }

    public void RemoveCompetition(Competition competition)
    {
        _dbContext.Competitions.Remove(competition);
    }

    public void AddScoringCriteria(IEnumerable<ScoringCriterion> criteria)
    {
        _dbContext.ScoringCriteria.AddRange(criteria);
    }

    public void RemoveScoringCriteria(IEnumerable<ScoringCriterion> criteria)
    {
        _dbContext.ScoringCriteria.RemoveRange(criteria);
    }

    public void AddAuditLog(AuditLog auditLog)
    {
        _dbContext.AuditLogs.Add(auditLog);
    }

    public async Task<IReadOnlyCollection<AuditLog>> GetAuditLogEntitiesAsync(Guid competitionId, CancellationToken cancellationToken)
    {
        return await _dbContext.AuditLogs
            .Where(x => x.CompetitionId == competitionId)
            .ToListAsync(cancellationToken);
    }

    public void RemoveAuditLogs(IEnumerable<AuditLog> auditLogs)
    {
        _dbContext.AuditLogs.RemoveRange(auditLogs);
    }

    public void AddAppealEvents(IEnumerable<AppealEvent> appealEvents)
    {
        _dbContext.AppealEvents.AddRange(appealEvents);
    }

    public void AddOrganizerJudgeAssignments(IEnumerable<CompetitionOrganizerJudge> assignments)
    {
        _dbContext.CompetitionOrganizerJudges.AddRange(assignments);
    }

    public void RemoveOrganizerJudgeAssignments(IEnumerable<CompetitionOrganizerJudge> assignments)
    {
        _dbContext.CompetitionOrganizerJudges.RemoveRange(assignments);
    }

    public async Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static CompetitionResponse MapCompetitionResponseWithVersionToken(Competition competition)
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

    //UC-23: Chat between organizer and participants
    public async Task<bool> IsUserRegisteredAsync(Guid competitionId, Guid userId)
    {
        // 1. Individual registration
        var isIndividual = await _dbContext.CompetitionParticipants
            .AnyAsync(cp =>
                cp.CompetitionId == competitionId &&
                cp.UserId == userId &&
                cp.WithdrawnAt == null &&
                cp.DisqualifiedAt == null);

        // 2. Team member
        var isTeamMember = await _dbContext.TeamMembers
            .Include(tm => tm.Team)
            .AnyAsync(tm =>
                tm.UserId == userId &&
                tm.Team.CompetitionId == competitionId);

        return isIndividual || isTeamMember;

    }
}
