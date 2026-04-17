using FluentAssertions;
using licos_be.DTOs.Submission;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Licos_BE_Test.Services;

public class SubmissionServiceVoteP0Tests
{
    [Fact]
    public async Task VoteSubmissionAsync_FirstLike_CreatesActiveLikeAndAudit()
    {
        var nowUtc = DateTime.UtcNow;
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var voterId = Guid.NewGuid();
        var participantId = Guid.NewGuid();

        await using var db = CreateDbContext();
        SeedBaseUsers(db, ownerId, voterId);
        db.Competitions.Add(BuildCompetition(competitionId, ownerId, nowUtc));
        db.CompetitionParticipants.Add(BuildParticipant(participantId, competitionId, ownerId));
        db.Submissions.Add(BuildSubmission(submissionId, competitionId, ownerId, participantId));
        await db.SaveChangesAsync();

        var service = new SubmissionService(db);
        var response = await service.VoteSubmissionAsync(
            voterId,
            submissionId,
            new VoteSubmissionRequestDto { Action = "TOGGLE" });

        response.IsLiked.Should().BeTrue();
        response.LikeCount.Should().Be(1);
        response.ActionResult.Should().Be("LIKED");
        db.SubmissionLikes.Count(x => x.SubmissionId == submissionId && x.IsActive).Should().Be(1);
        db.AuditLogs.Count(x => x.ActionCode == "SUBMISSION_LIKED" && x.EntityId == submissionId).Should().Be(1);
    }

    [Fact]
    public async Task VoteSubmissionAsync_ToggleFromLikedToUnlikeAndBackToLike_Works()
    {
        var nowUtc = DateTime.UtcNow;
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var voterId = Guid.NewGuid();
        var participantId = Guid.NewGuid();
        var likeId = Guid.NewGuid();

        await using var db = CreateDbContext();
        SeedBaseUsers(db, ownerId, voterId);
        db.Competitions.Add(BuildCompetition(competitionId, ownerId, nowUtc));
        db.CompetitionParticipants.Add(BuildParticipant(participantId, competitionId, ownerId));
        db.Submissions.Add(BuildSubmission(submissionId, competitionId, ownerId, participantId));
        db.SubmissionLikes.Add(new SubmissionLike
        {
            SubmissionLikeId = likeId,
            SubmissionId = submissionId,
            CompetitionId = competitionId,
            LikedByUserId = voterId,
            IsActive = true,
            LikedAt = nowUtc.AddMinutes(-5),
            CreatedAt = nowUtc.AddMinutes(-5)
        });
        await db.SaveChangesAsync();

        var service = new SubmissionService(db);

        var unlikeResponse = await service.VoteSubmissionAsync(
            voterId,
            submissionId,
            new VoteSubmissionRequestDto { Action = "TOGGLE" });
        unlikeResponse.IsLiked.Should().BeFalse();
        unlikeResponse.ActionResult.Should().Be("UNLIKED");

        var likeResponse = await service.VoteSubmissionAsync(
            voterId,
            submissionId,
            new VoteSubmissionRequestDto { Action = "TOGGLE" });
        likeResponse.IsLiked.Should().BeTrue();
        likeResponse.ActionResult.Should().Be("LIKED");
    }

    [Fact]
    public async Task VoteSubmissionAsync_InvalidAction_Returns400()
    {
        var nowUtc = DateTime.UtcNow;
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var voterId = Guid.NewGuid();
        var participantId = Guid.NewGuid();

        await using var db = CreateDbContext();
        SeedBaseUsers(db, ownerId, voterId);
        db.Competitions.Add(BuildCompetition(competitionId, ownerId, nowUtc));
        db.CompetitionParticipants.Add(BuildParticipant(participantId, competitionId, ownerId));
        db.Submissions.Add(BuildSubmission(submissionId, competitionId, ownerId, participantId));
        await db.SaveChangesAsync();

        var service = new SubmissionService(db);

        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => service.VoteSubmissionAsync(voterId, submissionId, new VoteSubmissionRequestDto { Action = "INVALID" }),
            StatusCodes.Status400BadRequest);
    }

    [Fact]
    public async Task VoteSubmissionAsync_SelfVoteIndividual_Returns409()
    {
        var nowUtc = DateTime.UtcNow;
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var participantId = Guid.NewGuid();

        await using var db = CreateDbContext();
        SeedBaseUsers(db, ownerId);
        db.Competitions.Add(BuildCompetition(competitionId, ownerId, nowUtc));
        db.CompetitionParticipants.Add(BuildParticipant(participantId, competitionId, ownerId));
        db.Submissions.Add(BuildSubmission(submissionId, competitionId, ownerId, participantId));
        await db.SaveChangesAsync();

        var service = new SubmissionService(db);
        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => service.VoteSubmissionAsync(ownerId, submissionId, new VoteSubmissionRequestDto { Action = "LIKE" }),
            StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task VoteSubmissionAsync_SelfVoteTeam_Returns409()
    {
        var nowUtc = DateTime.UtcNow;
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var teamId = Guid.NewGuid();

        await using var db = CreateDbContext();
        SeedBaseUsers(db, ownerId);
        db.Competitions.Add(BuildCompetition(competitionId, ownerId, nowUtc, participationModeCode: "TEAM"));
        db.Teams.Add(new Team
        {
            TeamId = teamId,
            CompetitionId = competitionId,
            TeamName = "Team A",
            Status = 1,
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc,
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
        });
        db.TeamMembers.Add(new TeamMember
        {
            TeamId = teamId,
            UserId = ownerId,
            State = true,
            IsLeader = true,
            JoinedAt = nowUtc.AddDays(-1)
        });
        db.Submissions.Add(new Submission
        {
            SubmissionId = submissionId,
            CompetitionId = competitionId,
            ParticipantId = null,
            TeamId = teamId,
            OwnerTypeCode = "TEAM",
            Title = "Team submission",
            StatusCode = "SUBMITTED",
            LastVersionNumber = 1,
            LatestSubmittedAt = nowUtc,
            CreatedByUserId = ownerId,
            UpdatedByUserId = ownerId,
            CreatedAt = nowUtc.AddHours(-1),
            UpdatedAt = nowUtc.AddHours(-1),
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
        });
        await db.SaveChangesAsync();

        var service = new SubmissionService(db);
        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => service.VoteSubmissionAsync(ownerId, submissionId, new VoteSubmissionRequestDto { Action = "LIKE" }),
            StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task VoteSubmissionAsync_VotingNotConfigured_Returns409()
    {
        var nowUtc = DateTime.UtcNow;
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var voterId = Guid.NewGuid();
        var participantId = Guid.NewGuid();

        await using var db = CreateDbContext();
        SeedBaseUsers(db, ownerId, voterId);
        db.Competitions.Add(BuildCompetition(
            competitionId,
            ownerId,
            nowUtc,
            votingOpenAt: null,
            votingCloseAt: null,
            configureVoting: false));
        db.CompetitionParticipants.Add(BuildParticipant(participantId, competitionId, ownerId));
        db.Submissions.Add(BuildSubmission(submissionId, competitionId, ownerId, participantId));
        await db.SaveChangesAsync();

        var service = new SubmissionService(db);
        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => service.VoteSubmissionAsync(voterId, submissionId, new VoteSubmissionRequestDto { Action = "LIKE" }),
            StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task VoteSubmissionAsync_VotingNotOpenedYet_Returns409()
    {
        var nowUtc = DateTime.UtcNow;
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var voterId = Guid.NewGuid();
        var participantId = Guid.NewGuid();

        await using var db = CreateDbContext();
        SeedBaseUsers(db, ownerId, voterId);
        db.Competitions.Add(BuildCompetition(
            competitionId,
            ownerId,
            nowUtc,
            votingOpenAt: nowUtc.AddHours(1),
            votingCloseAt: nowUtc.AddHours(2)));
        db.CompetitionParticipants.Add(BuildParticipant(participantId, competitionId, ownerId));
        db.Submissions.Add(BuildSubmission(submissionId, competitionId, ownerId, participantId));
        await db.SaveChangesAsync();

        var service = new SubmissionService(db);
        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => service.VoteSubmissionAsync(voterId, submissionId, new VoteSubmissionRequestDto { Action = "LIKE" }),
            StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task VoteSubmissionAsync_VotingClosed_Returns409()
    {
        var nowUtc = DateTime.UtcNow;
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var voterId = Guid.NewGuid();
        var participantId = Guid.NewGuid();

        await using var db = CreateDbContext();
        SeedBaseUsers(db, ownerId, voterId);
        db.Competitions.Add(BuildCompetition(
            competitionId,
            ownerId,
            nowUtc,
            votingOpenAt: nowUtc.AddHours(-2),
            votingCloseAt: nowUtc.AddHours(-1)));
        db.CompetitionParticipants.Add(BuildParticipant(participantId, competitionId, ownerId));
        db.Submissions.Add(BuildSubmission(submissionId, competitionId, ownerId, participantId));
        await db.SaveChangesAsync();

        var service = new SubmissionService(db);
        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => service.VoteSubmissionAsync(voterId, submissionId, new VoteSubmissionRequestDto { Action = "LIKE" }),
            StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task VoteSubmissionAsync_DisqualifiedSubmission_Returns409()
    {
        var nowUtc = DateTime.UtcNow;
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var voterId = Guid.NewGuid();
        var participantId = Guid.NewGuid();

        await using var db = CreateDbContext();
        SeedBaseUsers(db, ownerId, voterId);
        db.Competitions.Add(BuildCompetition(competitionId, ownerId, nowUtc));
        db.CompetitionParticipants.Add(BuildParticipant(participantId, competitionId, ownerId));
        db.Submissions.Add(BuildSubmission(submissionId, competitionId, ownerId, participantId, statusCode: "DISQUALIFIED"));
        await db.SaveChangesAsync();

        var service = new SubmissionService(db);
        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => service.VoteSubmissionAsync(voterId, submissionId, new VoteSubmissionRequestDto { Action = "LIKE" }),
            StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task VoteSubmissionAsync_InactiveUser_Returns409()
    {
        var nowUtc = DateTime.UtcNow;
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var voterId = Guid.NewGuid();
        var participantId = Guid.NewGuid();

        await using var db = CreateDbContext();
        db.Users.Add(BuildUser(ownerId, "ACTIVE"));
        db.Users.Add(BuildUser(voterId, "INACTIVE"));
        db.Competitions.Add(BuildCompetition(competitionId, ownerId, nowUtc));
        db.CompetitionParticipants.Add(BuildParticipant(participantId, competitionId, ownerId));
        db.Submissions.Add(BuildSubmission(submissionId, competitionId, ownerId, participantId));
        await db.SaveChangesAsync();

        var service = new SubmissionService(db);
        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => service.VoteSubmissionAsync(voterId, submissionId, new VoteSubmissionRequestDto { Action = "LIKE" }),
            StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task VoteSubmissionAsync_CompetitionClosed_Returns409()
    {
        var nowUtc = DateTime.UtcNow;
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var voterId = Guid.NewGuid();
        var participantId = Guid.NewGuid();

        await using var db = CreateDbContext();
        SeedBaseUsers(db, ownerId, voterId);
        db.Competitions.Add(BuildCompetition(competitionId, ownerId, nowUtc, statusCode: "CLOSED"));
        db.CompetitionParticipants.Add(BuildParticipant(participantId, competitionId, ownerId));
        db.Submissions.Add(BuildSubmission(submissionId, competitionId, ownerId, participantId));
        await db.SaveChangesAsync();

        var service = new SubmissionService(db);
        await ServiceExceptionAssertions.ShouldBeServiceExceptionAsync(
            () => service.VoteSubmissionAsync(voterId, submissionId, new VoteSubmissionRequestDto { Action = "LIKE" }),
            StatusCodes.Status409Conflict);
    }

    private static void SeedBaseUsers(LicosDbContext db, params Guid[] userIds)
    {
        foreach (var userId in userIds)
        {
            db.Users.Add(BuildUser(userId, "ACTIVE"));
        }
    }

    private static User BuildUser(Guid userId, string status)
    {
        return new User
        {
            UserId = userId,
            Email = $"{userId:N}@example.com",
            FullName = "Test User",
            Status = status,
            CreatedAt = DateTime.UtcNow,
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
        };
    }

    private static CompetitionParticipant BuildParticipant(Guid participantId, Guid competitionId, Guid userId)
    {
        return new CompetitionParticipant
        {
            ParticipantId = participantId,
            CompetitionId = competitionId,
            UserId = userId,
            RegistrationStatusCode = "REGISTERED",
            RegisteredAt = DateTime.UtcNow.AddDays(-1),
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
        };
    }

    private static Submission BuildSubmission(
        Guid submissionId,
        Guid competitionId,
        Guid ownerUserId,
        Guid participantId,
        string statusCode = "SUBMITTED")
    {
        return new Submission
        {
            SubmissionId = submissionId,
            CompetitionId = competitionId,
            ParticipantId = participantId,
            TeamId = null,
            OwnerTypeCode = "INDIVIDUAL",
            Title = "Submission",
            StatusCode = statusCode,
            LastVersionNumber = 1,
            LatestSubmittedAt = DateTime.UtcNow.AddHours(-2),
            CreatedByUserId = ownerUserId,
            UpdatedByUserId = ownerUserId,
            CreatedAt = DateTime.UtcNow.AddHours(-2),
            UpdatedAt = DateTime.UtcNow.AddHours(-2),
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
        };
    }

    private static Competition BuildCompetition(
        Guid competitionId,
        Guid createdByUserId,
        DateTime nowUtc,
        string statusCode = "REGISTRATION_OPEN",
        DateTime? votingOpenAt = null,
        DateTime? votingCloseAt = null,
        bool configureVoting = true,
        string participationModeCode = "INDIVIDUAL")
    {
        return new Competition
        {
            CompetitionId = competitionId,
            CompetitionCode = $"CP-{competitionId:N}"[..20].ToUpperInvariant(),
            Title = "Competition",
            SubmissionDriveUrl = "https://drive.example.com/submission",
            StatusCode = statusCode,
            ParticipationModeCode = participationModeCode,
            EvaluationModeCode = "LIKE_ONLY",
            FundingSourceCode = "LAB",
            TotalBudgetVnd = 1000m,
            OrganizerWeightPct = 0m,
            LikeWeightPct = 100m,
            MinTeamMembers = null,
            MaxTeamMembers = null,
            MaxTeams = null,
            RegistrationOpenAt = nowUtc.AddDays(-5),
            RegistrationCloseAt = nowUtc.AddDays(5),
            SubmissionOpenAt = nowUtc.AddDays(-3),
            SubmissionCloseAt = nowUtc.AddDays(3),
            ExpectedResultsPublishedAt = nowUtc.AddDays(4),
            AppealReceptionDays = 5,
            VotingOpenAt = configureVoting ? (votingOpenAt ?? nowUtc.AddHours(-1)) : null,
            VotingCloseAt = configureVoting ? (votingCloseAt ?? nowUtc.AddHours(1)) : null,
            ResultsPublishedAt = null,
            AppealCloseAt = null,
            MentorReviewStatusCode = "APPROVED",
            CreatedByUserId = createdByUserId,
            UpdatedByUserId = createdByUserId,
            CreatedAt = nowUtc.AddDays(-5),
            UpdatedAt = nowUtc.AddDays(-1),
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
        };
    }

    private static LicosDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .Options;

        return new LicosDbContext(options);
    }
}
