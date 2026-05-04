using System.Text.Json;
using FluentAssertions;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Licos_BE_Test.Services;

public class NO_59_CompetitionServiceMentorContinueTimelineShiftTests
{
    [Fact]
    public async Task MentorContinueAsync_WhenPausedAtExists_ShiftsOnlyPlanningFieldsAfterPausedAt()
    {
        var service = CreateService(out var competitionRepositoryMock);
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;

        var pausedAt = DateTime.UtcNow.AddHours(-3);
        var competition = CreatePausedCompetition(competitionId, pausedAt, "JUDGING");
        competition.RegistrationOpenAt = pausedAt.AddHours(-2);
        competition.RegistrationCloseAt = pausedAt.AddMinutes(10);
        competition.SubmissionOpenAt = pausedAt.AddHours(1);
        competition.SubmissionCloseAt = pausedAt.AddHours(2);
        competition.ExpectedResultsPublishedAt = pausedAt.AddHours(4);
        competition.VotingOpenAt = pausedAt.AddHours(5);
        competition.VotingCloseAt = pausedAt.AddHours(6);

        var oldRegistrationOpenAt = competition.RegistrationOpenAt;
        var oldRegistrationCloseAt = competition.RegistrationCloseAt;
        var oldSubmissionOpenAt = competition.SubmissionOpenAt;
        var oldSubmissionCloseAt = competition.SubmissionCloseAt;
        var oldExpectedResultsPublishedAt = competition.ExpectedResultsPublishedAt;
        var oldVotingOpenAt = competition.VotingOpenAt;
        var oldVotingCloseAt = competition.VotingCloseAt;

        AuditLog? capturedAuditLog = null;
        competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, cancellationToken))
            .ReturnsAsync(competition);
        competitionRepositoryMock
            .Setup(x => x.GetActiveOrganizerUserIdsAsync(cancellationToken))
            .ReturnsAsync([]);
        competitionRepositoryMock
            .Setup(x => x.GetActiveParticipantUserIdsAsync(competitionId, cancellationToken))
            .ReturnsAsync([]);
        competitionRepositoryMock
            .Setup(x => x.AddAuditLog(It.IsAny<AuditLog>()))
            .Callback<AuditLog>(auditLog => capturedAuditLog = auditLog);
        competitionRepositoryMock
            .Setup(x => x.SaveChangesAsync(cancellationToken))
            .Returns(Task.CompletedTask);

        var result = await service.MentorContinueAsync(
            competitionId,
            currentUserId,
            note: "resume",
            cancellationToken);

        result.StatusCode.Should().Be("JUDGING");
        result.PreviousStatusCode.Should().BeNull();
        competition.StatusCode.Should().Be("JUDGING");
        competition.PreviousStatusCode.Should().BeNull();
        competition.PausedAt.Should().BeNull();
        competition.PausedByUserId.Should().BeNull();
        competition.PauseReason.Should().BeNull();
        competition.RegistrationOpenAt.Should().Be(oldRegistrationOpenAt);

        var deltaRegistrationClose = competition.RegistrationCloseAt - oldRegistrationCloseAt;
        var deltaSubmissionOpen = competition.SubmissionOpenAt - oldSubmissionOpenAt;
        var deltaSubmissionClose = competition.SubmissionCloseAt - oldSubmissionCloseAt;
        var deltaExpectedResults = competition.ExpectedResultsPublishedAt - oldExpectedResultsPublishedAt;
        var deltaVotingOpen = competition.VotingOpenAt!.Value - oldVotingOpenAt!.Value;
        var deltaVotingClose = competition.VotingCloseAt!.Value - oldVotingCloseAt!.Value;

        deltaRegistrationClose.Should().BePositive();
        deltaSubmissionOpen.Should().Be(deltaRegistrationClose);
        deltaSubmissionClose.Should().Be(deltaRegistrationClose);
        deltaExpectedResults.Should().Be(deltaRegistrationClose);
        deltaVotingOpen.Should().Be(deltaRegistrationClose);
        deltaVotingClose.Should().Be(deltaRegistrationClose);

        competitionRepositoryMock.Verify(x => x.SaveChangesAsync(cancellationToken), Times.Once);
        capturedAuditLog.Should().NotBeNull();
        capturedAuditLog!.ActionCode.Should().Be("COMPETITION_MENTOR_RESUMED");
        using var document = JsonDocument.Parse(capturedAuditLog.DetailsJson!);
        document.RootElement.GetProperty("TimelineShiftApplied").GetBoolean().Should().BeTrue();
        document.RootElement.GetProperty("PauseDurationSeconds").GetInt64().Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task MentorContinueAsync_WhenPausedAtMissing_ResumesWithoutTimelineShift()
    {
        var service = CreateService(out var competitionRepositoryMock);
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;

        var competition = CreatePausedCompetition(competitionId, pausedAt: null, "SUBMISSION_OPEN");
        var oldRegistrationCloseAt = competition.RegistrationCloseAt;
        var oldSubmissionOpenAt = competition.SubmissionOpenAt;
        var oldSubmissionCloseAt = competition.SubmissionCloseAt;
        var oldExpectedResultsPublishedAt = competition.ExpectedResultsPublishedAt;
        var oldVotingOpenAt = competition.VotingOpenAt;
        var oldVotingCloseAt = competition.VotingCloseAt;

        AuditLog? capturedAuditLog = null;
        competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, cancellationToken))
            .ReturnsAsync(competition);
        competitionRepositoryMock
            .Setup(x => x.GetActiveOrganizerUserIdsAsync(cancellationToken))
            .ReturnsAsync([]);
        competitionRepositoryMock
            .Setup(x => x.GetActiveParticipantUserIdsAsync(competitionId, cancellationToken))
            .ReturnsAsync([]);
        competitionRepositoryMock
            .Setup(x => x.AddAuditLog(It.IsAny<AuditLog>()))
            .Callback<AuditLog>(auditLog => capturedAuditLog = auditLog);
        competitionRepositoryMock
            .Setup(x => x.SaveChangesAsync(cancellationToken))
            .Returns(Task.CompletedTask);

        var result = await service.MentorContinueAsync(
            competitionId,
            currentUserId,
            note: null,
            cancellationToken);

        result.StatusCode.Should().Be("SUBMISSION_OPEN");
        competition.RegistrationCloseAt.Should().Be(oldRegistrationCloseAt);
        competition.SubmissionOpenAt.Should().Be(oldSubmissionOpenAt);
        competition.SubmissionCloseAt.Should().Be(oldSubmissionCloseAt);
        competition.ExpectedResultsPublishedAt.Should().Be(oldExpectedResultsPublishedAt);
        competition.VotingOpenAt.Should().Be(oldVotingOpenAt);
        competition.VotingCloseAt.Should().Be(oldVotingCloseAt);

        capturedAuditLog.Should().NotBeNull();
        using var document = JsonDocument.Parse(capturedAuditLog!.DetailsJson!);
        document.RootElement.GetProperty("TimelineShiftApplied").GetBoolean().Should().BeFalse();
        document.RootElement.GetProperty("PauseDurationSeconds").GetInt64().Should().Be(0);
    }

    [Fact]
    public async Task MentorContinueAsync_WhenPreviousStatusMissing_ThrowsConflict()
    {
        var service = CreateService(out var competitionRepositoryMock);
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;

        var competition = CreatePausedCompetition(competitionId, DateTime.UtcNow.AddMinutes(-30), previousStatusCode: null);
        competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, cancellationToken))
            .ReturnsAsync(competition);

        Func<Task> act = async () => await service.MentorContinueAsync(
            competitionId,
            currentUserId,
            note: null,
            cancellationToken);

        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        competitionRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MentorContinueAsync_WhenStatusIsNotPaused_ThrowsConflict()
    {
        var service = CreateService(out var competitionRepositoryMock);
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;

        var competition = CreatePausedCompetition(competitionId, DateTime.UtcNow.AddMinutes(-30), "SUBMISSION_OPEN");
        competition.StatusCode = "SUBMISSION_OPEN";
        competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, cancellationToken))
            .ReturnsAsync(competition);

        Func<Task> act = async () => await service.MentorContinueAsync(
            competitionId,
            currentUserId,
            note: null,
            cancellationToken);

        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        competitionRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private static CompetitionService CreateService(out Mock<ICompetitionRepository> competitionRepositoryMock)
    {
        competitionRepositoryMock = new Mock<ICompetitionRepository>();
        var notificationServiceMock = new Mock<INotificationService>();
        var participantRepositoryMock = new Mock<IParticipantRepository>();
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

    private static Competition CreatePausedCompetition(
        Guid competitionId,
        DateTime? pausedAt,
        string? previousStatusCode)
    {
        return new Competition
        {
            CompetitionId = competitionId,
            CompetitionCode = "COMP-MEN-02",
            Title = "Monitor timeline shift",
            Summary = "Summary",
            Description = "Description",
            RulesText = "Rules",
            SubmissionDriveUrl = "https://example.com/drive",
            StatusCode = "PAUSED",
            PreviousStatusCode = previousStatusCode,
            ParticipationModeCode = "INDIVIDUAL",
            EvaluationModeCode = "LIKE_ONLY",
            FundingSourceCode = "LAB",
            TotalBudgetVnd = 1000000m,
            OrganizerWeightPct = 0m,
            LikeWeightPct = 100m,
            RegistrationOpenAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            RegistrationCloseAt = new DateTime(2024, 1, 2, 0, 0, 0, DateTimeKind.Utc),
            SubmissionOpenAt = new DateTime(2024, 1, 3, 0, 0, 0, DateTimeKind.Utc),
            SubmissionCloseAt = new DateTime(2024, 1, 4, 0, 0, 0, DateTimeKind.Utc),
            ExpectedResultsPublishedAt = new DateTime(2024, 1, 5, 0, 0, 0, DateTimeKind.Utc),
            VotingOpenAt = new DateTime(2024, 1, 6, 0, 0, 0, DateTimeKind.Utc),
            VotingCloseAt = new DateTime(2024, 1, 7, 0, 0, 0, DateTimeKind.Utc),
            AppealReceptionDays = 7,
            PausedAt = pausedAt,
            PausedByUserId = Guid.NewGuid(),
            PauseReason = "pause reason",
            CreatedByUserId = Guid.NewGuid(),
            CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            RowVersion = [1, 2, 3]
        };
    }
}
