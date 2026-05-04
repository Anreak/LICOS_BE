using FluentAssertions;
using licos_be.Constants;
using licos_be.DTOs;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace Licos_BE_Test.Services;

public class NO_59_CompetitionServiceForceCloseAppealsProceedTests
{
    [Fact]
    public async Task ForceCloseAppealsForProceedAsync_MissingReason_ThrowsBadRequest()
    {
        var service = CreateService(out _, out _, out _);

        Func<Task> act = async () => await service.ForceCloseAppealsForProceedAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new CompetitionForceCloseAppealsProceedRequest { Reason = "   " },
            CancellationToken.None);

        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
    }

    [Fact]
    public async Task ForceCloseAppealsForProceedAsync_NotOwner_ThrowsForbidden()
    {
        var competitionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var service = CreateService(out var repositoryMock, out _, out _);
        repositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateAppealOpenCompetition(competitionId, ownerId, DateTime.UtcNow.AddHours(-2)));

        Func<Task> act = async () => await service.ForceCloseAppealsForProceedAsync(
            competitionId,
            actorId,
            new CompetitionForceCloseAppealsProceedRequest { Reason = "Need to proceed" },
            CancellationToken.None);

        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task ForceCloseAppealsForProceedAsync_StatusNotAppealOpen_ThrowsConflict()
    {
        var competitionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var service = CreateService(out var repositoryMock, out _, out _);
        repositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCompetition(competitionId, ownerId, "JUDGING", DateTime.UtcNow.AddHours(-1)));

        Func<Task> act = async () => await service.ForceCloseAppealsForProceedAsync(
            competitionId,
            ownerId,
            new CompetitionForceCloseAppealsProceedRequest { Reason = "Need to proceed" },
            CancellationToken.None);

        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task ForceCloseAppealsForProceedAsync_AppealDeadlineNotReached_ThrowsConflict()
    {
        var competitionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var service = CreateService(out var repositoryMock, out _, out _);
        repositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateAppealOpenCompetition(competitionId, ownerId, DateTime.UtcNow.AddHours(2)));

        Func<Task> act = async () => await service.ForceCloseAppealsForProceedAsync(
            competitionId,
            ownerId,
            new CompetitionForceCloseAppealsProceedRequest { Reason = "Need to proceed" },
            CancellationToken.None);

        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task ForceCloseAppealsForProceedAsync_NoUnresolvedAppeals_ThrowsConflict()
    {
        var competitionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var service = CreateService(out var repositoryMock, out _, out _);
        repositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateAppealOpenCompetition(competitionId, ownerId, DateTime.UtcNow.AddHours(-2)));
        repositoryMock
            .Setup(x => x.GetUnresolvedAppealCasesAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        Func<Task> act = async () => await service.ForceCloseAppealsForProceedAsync(
            competitionId,
            ownerId,
            new CompetitionForceCloseAppealsProceedRequest { Reason = "Need to proceed" },
            CancellationToken.None);

        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task ForceCloseAppealsForProceedAsync_ValidRequest_RejectsAppealsWritesAuditAndNotifies()
    {
        var competitionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var requesterA = Guid.NewGuid();
        var requesterB = Guid.NewGuid();
        var service = CreateService(out var repositoryMock, out var notificationServiceMock, out _);
        var competition = CreateAppealOpenCompetition(competitionId, ownerId, DateTime.UtcNow.AddHours(-3));
        var unresolvedAppeals = new List<AppealCase>
        {
            CreateAppealCase(competitionId, requesterA),
            CreateAppealCase(competitionId, requesterA),
            CreateAppealCase(competitionId, requesterB)
        };

        var capturedEvents = new List<AppealEvent>();
        AuditLog? capturedAuditLog = null;

        repositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);
        repositoryMock
            .Setup(x => x.GetUnresolvedAppealCasesAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(unresolvedAppeals);
        repositoryMock
            .Setup(x => x.AddAppealEvents(It.IsAny<IEnumerable<AppealEvent>>()))
            .Callback<IEnumerable<AppealEvent>>(events => capturedEvents.AddRange(events));
        repositoryMock
            .Setup(x => x.AddAuditLog(It.IsAny<AuditLog>()))
            .Callback<AuditLog>(log => capturedAuditLog = log);
        repositoryMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        notificationServiceMock
            .Setup(x => x.NotifyAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, string>>(),
                true))
            .Returns(Task.CompletedTask);

        var result = await service.ForceCloseAppealsForProceedAsync(
            competitionId,
            ownerId,
            new CompetitionForceCloseAppealsProceedRequest { Reason = "Manual close for demo" },
            CancellationToken.None);

        result.CompetitionId.Should().Be(competitionId);
        result.PreviousStatus.Should().Be("APPEAL_OPEN");
        result.ForceClosedAppealCount.Should().Be(3);

        unresolvedAppeals.Should().OnlyContain(x => x.StatusCode == "REJECTED");
        unresolvedAppeals.Should().OnlyContain(x => x.ResolutionSummary!.Contains("Manual close for demo"));
        unresolvedAppeals.Should().OnlyContain(x => x.ResolvedAt.HasValue && x.ClosedAt.HasValue);

        capturedEvents.Should().HaveCount(3);
        capturedEvents.Should().OnlyContain(x => x.EventTypeCode == "REJECTED");
        capturedAuditLog.Should().NotBeNull();
        capturedAuditLog!.ActionCode.Should().Be("COMPETITION_APPEALS_FORCE_CLOSED");

        repositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        notificationServiceMock.Verify(
            x => x.NotifyAsync(
                It.IsAny<Guid>(),
                NotificationTypes.SystemAlert,
                It.IsAny<Dictionary<string, string>>(),
                true),
            Times.Exactly(2));
    }

    private static CompetitionService CreateService(
        out Mock<ICompetitionRepository> competitionRepositoryMock,
        out Mock<INotificationService> notificationServiceMock,
        out Mock<IParticipantRepository> participantRepositoryMock)
    {
        competitionRepositoryMock = new Mock<ICompetitionRepository>();
        notificationServiceMock = new Mock<INotificationService>();
        participantRepositoryMock = new Mock<IParticipantRepository>();
        var loggerMock = new Mock<ILogger<CompetitionService>>();
        var teamServiceMock = new Mock<ITeamService>();
        var mediaServiceMock = new Mock<IMediaService>();

        return new CompetitionService(
            competitionRepositoryMock.Object,
            participantRepositoryMock.Object,
            notificationServiceMock.Object,
            loggerMock.Object,
            teamServiceMock.Object,
            mediaServiceMock.Object);
    }

    private static Competition CreateAppealOpenCompetition(Guid competitionId, Guid ownerId, DateTime appealCloseAtUtc)
    {
        return CreateCompetition(competitionId, ownerId, "APPEAL_OPEN", appealCloseAtUtc);
    }

    private static Competition CreateCompetition(
        Guid competitionId,
        Guid ownerId,
        string statusCode,
        DateTime appealCloseAtUtc)
    {
        var now = DateTime.UtcNow;
        return new Competition
        {
            CompetitionId = competitionId,
            CompetitionCode = "COMP-APPEAL-01",
            Title = "Appeal Competition",
            Summary = "Summary",
            Description = "Description",
            RulesText = "Rules",
            SubmissionDriveUrl = "https://example.com/drive",
            StatusCode = statusCode,
            ParticipationModeCode = "TEAM",
            EvaluationModeCode = "WEIGHTED",
            FundingSourceCode = "LAB",
            TotalBudgetVnd = 1000000m,
            OrganizerWeightPct = 60m,
            LikeWeightPct = 40m,
            RegistrationOpenAt = now.AddDays(-20),
            RegistrationCloseAt = now.AddDays(-15),
            SubmissionOpenAt = now.AddDays(-14),
            SubmissionCloseAt = now.AddDays(-10),
            ExpectedResultsPublishedAt = now.AddDays(-8),
            ResultsPublishedAt = now.AddDays(-7),
            AppealCloseAt = appealCloseAtUtc,
            MentorReviewStatusCode = "APPROVED",
            CreatedByUserId = ownerId,
            CreatedAt = now.AddDays(-30),
            UpdatedAt = now.AddDays(-1),
            RowVersion = [1, 2, 3]
        };
    }

    private static AppealCase CreateAppealCase(Guid competitionId, Guid requesterId)
    {
        var now = DateTime.UtcNow;
        return new AppealCase
        {
            AppealCaseId = Guid.NewGuid(),
            CompetitionId = competitionId,
            SubmissionId = Guid.NewGuid(),
            RequesterUserId = requesterId,
            DirectConversationId = Guid.NewGuid(),
            StatusCode = "PENDING",
            SubmittedAt = now.AddDays(-3),
            AppealReason = "Please review score.",
            CreatedAt = now.AddDays(-3),
            UpdatedAt = now.AddDays(-2),
            TotalJudgesRequired = 1,
            TotalJudgesResponded = 0,
            OldFinalScore = 70m,
            RowVersion = [1, 2, 3]
        };
    }
}
