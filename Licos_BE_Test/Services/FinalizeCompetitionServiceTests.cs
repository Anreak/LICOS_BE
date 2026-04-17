using FluentAssertions;
using licos_be.Constants;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Models;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Licos_BE_Test.Services;

public class FinalizeCompetitionServiceTests
{
    private static DbContextOptions<LicosDbContext> CreateNewContextOptions()
    {
        return new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
    }

    [Fact]
    public async Task GetFinalizeCompetitionPreviewAsync_NotOwner_ThrowsUnauthorizedAccessException()
    {
        var options = CreateNewContextOptions();
        var competitionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();

        using (var context = new LicosDbContext(options))
        {
            context.Competitions.Add(MakeCompetition(competitionId, ownerId));
            await context.SaveChangesAsync();
        }

        using (var context = new LicosDbContext(options))
        {
            var service = CreateService(context);

            Func<Task> act = async () => await service.GetFinalizeCompetitionPreviewAsync(competitionId, otherUserId);

            await act.Should().ThrowAsync<UnauthorizedAccessException>();
        }
    }

    [Fact]
    public async Task GetFinalizeCompetitionPreviewAsync_WithOpenWorkflow_ReturnsAggregatesAndBlockingReasons()
    {
        var options = CreateNewContextOptions();
        var competitionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var participantId1 = Guid.NewGuid();
        var participantId2 = Guid.NewGuid();
        var participantId3 = Guid.NewGuid();
        var submissionId1 = Guid.NewGuid();
        var submissionId2 = Guid.NewGuid();
        var versionId1 = Guid.NewGuid();
        var versionId2 = Guid.NewGuid();

        using (var context = new LicosDbContext(options))
        {
            context.Competitions.Add(MakeCompetition(
                competitionId,
                ownerId,
                statusCode: CompetitionStatusCode.Open,
                submissionCloseAt: DateTime.UtcNow.AddDays(2),
                votingCloseAt: DateTime.UtcNow.AddDays(1)));

            context.CompetitionParticipants.AddRange(
                MakeParticipant(competitionId, participantId1),
                MakeParticipant(competitionId, participantId2),
                MakeParticipant(competitionId, participantId3));

            context.Submissions.AddRange(
                MakeSubmission(submissionId1, competitionId, participantId1, versionId1),
                MakeSubmission(submissionId2, competitionId, participantId2, versionId2, withdrawnAt: DateTime.UtcNow));

            context.JudgeScoreSheets.Add(new JudgeScoreSheet
            {
                JudgeScoreSheetId = Guid.NewGuid(),
                CompetitionId = competitionId,
                SubmissionId = submissionId1,
                ScoredVersionId = versionId1,
                JudgeUserId = Guid.NewGuid(),
                RawTotalScore = 15,
                NormalizedScore = 80,
                IsFinalized = true,
                FinalizedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                RowVersion = new byte[8]
            });

            context.SubmissionLikes.AddRange(
                MakeLike(competitionId, submissionId1, Guid.NewGuid()),
                MakeLike(competitionId, submissionId1, Guid.NewGuid()),
                MakeLike(competitionId, submissionId2, Guid.NewGuid()));

            await context.SaveChangesAsync();
        }

        using (var context = new LicosDbContext(options))
        {
            var service = CreateService(context);

            var result = await service.GetFinalizeCompetitionPreviewAsync(competitionId, ownerId);

            result.Competition.Title.Should().Be("Finalize Test Competition");
            result.Participation.TotalParticipants.Should().Be(3);
            result.Participation.ParticipationRate.Should().BeApproximately(66.67, 0.01);
            result.Submission.TotalSubmissions.Should().Be(2);
            result.Submission.ValidSubmissions.Should().Be(1);
            result.Scoring.GradedSubmissions.Should().Be(1);
            result.Scoring.UngradedSubmissions.Should().Be(1);
            result.Scoring.CompletionRate.Should().Be(50);
            result.Voting.TotalVotes.Should().Be(3);
            result.Voting.UniqueVoters.Should().Be(3);
            result.Result.IsPublished.Should().BeFalse();
            result.Finalization.CanFinalize.Should().BeFalse();
            result.Finalization.BlockingReasons.Should().Contain("Submission vẫn còn mở");
            result.Finalization.BlockingReasons.Should().Contain("Voting vẫn còn mở");
            result.Finalization.BlockingReasons.Should().Contain("Kết quả chưa được công bố");
        }
    }

    [Fact]
    public async Task FinalizeAsync_WithBlockingReasons_ThrowsInvalidOperationException()
    {
        var options = CreateNewContextOptions();
        var competitionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();

        using (var context = new LicosDbContext(options))
        {
            context.Competitions.Add(MakeCompetition(
                competitionId,
                ownerId,
                statusCode: CompetitionStatusCode.Open,
                submissionCloseAt: DateTime.UtcNow.AddDays(2),
                votingCloseAt: DateTime.UtcNow.AddDays(2)));
            await context.SaveChangesAsync();
        }

        using (var context = new LicosDbContext(options))
        {
            var repoMock = new Mock<IFinalizeRepository>();
            repoMock.Setup(x => x.GetByIdAsync(competitionId))
                .ReturnsAsync(await context.Competitions.FirstAsync(x => x.CompetitionId == competitionId));

            var service = CreateService(context, repoMock);

            Func<Task> act = async () => await service.FinalizeAsync(competitionId, ownerId);

            var ex = await act.Should().ThrowAsync<InvalidOperationException>();
            ex.Which.Message.Should().Contain("Submission vẫn còn mở");
            ex.Which.Message.Should().Contain("Voting vẫn còn mở");
            ex.Which.Message.Should().Contain("Kết quả chưa được công bố");
        }
    }

    [Fact]
    public async Task FinalizeAsync_NotOwner_ThrowsUnauthorizedAccessException()
    {
        var options = CreateNewContextOptions();
        var competitionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();

        using (var context = new LicosDbContext(options))
        {
            context.Competitions.Add(MakeCompetition(
                competitionId,
                ownerId,
                statusCode: CompetitionStatusCode.StatusResultsPublished,
                submissionCloseAt: DateTime.UtcNow.AddDays(-3),
                votingCloseAt: DateTime.UtcNow.AddDays(-2),
                appealCloseAt: DateTime.UtcNow.AddDays(-1)));

            await context.SaveChangesAsync();
        }

        using (var context = new LicosDbContext(options))
        {
            var repoMock = new Mock<IFinalizeRepository>();
            repoMock.Setup(x => x.GetByIdAsync(competitionId))
                .ReturnsAsync(await context.Competitions.FirstAsync(x => x.CompetitionId == competitionId));

            var service = CreateService(context, repoMock);

            Func<Task> act = async () => await service.FinalizeAsync(competitionId, otherUserId);

            await act.Should().ThrowAsync<UnauthorizedAccessException>();
        }
    }

    [Fact]
    public async Task FinalizeAsync_AlreadyClosed_ThrowsInvalidOperationException()
    {
        var options = CreateNewContextOptions();
        var competitionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();

        using (var context = new LicosDbContext(options))
        {
            context.Competitions.Add(MakeCompetition(
                competitionId,
                ownerId,
                statusCode: CompetitionStatusCode.Closed,
                submissionCloseAt: DateTime.UtcNow.AddDays(-3),
                votingCloseAt: DateTime.UtcNow.AddDays(-2),
                appealCloseAt: DateTime.UtcNow.AddDays(-1)));
            await context.SaveChangesAsync();
        }

        using (var context = new LicosDbContext(options))
        {
            var repoMock = new Mock<IFinalizeRepository>();
            repoMock.Setup(x => x.GetByIdAsync(competitionId))
                .ReturnsAsync(await context.Competitions.FirstAsync(x => x.CompetitionId == competitionId));

            var service = CreateService(context, repoMock);

            Func<Task> act = async () => await service.FinalizeAsync(competitionId, ownerId);

            var ex = await act.Should().ThrowAsync<InvalidOperationException>();
            ex.Which.Message.Should().Contain("Cuộc thi đã được hoàn tất.");
        }
    }

    private static FinalizeCompetitionService CreateService(
        LicosDbContext context,
        Mock<IFinalizeRepository>? repoMock = null,
        Mock<ILogger<FinalizeCompetitionService>>? loggerMock = null,
        Mock<INotificationService>? notificationServiceMock = null)
    {
        return new FinalizeCompetitionService(
            context,
            (repoMock ?? new Mock<IFinalizeRepository>()).Object,
            (loggerMock ?? new Mock<ILogger<FinalizeCompetitionService>>()).Object,
            (notificationServiceMock ?? new Mock<INotificationService>()).Object);
    }

    private static Competition MakeCompetition(
        Guid competitionId,
        Guid ownerId,
        string statusCode = CompetitionStatusCode.Open,
        DateTime? submissionCloseAt = null,
        DateTime? votingCloseAt = null,
        DateTime? appealCloseAt = null)
    {
        return new Competition
        {
            CompetitionId = competitionId,
            CompetitionCode = $"COMP-{competitionId.ToString("N")[..8]}",
            Title = "Finalize Test Competition",
            CreatedByUserId = ownerId,
            StatusCode = statusCode,
            ParticipationModeCode = "INDIVIDUAL",
            EvaluationModeCode = EvaluationMode.WEIGHTED,
            OrganizerWeightPct = 70,
            LikeWeightPct = 30,
            RegistrationOpenAt = DateTime.UtcNow.AddDays(-10),
            RegistrationCloseAt = DateTime.UtcNow.AddDays(-8),
            SubmissionOpenAt = DateTime.UtcNow.AddDays(-7),
            SubmissionCloseAt = submissionCloseAt ?? DateTime.UtcNow.AddDays(-1),
            VotingCloseAt = votingCloseAt,
            ResultsPublishedAt = statusCode == CompetitionStatusCode.StatusResultsPublished ? DateTime.UtcNow.AddHours(-1) : null,
            AppealCloseAt = appealCloseAt,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };
    }

    private static CompetitionParticipant MakeParticipant(Guid competitionId, Guid userId)
    {
        return new CompetitionParticipant
        {
            ParticipantId = Guid.NewGuid(),
            CompetitionId = competitionId,
            UserId = userId,
            RegistrationStatusCode = "REGISTERED",
            RegisteredAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };
    }

    private static Submission MakeSubmission(
        Guid submissionId,
        Guid competitionId,
        Guid createdByUserId,
        Guid versionId,
        DateTime? withdrawnAt = null,
        string? disqualifiedReason = null)
    {
        return new Submission
        {
            SubmissionId = submissionId,
            CompetitionId = competitionId,
            OwnerTypeCode = "INDIVIDUAL",
            Title = "Submission",
            StatusCode = SubmissionStatus.Submitted,
            LastVersionNumber = 1,
            CreatedByUserId = createdByUserId,
            WithdrawnAt = withdrawnAt,
            DisqualifiedReason = disqualifiedReason,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            RowVersion = new byte[8],
            SubmissionVersions = new List<SubmissionVersion>
            {
                MakeVersion(versionId, submissionId, createdByUserId)
            }
        };
    }

    private static SubmissionVersion MakeVersion(Guid versionId, Guid submissionId, Guid userId)
    {
        return new SubmissionVersion
        {
            SubmissionVersionId = versionId,
            SubmissionId = submissionId,
            VersionNumber = 1,
            SubmittedByUserId = userId,
            SubmittedAt = DateTime.UtcNow,
            Title = "Submission v1",
            Summary = "Summary",
            ArtifactPath = "/artifact.zip",
            SourceCodeUrl = "https://example.com/source",
            DemoUrl = "https://example.com/demo",
            IsValid = true,
            IsLate = false,
            CreatedAt = DateTime.UtcNow
        };
    }

    private static SubmissionLike MakeLike(Guid competitionId, Guid submissionId, Guid likedByUserId)
    {
        return new SubmissionLike
        {
            SubmissionLikeId = Guid.NewGuid(),
            CompetitionId = competitionId,
            SubmissionId = submissionId,
            LikedByUserId = likedByUserId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            LikedAt = DateTime.UtcNow
        };
    }
}
