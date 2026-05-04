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

public class NO_48_CompetitionServiceMentorApproveTests
{
    [Fact]
    public async Task MentorApproveAsync_WhenCompetitionDoesNotExist_ThrowsNotFound()
    {
        // Arrange
        var service = CreateService(out var competitionRepositoryMock, out _);
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;

        competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, cancellationToken))
            .ReturnsAsync((Competition?)null);

        // Act
        Func<Task> act = async () => await service.MentorApproveAsync(
            competitionId,
            currentUserId,
            note: null,
            cancellationToken);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        competitionRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        competitionRepositoryMock.Verify(x => x.AddAuditLog(It.IsAny<AuditLog>()), Times.Never);
    }

    [Fact]
    public async Task MentorApproveAsync_WhenMentorReviewIsNotPending_ThrowsConflict()
    {
        // Arrange
        var service = CreateService(out var competitionRepositoryMock, out _);
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;
        var competition = CreateCompetition(competitionId, statusCode: "SUBMISSION_OPEN", fundingSourceCode: "SELF_RAISED", mentorReviewStatusCode: "APPROVED");

        competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, cancellationToken))
            .ReturnsAsync(competition);

        // Act
        Func<Task> act = async () => await service.MentorApproveAsync(
            competitionId,
            currentUserId,
            note: "Approved",
            cancellationToken);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        exception.Which.Message.Should().Be("Chỉ các cuộc thi đang chờ cố vấn xem xét mới có thể được phê duyệt.");
        competitionRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        competitionRepositoryMock.Verify(x => x.AddAuditLog(It.IsAny<AuditLog>()), Times.Never);
    }

    [Fact]
    public async Task MentorApproveAsync_WhenStatusIsNotReviewable_ThrowsConflict()
    {
        // Arrange
        var service = CreateService(out var competitionRepositoryMock, out _);
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;
        var competition = CreateCompetition(competitionId, statusCode: "DRAFT", fundingSourceCode: "SELF_RAISED", mentorReviewStatusCode: "PENDING");

        competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, cancellationToken))
            .ReturnsAsync(competition);

        // Act
        Func<Task> act = async () => await service.MentorApproveAsync(
            competitionId,
            currentUserId,
            note: "Approved",
            cancellationToken);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        exception.Which.Message.Should().Be("Hành động xem xét của cố vấn không còn hợp lệ cho trạng thái cuộc thi hiện tại.");
        competitionRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        competitionRepositoryMock.Verify(x => x.AddAuditLog(It.IsAny<AuditLog>()), Times.Never);
    }

    [Fact]
    public async Task MentorApproveAsync_WhenLabPendingReviewExpired_ThrowsConflict()
    {
        // Arrange
        var service = CreateService(out var competitionRepositoryMock, out _);
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;
        var competition = CreateCompetition(
            competitionId,
            statusCode: "PENDING_MENTOR_REVIEW",
            fundingSourceCode: "LAB",
            mentorReviewStatusCode: "PENDING");
        competition.RegistrationOpenAt = DateTime.UtcNow.AddMinutes(-1);

        competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, cancellationToken))
            .ReturnsAsync(competition);

        // Act
        Func<Task> act = async () => await service.MentorApproveAsync(
            competitionId,
            currentUserId,
            note: "Approved",
            cancellationToken);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        exception.Which.Message.Should().Contain("Yêu cầu mentor duyệt đã hết hạn");
        competitionRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        competitionRepositoryMock.Verify(x => x.AddAuditLog(It.IsAny<AuditLog>()), Times.Never);
    }

    [Fact]
    public async Task MentorApproveAsync_WhenCompetitionIsLabFunded_ResetsPauseStateAndWritesAuditLog()
    {
        // Arrange
        var service = CreateService(out var competitionRepositoryMock, out _);
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;
        var competition = CreateCompetition(
            competitionId,
            statusCode: "PAUSED",
            fundingSourceCode: "LAB",
            mentorReviewStatusCode: "PENDING");
        competition.PreviousStatusCode = "SUBMISSION_OPEN";
        competition.PausedAt = DateTime.UtcNow.AddHours(-1);
        competition.PausedByUserId = Guid.NewGuid();
        competition.PauseReason = "Temporary pause";

        AuditLog? capturedAuditLog = null;
        competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, cancellationToken))
            .ReturnsAsync(competition);
        competitionRepositoryMock
            .Setup(x => x.AddAuditLog(It.IsAny<AuditLog>()))
            .Callback<AuditLog>(auditLog => capturedAuditLog = auditLog);
        competitionRepositoryMock
            .Setup(x => x.SaveChangesAsync(cancellationToken))
            .Returns(Task.CompletedTask);

        var before = DateTime.UtcNow;

        // Act
        var result = await service.MentorApproveAsync(
            competitionId,
            currentUserId,
            note: "   ",
            cancellationToken);

        var after = DateTime.UtcNow;

        // Assert
        result.CompetitionId.Should().Be(competitionId);
        result.StatusCode.Should().Be("REGISTRATION_OPEN");
        result.MentorReviewStatusCode.Should().Be("APPROVED");
        result.MentorReviewNote.Should().BeNull();
        result.ApprovedByUserId.Should().Be(currentUserId);
        result.MentorReviewedByUserId.Should().Be(currentUserId);
        result.UpdatedByUserId.Should().Be(currentUserId);
        result.ApprovedAt.Should().HaveValue();
        result.MentorReviewedAt.Should().HaveValue();
        result.UpdatedAt.Should().BeOnOrAfter(before);
        result.UpdatedAt.Should().BeOnOrBefore(after);
        result.ApprovedAt!.Value.Should().BeOnOrAfter(before);
        result.ApprovedAt!.Value.Should().BeOnOrBefore(after);
        result.MentorReviewedAt!.Value.Should().BeOnOrAfter(before);
        result.MentorReviewedAt!.Value.Should().BeOnOrBefore(after);
        competition.StatusCode.Should().Be("REGISTRATION_OPEN");
        competition.PreviousStatusCode.Should().BeNull();
        competition.PausedAt.Should().BeNull();
        competition.PausedByUserId.Should().BeNull();
        competition.PauseReason.Should().BeNull();
        competition.MentorReviewStatusCode.Should().Be("APPROVED");
        competition.MentorReviewNote.Should().BeNull();
        competition.ApprovedByUserId.Should().Be(currentUserId);
        competition.MentorReviewedByUserId.Should().Be(currentUserId);
        competition.UpdatedByUserId.Should().Be(currentUserId);
        competitionRepositoryMock.Verify(x => x.SaveChangesAsync(cancellationToken), Times.Once);
        competitionRepositoryMock.Verify(x => x.AddAuditLog(It.IsAny<AuditLog>()), Times.Once);
        capturedAuditLog.Should().NotBeNull();
        capturedAuditLog!.ActionCode.Should().Be("COMPETITION_MENTOR_APPROVED");
        capturedAuditLog.ActorUserId.Should().Be(currentUserId);
        capturedAuditLog.EntityTypeCode.Should().Be("Competition");
        capturedAuditLog.EntityId.Should().Be(competitionId);
        capturedAuditLog.CompetitionId.Should().Be(competitionId);
        using var document = JsonDocument.Parse(capturedAuditLog.DetailsJson!);
        document.RootElement.GetProperty("PreviousStatus").GetString().Should().Be("PAUSED");
        document.RootElement.GetProperty("NewStatus").GetString().Should().Be("REGISTRATION_OPEN");
        document.RootElement.GetProperty("MentorReviewStatus").GetString().Should().Be("APPROVED");
        document.RootElement.GetProperty("Note").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task MentorApproveAsync_WhenCompetitionIsNotLabFunded_PreservesStatusAndStoresTrimmedNote()
    {
        // Arrange
        var service = CreateService(out var competitionRepositoryMock, out _);
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;
        var competition = CreateCompetition(
            competitionId,
            statusCode: "SUBMISSION_OPEN",
            fundingSourceCode: "SELF_RAISED",
            mentorReviewStatusCode: "PENDING");
        competition.PreviousStatusCode = "REGISTRATION_OPEN";

        AuditLog? capturedAuditLog = null;
        competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, cancellationToken))
            .ReturnsAsync(competition);
        competitionRepositoryMock
            .Setup(x => x.AddAuditLog(It.IsAny<AuditLog>()))
            .Callback<AuditLog>(auditLog => capturedAuditLog = auditLog);
        competitionRepositoryMock
            .Setup(x => x.SaveChangesAsync(cancellationToken))
            .Returns(Task.CompletedTask);

        var before = DateTime.UtcNow;

        // Act
        var result = await service.MentorApproveAsync(
            competitionId,
            currentUserId,
            note: "  Approved by mentor  ",
            cancellationToken);

        var after = DateTime.UtcNow;

        // Assert
        result.StatusCode.Should().Be("SUBMISSION_OPEN");
        result.PreviousStatusCode.Should().Be("REGISTRATION_OPEN");
        result.MentorReviewStatusCode.Should().Be("APPROVED");
        result.MentorReviewNote.Should().Be("Approved by mentor");
        result.ApprovedByUserId.Should().Be(currentUserId);
        result.MentorReviewedByUserId.Should().Be(currentUserId);
        result.UpdatedByUserId.Should().Be(currentUserId);
        result.ApprovedAt.Should().NotBeNull();
        result.MentorReviewedAt.Should().NotBeNull();
        result.UpdatedAt.Should().BeOnOrAfter(before);
        result.UpdatedAt.Should().BeOnOrBefore(after);
        result.ApprovedAt!.Value.Should().BeOnOrAfter(before);
        result.ApprovedAt!.Value.Should().BeOnOrBefore(after);
        competition.StatusCode.Should().Be("SUBMISSION_OPEN");
        competition.PreviousStatusCode.Should().Be("REGISTRATION_OPEN");
        competition.MentorReviewNote.Should().Be("Approved by mentor");
        competition.PausedAt.Should().BeNull();
        competition.PausedByUserId.Should().BeNull();
        competition.PauseReason.Should().BeNull();
        competitionRepositoryMock.Verify(x => x.SaveChangesAsync(cancellationToken), Times.Once);
        competitionRepositoryMock.Verify(x => x.AddAuditLog(It.IsAny<AuditLog>()), Times.Once);
        capturedAuditLog.Should().NotBeNull();
        capturedAuditLog!.ActionCode.Should().Be("COMPETITION_MENTOR_APPROVED");
        using var document = JsonDocument.Parse(capturedAuditLog.DetailsJson!);
        document.RootElement.GetProperty("PreviousStatus").GetString().Should().Be("SUBMISSION_OPEN");
        document.RootElement.GetProperty("NewStatus").GetString().Should().Be("SUBMISSION_OPEN");
        document.RootElement.GetProperty("Note").GetString().Should().Be("Approved by mentor");
    }

    private static CompetitionService CreateService(
        out Mock<ICompetitionRepository> competitionRepositoryMock,
        out Mock<INotificationService> notificationServiceMock)
    {
        competitionRepositoryMock = new Mock<ICompetitionRepository>();
        notificationServiceMock = new Mock<INotificationService>();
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

    private static Competition CreateCompetition(
        Guid competitionId,
        string statusCode,
        string fundingSourceCode,
        string mentorReviewStatusCode)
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
            FundingSourceCode = fundingSourceCode,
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
