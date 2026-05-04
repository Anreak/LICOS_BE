using System.Linq;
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

namespace Licos_BE_Test.Services;

public class NO_36_CompetitionServiceDeleteOrCancelTests
{
    private readonly Mock<ICompetitionRepository> _competitionRepositoryMock;
    private readonly Mock<IParticipantRepository> _participantRepositoryMock;
    private readonly Mock<INotificationService> _notificationServiceMock;
    private readonly Mock<ILogger<CompetitionService>> _loggerMock;
    private readonly Mock<ITeamService> _teamServiceMock;
    private readonly Mock<IMediaService> _mediaServiceMock;
    private readonly CompetitionService _service;

    public NO_36_CompetitionServiceDeleteOrCancelTests()
    {
        _competitionRepositoryMock = new Mock<ICompetitionRepository>();
        _participantRepositoryMock = new Mock<IParticipantRepository>();
        _notificationServiceMock = new Mock<INotificationService>();
        _loggerMock = new Mock<ILogger<CompetitionService>>();
        _teamServiceMock = new Mock<ITeamService>();
        _mediaServiceMock = new Mock<IMediaService>();

        _service = new CompetitionService(
            _competitionRepositoryMock.Object,
            _participantRepositoryMock.Object,
            _notificationServiceMock.Object,
            _loggerMock.Object,
            _teamServiceMock.Object,
            _mediaServiceMock.Object);
    }

    [Fact]
    public async Task DeleteOrCancelAsync_WhenCompetitionDoesNotExist_ThrowsNotFoundException()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;

        _competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, cancellationToken))
            .ReturnsAsync((Competition?)null);

        // Act
        Func<Task> act = () => _service.DeleteOrCancelAsync(competitionId, currentUserId, cancellationToken);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        _competitionRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _competitionRepositoryMock.Verify(x => x.RemoveCompetition(It.IsAny<Competition>()), Times.Never);
        _competitionRepositoryMock.Verify(x => x.AddAuditLog(It.IsAny<AuditLog>()), Times.Never);
    }

    [Fact]
    public async Task DeleteOrCancelAsync_WhenCompetitionIsDraft_DeletesCompetitionAndWritesAuditLog()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;
        var competition = CreateCompetition(competitionId, "DRAFT", "NOT_REQUESTED");
        AuditLog? capturedAuditLog = null;

        _competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, cancellationToken))
            .ReturnsAsync(competition);
        _competitionRepositoryMock
            .Setup(x => x.AddAuditLog(It.IsAny<AuditLog>()))
            .Callback<AuditLog>(auditLog => capturedAuditLog = auditLog);
        _competitionRepositoryMock
            .Setup(x => x.SaveChangesAsync(cancellationToken))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _service.DeleteOrCancelAsync(competitionId, currentUserId, cancellationToken);

        // Assert
        result.IsDeleted.Should().BeTrue();
        result.Competition.Should().BeNull();
        _competitionRepositoryMock.Verify(
            x => x.RemoveOrganizerJudgeAssignments(It.IsAny<IEnumerable<CompetitionOrganizerJudge>>()),
            Times.Never);
        _competitionRepositoryMock.Verify(x => x.RemoveCompetition(competition), Times.Once);
        _competitionRepositoryMock.Verify(x => x.SaveChangesAsync(cancellationToken), Times.Once);
        _competitionRepositoryMock.Verify(x => x.AddAuditLog(It.IsAny<AuditLog>()), Times.Once);
        capturedAuditLog.Should().NotBeNull();
        capturedAuditLog!.ActionCode.Should().Be("COMPETITION_DRAFT_DELETED");
        capturedAuditLog.ActorUserId.Should().Be(currentUserId);
        capturedAuditLog.EntityId.Should().Be(competitionId);
        capturedAuditLog.CompetitionId.Should().BeNull();
        capturedAuditLog.EntityTypeCode.Should().Be("Competition");
        capturedAuditLog.DetailsJson.Should().Contain("DRAFT");
    }

    [Fact]
    public async Task DeleteOrCancelAsync_WhenDraftHasOrganizerJudgeAssignments_RemovesAssignmentsBeforeDelete()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;
        var competition = CreateCompetition(competitionId, "DRAFT", "NOT_REQUESTED");
        competition.CompetitionOrganizerJudges =
        [
            new CompetitionOrganizerJudge
            {
                CompetitionOrganizerJudgeId = Guid.NewGuid(),
                CompetitionId = competitionId,
                OrganizerUserId = Guid.NewGuid(),
                AssignedByUserId = currentUserId,
                AssignedAt = DateTime.UtcNow
            }
        ];

        var callSequence = new MockSequence();
        _competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, cancellationToken))
            .ReturnsAsync(competition);
        _competitionRepositoryMock
            .InSequence(callSequence)
            .Setup(x => x.RemoveOrganizerJudgeAssignments(
                It.Is<IEnumerable<CompetitionOrganizerJudge>>(rows => rows.Count() == 1)));
        _competitionRepositoryMock
            .InSequence(callSequence)
            .Setup(x => x.RemoveCompetition(competition));
        _competitionRepositoryMock
            .Setup(x => x.AddAuditLog(It.IsAny<AuditLog>()));
        _competitionRepositoryMock
            .Setup(x => x.SaveChangesAsync(cancellationToken))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _service.DeleteOrCancelAsync(competitionId, currentUserId, cancellationToken);

        // Assert
        result.IsDeleted.Should().BeTrue();
        result.Competition.Should().BeNull();
        _competitionRepositoryMock.Verify(
            x => x.RemoveOrganizerJudgeAssignments(It.IsAny<IEnumerable<CompetitionOrganizerJudge>>()),
            Times.Once);
        _competitionRepositoryMock.Verify(x => x.RemoveCompetition(competition), Times.Once);
        _competitionRepositoryMock.Verify(x => x.SaveChangesAsync(cancellationToken), Times.Once);
    }

    [Fact]
    public async Task DeleteOrCancelAsync_WhenCompetitionIsTerminal_ThrowsConflictException()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;
        var competition = CreateCompetition(competitionId, "CLOSED", "APPROVED");

        _competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, cancellationToken))
            .ReturnsAsync(competition);

        // Act
        Func<Task> act = () => _service.DeleteOrCancelAsync(competitionId, currentUserId, cancellationToken);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        exception.Which.Message.Should().Be("Các cuộc thi đã đóng hoặc bị hủy không thể hủy bỏ.");
        _competitionRepositoryMock.Verify(x => x.RemoveCompetition(It.IsAny<Competition>()), Times.Never);
        _competitionRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _competitionRepositoryMock.Verify(x => x.AddAuditLog(It.IsAny<AuditLog>()), Times.Never);
    }

    [Fact]
    public async Task DeleteOrCancelAsync_WhenCompetitionIsActive_CancelsCompetitionAndReturnsMappedResponse()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;
        var competition = CreateCompetition(competitionId, "IN_PROGRESS", "PENDING");
        AuditLog? capturedAuditLog = null;

        _competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, cancellationToken))
            .ReturnsAsync(competition);
        _competitionRepositoryMock
            .Setup(x => x.AddAuditLog(It.IsAny<AuditLog>()))
            .Callback<AuditLog>(auditLog => capturedAuditLog = auditLog);
        _competitionRepositoryMock
            .Setup(x => x.SaveChangesAsync(cancellationToken))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _service.DeleteOrCancelAsync(competitionId, currentUserId, cancellationToken);

        // Assert
        result.IsDeleted.Should().BeFalse();
        result.Competition.Should().NotBeNull();
        result.Competition!.CompetitionId.Should().Be(competitionId);
        result.Competition.StatusCode.Should().Be("CANCELLED");
        result.Competition.PreviousStatusCode.Should().BeNull();
        result.Competition.MentorReviewStatusCode.Should().Be("NOT_REQUESTED");
        result.Competition.UpdatedByUserId.Should().Be(currentUserId);
        _competitionRepositoryMock.Verify(x => x.SaveChangesAsync(cancellationToken), Times.Once);
        _competitionRepositoryMock.Verify(x => x.RemoveCompetition(It.IsAny<Competition>()), Times.Never);
        _competitionRepositoryMock.Verify(x => x.AddAuditLog(It.IsAny<AuditLog>()), Times.Once);
        competition.StatusCode.Should().Be("CANCELLED");
        competition.PreviousStatusCode.Should().BeNull();
        competition.MentorReviewStatusCode.Should().Be("NOT_REQUESTED");
        competition.UpdatedByUserId.Should().Be(currentUserId);
        competition.PausedAt.Should().BeNull();
        competition.PausedByUserId.Should().BeNull();
        competition.PauseReason.Should().BeNull();
        capturedAuditLog.Should().NotBeNull();
        capturedAuditLog!.ActionCode.Should().Be("COMPETITION_CANCELLED");
        capturedAuditLog.ActorUserId.Should().Be(currentUserId);
        capturedAuditLog.EntityId.Should().Be(competitionId);
        capturedAuditLog.CompetitionId.Should().Be(competitionId);
        using var document = JsonDocument.Parse(capturedAuditLog.DetailsJson!);
        document.RootElement.GetProperty("PreviousStatus").GetString().Should().Be("IN_PROGRESS");
        document.RootElement.GetProperty("NewStatus").GetString().Should().Be("CANCELLED");
    }

    private static Competition CreateCompetition(Guid competitionId, string statusCode, string mentorReviewStatusCode)
    {
        return new Competition
        {
            CompetitionId = competitionId,
            CompetitionCode = "COMP-001",
            Title = "Sample competition",
            Summary = "Summary",
            Description = "Description",
            RulesText = "Rules",
            SubmissionDriveUrl = "https://example.com/drive",
            BannerId = null,
            StatusCode = statusCode,
            PreviousStatusCode = null,
            ParticipationModeCode = "INDIVIDUAL",
            EvaluationModeCode = "MANUAL",
            FundingSourceCode = "SPONSORED",
            TotalBudgetVnd = 1000000m,
            OrganizerWeightPct = 50m,
            LikeWeightPct = 50m,
            MinTeamMembers = null,
            MaxTeamMembers = null,
            MaxTeams = null,
            RegistrationOpenAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            RegistrationCloseAt = new DateTime(2024, 1, 2, 0, 0, 0, DateTimeKind.Utc),
            SubmissionOpenAt = new DateTime(2024, 1, 3, 0, 0, 0, DateTimeKind.Utc),
            SubmissionCloseAt = new DateTime(2024, 1, 4, 0, 0, 0, DateTimeKind.Utc),
            ExpectedResultsPublishedAt = new DateTime(2024, 1, 5, 0, 0, 0, DateTimeKind.Utc),
            VotingOpenAt = null,
            VotingCloseAt = null,
            ResultsPublishedAt = null,
            AppealReceptionDays = null,
            AppealCloseAt = null,
            AwardedAt = null,
            ClosedAt = null,
            ApprovedAt = null,
            ApprovedByUserId = null,
            MentorReviewStatusCode = mentorReviewStatusCode,
            MentorReviewRequestedAt = null,
            MentorReviewRequestedByUserId = null,
            MentorReviewedAt = null,
            MentorReviewedByUserId = null,
            MentorReviewNote = null,
            CreatedByUserId = Guid.NewGuid(),
            UpdatedByUserId = null,
            PausedAt = null,
            PausedByUserId = null,
            PauseReason = null,
            CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            RowVersion = [1, 2, 3],
            CompetitionOrganizerJudges = []
        };
    }
}
