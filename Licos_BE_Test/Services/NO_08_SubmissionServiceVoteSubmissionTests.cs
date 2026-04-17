using FluentAssertions;
using licos_be.Constants;
using licos_be.DTOs.Submission;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;

namespace Licos_BE_Test;

public class NO_08_SubmissionServiceVoteSubmissionTests
{
    [Fact]
    public async Task VoteSubmissionAsync_ValidLikeRequestWithoutExistingLike_CreatesLikeAndReturnsLikedResult()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var voterId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var participantId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(CreateUser(voterId, "ACTIVE"));
            seedContext.Users.Add(CreateUser(ownerId, "ACTIVE"));
            seedContext.Competitions.Add(CreateCompetition(competitionId));
            seedContext.CompetitionParticipants.Add(CreateParticipant(participantId, competitionId, ownerId));
            seedContext.Submissions.Add(CreateSubmission(submissionId, competitionId, participantId, ownerId));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);

        var dto = new VoteSubmissionRequestDto
        {
            Action = "LIKE"
        };

        // Act
        var result = await service.VoteSubmissionAsync(voterId, submissionId, dto);

        // Assert
        result.CompetitionId.Should().Be(competitionId);
        result.SubmissionId.Should().Be(submissionId);
        result.ActionResult.Should().Be("LIKED");
        result.IsLiked.Should().BeTrue();
        result.LikeCount.Should().Be(1);
        result.VotingOpenAt.Should().NotBeNull();
        result.VotingCloseAt.Should().NotBeNull();

        var savedLike = await context.SubmissionLikes.SingleAsync();
        savedLike.SubmissionId.Should().Be(submissionId);
        savedLike.CompetitionId.Should().Be(competitionId);
        savedLike.LikedByUserId.Should().Be(voterId);
        savedLike.IsActive.Should().BeTrue();
        savedLike.UnlikedAt.Should().BeNull();

        var savedAuditLog = await context.AuditLogs.SingleAsync();
        savedAuditLog.ActorUserId.Should().Be(voterId);
        savedAuditLog.ActionCode.Should().Be("SUBMISSION_LIKED");
        savedAuditLog.EntityTypeCode.Should().Be("SubmissionLike");
        savedAuditLog.EntityId.Should().Be(submissionId);
        savedAuditLog.CompetitionId.Should().Be(competitionId);
        savedAuditLog.DetailsJson.Should().Contain("LIKED");
    }

    [Fact]
    public async Task VoteSubmissionAsync_UserDoesNotExist_ThrowsNotFoundCompetitionServiceException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var unknownUserId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Submissions.Add(CreateSubmission(submissionId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);

        // Act
        Func<Task> act = () => service.VoteSubmissionAsync(unknownUserId, submissionId, new VoteSubmissionRequestDto());

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(404);
        exception.Which.Message.Should().Be("Người dùng này không tồn tại.");
    }

    [Fact]
    public async Task VoteSubmissionAsync_UserIsNotActive_ThrowsConflictCompetitionServiceException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(CreateUser(userId, "INACTIVE"));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);

        // Act
        Func<Task> act = () => service.VoteSubmissionAsync(userId, Guid.NewGuid(), new VoteSubmissionRequestDto());

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(409);
        exception.Which.Message.Should().Be("Chỉ những người dùng ACTIVE  mới có thể thích/bình chọn bài đăng.");
    }

    [Fact]
    public async Task VoteSubmissionAsync_SubmissionNotFound_ThrowsNotFoundCompetitionServiceException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(CreateUser(userId, "ACTIVE"));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);

        // Act
        Func<Task> act = () => service.VoteSubmissionAsync(userId, Guid.NewGuid(), new VoteSubmissionRequestDto());

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(404);
        exception.Which.Message.Should().Be("Không tìm thấy bài nộp.");
    }

    [Theory]
    [InlineData("DISQUALIFIED")]
    [InlineData("withdrawn")]
    public async Task VoteSubmissionAsync_SubmissionStatusNotEligible_ThrowsConflictCompetitionServiceException(string submissionStatus)
    {
        // Arrange
        var options = CreateNewContextOptions();
        var voterId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(CreateUser(voterId, "ACTIVE"));
            seedContext.Users.Add(CreateUser(ownerId, "ACTIVE"));
            seedContext.Submissions.Add(CreateSubmission(submissionId, competitionId, Guid.NewGuid(), ownerId, submissionStatus));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);

        // Act
        Func<Task> act = () => service.VoteSubmissionAsync(voterId, submissionId, new VoteSubmissionRequestDto());

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(409);
        exception.Which.Message.Should().Be("Bài dự thi này không đủ điều kiện để bình chọn.");
    }

    [Fact]
    public async Task VoteSubmissionAsync_CompetitionNotFound_ThrowsNotFoundCompetitionServiceException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var voterId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(CreateUser(voterId, "ACTIVE"));
            seedContext.Users.Add(CreateUser(ownerId, "ACTIVE"));
            seedContext.Submissions.Add(CreateSubmission(submissionId, competitionId, Guid.NewGuid(), ownerId));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);

        // Act
        Func<Task> act = () => service.VoteSubmissionAsync(voterId, submissionId, new VoteSubmissionRequestDto());

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(404);
        exception.Which.Message.Should().Be("Không tìm thấy Cuộc thi.");
    }

    [Fact]
    public async Task VoteSubmissionAsync_CompetitionClosed_ThrowsConflictCompetitionServiceException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var voterId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(CreateUser(voterId, "ACTIVE"));
            seedContext.Users.Add(CreateUser(ownerId, "ACTIVE"));
            seedContext.Competitions.Add(CreateCompetition(competitionId, CompetitionStatusCode.Closed));
            seedContext.Submissions.Add(CreateSubmission(submissionId, competitionId, Guid.NewGuid(), ownerId));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);

        // Act
        Func<Task> act = () => service.VoteSubmissionAsync(voterId, submissionId, new VoteSubmissionRequestDto());

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(409);
        exception.Which.Message.Should().Be("Cuộc thi đã đóng.");
    }

    [Fact]
    public async Task VoteSubmissionAsync_VotingWindowNotConfigured_ThrowsConflictCompetitionServiceException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var voterId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(CreateUser(voterId, "ACTIVE"));
            seedContext.Users.Add(CreateUser(ownerId, "ACTIVE"));
            seedContext.Competitions.Add(CreateCompetition(competitionId, withoutVotingWindow: true));
            seedContext.Submissions.Add(CreateSubmission(submissionId, competitionId, Guid.NewGuid(), ownerId));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);

        // Act
        Func<Task> act = () => service.VoteSubmissionAsync(voterId, submissionId, new VoteSubmissionRequestDto());

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(409);
        exception.Which.Message.Should().Be("Bình chọn chưa được thiết lập cho cuộc thi này.");
    }

    [Fact]
    public async Task VoteSubmissionAsync_VotingNotStarted_ThrowsConflictCompetitionServiceException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var voterId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(CreateUser(voterId, "ACTIVE"));
            seedContext.Users.Add(CreateUser(ownerId, "ACTIVE"));
            seedContext.Competitions.Add(CreateCompetition(competitionId, votingOpenAt: DateTime.UtcNow.AddHours(1), votingCloseAt: DateTime.UtcNow.AddHours(2)));
            seedContext.Submissions.Add(CreateSubmission(submissionId, competitionId, Guid.NewGuid(), ownerId));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);

        // Act
        Func<Task> act = () => service.VoteSubmissionAsync(voterId, submissionId, new VoteSubmissionRequestDto());

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(409);
        exception.Which.Message.Should().Be("Thời gian bỏ phiếu chưa bắt đầu.");
    }

    [Fact]
    public async Task VoteSubmissionAsync_VotingExpired_ThrowsConflictCompetitionServiceException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var voterId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(CreateUser(voterId, "ACTIVE"));
            seedContext.Users.Add(CreateUser(ownerId, "ACTIVE"));
            seedContext.Competitions.Add(CreateCompetition(competitionId, votingOpenAt: DateTime.UtcNow.AddHours(-2), votingCloseAt: DateTime.UtcNow.AddMinutes(-1)));
            seedContext.Submissions.Add(CreateSubmission(submissionId, competitionId, Guid.NewGuid(), ownerId));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);

        // Act
        Func<Task> act = () => service.VoteSubmissionAsync(voterId, submissionId, new VoteSubmissionRequestDto());

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(409);
        exception.Which.Message.Should().Be("Thời hạn bỏ phiếu đã hết.");
    }

    [Fact]
    public async Task VoteSubmissionAsync_UserVotesOwnIndividualSubmission_ThrowsConflictCompetitionServiceException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var participantId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(CreateUser(userId, "ACTIVE"));
            seedContext.Competitions.Add(CreateCompetition(competitionId));
            seedContext.CompetitionParticipants.Add(CreateParticipant(participantId, competitionId, userId));
            seedContext.Submissions.Add(CreateSubmission(submissionId, competitionId, participantId, userId));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);

        // Act
        Func<Task> act = () => service.VoteSubmissionAsync(userId, submissionId, new VoteSubmissionRequestDto { Action = "LIKE" });

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(409);
        exception.Which.Message.Should().Be("Bạn không thể thích bài đăng của chính mình.");
    }

    [Fact]
    public async Task VoteSubmissionAsync_UserVotesOwnTeamSubmission_ThrowsConflictCompetitionServiceException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var teamId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(CreateUser(userId, "ACTIVE"));
            seedContext.Competitions.Add(CreateCompetition(competitionId));
            seedContext.Teams.Add(CreateTeam(teamId, competitionId));
            seedContext.TeamMembers.Add(CreateTeamMember(teamId, userId, true));
            seedContext.Submissions.Add(CreateTeamSubmission(submissionId, competitionId, teamId, Guid.NewGuid()));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);

        // Act
        Func<Task> act = () => service.VoteSubmissionAsync(userId, submissionId, new VoteSubmissionRequestDto { Action = "LIKE" });

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(409);
        exception.Which.Message.Should().Be("Bạn không thể thích bài đăng của chính mình.");
    }

    [Fact]
    public async Task VoteSubmissionAsync_InvalidAction_ThrowsBadRequestCompetitionServiceException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var voterId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(CreateUser(voterId, "ACTIVE"));
            seedContext.Users.Add(CreateUser(ownerId, "ACTIVE"));
            seedContext.Competitions.Add(CreateCompetition(competitionId));
            seedContext.Submissions.Add(CreateSubmission(submissionId, competitionId, Guid.NewGuid(), ownerId));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);

        // Act
        Func<Task> act = () => service.VoteSubmissionAsync(voterId, submissionId, new VoteSubmissionRequestDto { Action = "invalid" });

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(400);
        exception.Which.Message.Should().Be("Hành động phải được TOGGLE, LIKE, or UNLIKE.");
    }

    [Fact]
    public async Task VoteSubmissionAsync_ExistingInactiveLikeAndActionLike_ReactivatesLikeAndReturnsLiked()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var voterId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var participantId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(CreateUser(voterId, "ACTIVE"));
            seedContext.Users.Add(CreateUser(ownerId, "ACTIVE"));
            seedContext.Competitions.Add(CreateCompetition(competitionId));
            seedContext.CompetitionParticipants.Add(CreateParticipant(participantId, competitionId, ownerId));
            seedContext.Submissions.Add(CreateSubmission(submissionId, competitionId, participantId, ownerId));
            seedContext.SubmissionLikes.Add(CreateLike(submissionId, competitionId, voterId, false));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);

        // Act
        var result = await service.VoteSubmissionAsync(voterId, submissionId, new VoteSubmissionRequestDto { Action = "LIKE" });

        // Assert
        result.ActionResult.Should().Be("LIKED");
        result.IsLiked.Should().BeTrue();

        var like = await context.SubmissionLikes.SingleAsync();
        like.IsActive.Should().BeTrue();
        like.UnlikedAt.Should().BeNull();

        var audit = await context.AuditLogs.SingleAsync();
        audit.ActionCode.Should().Be("SUBMISSION_LIKED");
    }

    [Fact]
    public async Task VoteSubmissionAsync_ExistingActiveLikeAndActionLike_ReturnsNoChangeAlreadyLiked()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var voterId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(CreateUser(voterId, "ACTIVE"));
            seedContext.Users.Add(CreateUser(ownerId, "ACTIVE"));
            seedContext.Competitions.Add(CreateCompetition(competitionId));
            seedContext.Submissions.Add(CreateSubmission(submissionId, competitionId, Guid.NewGuid(), ownerId));
            seedContext.SubmissionLikes.Add(CreateLike(submissionId, competitionId, voterId, true));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);

        // Act
        var result = await service.VoteSubmissionAsync(voterId, submissionId, new VoteSubmissionRequestDto { Action = "LIKE" });

        // Assert
        result.ActionResult.Should().Be("NO_CHANGE_ALREADY_LIKED");
        result.IsLiked.Should().BeTrue();
        result.LikeCount.Should().Be(1);

        var audit = await context.AuditLogs.SingleAsync();
        audit.ActionCode.Should().Be("SUBMISSION_VOTE_NO_CHANGE");
        audit.DetailsJson.Should().Contain("NO_CHANGE_ALREADY_LIKED");
    }

    [Fact]
    public async Task VoteSubmissionAsync_ExistingActiveLikeAndActionUnlike_UnlikesAndReturnsUnliked()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var voterId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(CreateUser(voterId, "ACTIVE"));
            seedContext.Users.Add(CreateUser(ownerId, "ACTIVE"));
            seedContext.Competitions.Add(CreateCompetition(competitionId));
            seedContext.Submissions.Add(CreateSubmission(submissionId, competitionId, Guid.NewGuid(), ownerId));
            seedContext.SubmissionLikes.Add(CreateLike(submissionId, competitionId, voterId, true));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);

        // Act
        var result = await service.VoteSubmissionAsync(voterId, submissionId, new VoteSubmissionRequestDto { Action = "UNLIKE" });

        // Assert
        result.ActionResult.Should().Be("UNLIKED");
        result.IsLiked.Should().BeFalse();
        result.LikeCount.Should().Be(0);

        var like = await context.SubmissionLikes.SingleAsync();
        like.IsActive.Should().BeFalse();
        like.UnlikedAt.Should().NotBeNull();

        var audit = await context.AuditLogs.SingleAsync();
        audit.ActionCode.Should().Be("SUBMISSION_UNLIKED");
    }

    [Fact]
    public async Task VoteSubmissionAsync_NoExistingLikeAndActionUnlike_ReturnsNoChangeAlreadyUnliked()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var voterId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(CreateUser(voterId, "ACTIVE"));
            seedContext.Users.Add(CreateUser(ownerId, "ACTIVE"));
            seedContext.Competitions.Add(CreateCompetition(competitionId));
            seedContext.Submissions.Add(CreateSubmission(submissionId, competitionId, Guid.NewGuid(), ownerId));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);

        // Act
        var result = await service.VoteSubmissionAsync(voterId, submissionId, new VoteSubmissionRequestDto { Action = "UNLIKE" });

        // Assert
        result.ActionResult.Should().Be("NO_CHANGE_ALREADY_UNLIKED");
        result.IsLiked.Should().BeFalse();
        result.LikeCount.Should().Be(0);

        var audit = await context.AuditLogs.SingleAsync();
        audit.ActionCode.Should().Be("SUBMISSION_VOTE_NO_CHANGE");
        audit.DetailsJson.Should().Contain("NO_CHANGE_ALREADY_UNLIKED");
    }

    [Fact]
    public async Task VoteSubmissionAsync_ExistingActiveLikeAndActionToggle_UnlikesSubmission()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var voterId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(CreateUser(voterId, "ACTIVE"));
            seedContext.Users.Add(CreateUser(ownerId, "ACTIVE"));
            seedContext.Competitions.Add(CreateCompetition(competitionId));
            seedContext.Submissions.Add(CreateSubmission(submissionId, competitionId, Guid.NewGuid(), ownerId));
            seedContext.SubmissionLikes.Add(CreateLike(submissionId, competitionId, voterId, true));
            await seedContext.SaveChangesAsync();
        }

        await using var context = new LicosDbContext(options);
        var service = new SubmissionService(context);

        // Act
        var result = await service.VoteSubmissionAsync(voterId, submissionId, new VoteSubmissionRequestDto { Action = null });

        // Assert
        result.ActionResult.Should().Be("UNLIKED");
        result.IsLiked.Should().BeFalse();
        result.LikeCount.Should().Be(0);
    }

    private static DbContextOptions<LicosDbContext> CreateNewContextOptions()
    {
        return new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .Options;
    }

    private static User CreateUser(Guid userId, string status)
    {
        return new User
        {
            UserId = userId,
            Email = $"{userId}@example.com",
            FullName = "Test User",
            Status = status,
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };
    }

    private static Competition CreateCompetition(
        Guid competitionId,
        string? statusCode = null,
        DateTime? votingOpenAt = null,
        DateTime? votingCloseAt = null,
        bool withoutVotingWindow = false)
    {
        var now = DateTime.UtcNow;

        return new Competition
        {
            CompetitionId = competitionId,
            CompetitionCode = Guid.NewGuid().ToString("N")[..8],
            Title = "Test Competition",
            SubmissionDriveUrl = "https://example.com/drive",
            StatusCode = statusCode ?? CompetitionStatusCode.Open,
            ParticipationModeCode = ParticipationMode.Any,
            EvaluationModeCode = "WEIGHTED",
            FundingSourceCode = "ORG",
            RegistrationOpenAt = now.AddDays(-7),
            RegistrationCloseAt = now.AddDays(-6),
            SubmissionOpenAt = now.AddDays(-5),
            SubmissionCloseAt = now.AddDays(1),
            VotingOpenAt = withoutVotingWindow ? null : votingOpenAt ?? now.AddHours(-1),
            VotingCloseAt = withoutVotingWindow ? null : votingCloseAt ?? now.AddHours(1),
            ExpectedResultsPublishedAt = now.AddDays(7),
            MentorReviewStatusCode = "NONE",
            CreatedByUserId = Guid.NewGuid(),
            CreatedAt = now,
            UpdatedAt = now,
            RowVersion = new byte[8]
        };
    }

    private static CompetitionParticipant CreateParticipant(Guid participantId, Guid competitionId, Guid userId)
    {
        return new CompetitionParticipant
        {
            ParticipantId = participantId,
            CompetitionId = competitionId,
            UserId = userId,
            RegistrationStatusCode = "APPROVED",
            RegisteredAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };
    }

    private static Submission CreateSubmission(
        Guid submissionId,
        Guid competitionId,
        Guid participantId,
        Guid ownerId,
        string statusCode = "SUBMITTED")
    {
        var now = DateTime.UtcNow;

        return new Submission
        {
            SubmissionId = submissionId,
            CompetitionId = competitionId,
            ParticipantId = participantId,
            TeamId = null,
            OwnerTypeCode = "INDIVIDUAL",
            Title = "Submission Title",
            StatusCode = statusCode,
            LastVersionNumber = 1,
            LatestSubmittedAt = now,
            CreatedByUserId = ownerId,
            CreatedAt = now,
            UpdatedAt = now,
            RowVersion = new byte[8]
        };
    }

    private static Submission CreateTeamSubmission(Guid submissionId, Guid competitionId, Guid teamId, Guid ownerId)
    {
        var now = DateTime.UtcNow;

        return new Submission
        {
            SubmissionId = submissionId,
            CompetitionId = competitionId,
            ParticipantId = null,
            TeamId = teamId,
            OwnerTypeCode = "TEAM",
            Title = "Team Submission",
            StatusCode = "SUBMITTED",
            LastVersionNumber = 1,
            LatestSubmittedAt = now,
            CreatedByUserId = ownerId,
            CreatedAt = now,
            UpdatedAt = now,
            RowVersion = new byte[8]
        };
    }

    private static SubmissionLike CreateLike(Guid submissionId, Guid competitionId, Guid likedByUserId, bool isActive)
    {
        return new SubmissionLike
        {
            SubmissionLikeId = Guid.NewGuid(),
            SubmissionId = submissionId,
            CompetitionId = competitionId,
            LikedByUserId = likedByUserId,
            IsActive = isActive,
            LikedAt = DateTime.UtcNow.AddMinutes(-5),
            UnlikedAt = isActive ? null : DateTime.UtcNow.AddMinutes(-1),
            CreatedAt = DateTime.UtcNow.AddMinutes(-5)
        };
    }

    private static Team CreateTeam(Guid teamId, Guid competitionId)
    {
        var now = DateTime.UtcNow;

        return new Team
        {
            TeamId = teamId,
            CompetitionId = competitionId,
            TeamName = "Team A",
            Status = 1,
            CreatedAt = now,
            UpdatedAt = now,
            RowVersion = new byte[8]
        };
    }

    private static TeamMember CreateTeamMember(Guid teamId, Guid userId, bool isLeader)
    {
        return new TeamMember
        {
            TeamId = teamId,
            UserId = userId,
            State = true,
            IsLeader = isLeader,
            JoinedAt = DateTime.UtcNow
        };
    }
}
