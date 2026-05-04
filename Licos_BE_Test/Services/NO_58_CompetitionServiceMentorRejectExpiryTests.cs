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

public class NO_58_CompetitionServiceMentorRejectExpiryTests
{
    [Fact]
    public async Task MentorRejectAsync_WhenLabPendingReviewExpired_ThrowsConflict()
    {
        var service = CreateService(out var competitionRepositoryMock, out _);
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;
        var competition = CreateCompetition(competitionId, "PENDING_MENTOR_REVIEW", "LAB", "PENDING");
        competition.RegistrationOpenAt = DateTime.UtcNow.AddMinutes(-1);

        competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, cancellationToken))
            .ReturnsAsync(competition);

        Func<Task> act = async () => await service.MentorRejectAsync(
            competitionId,
            currentUserId,
            reason: "Quá hạn duyệt",
            cancellationToken);

        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        exception.Which.Message.Should().Contain("Yêu cầu mentor duyệt đã hết hạn");
        competitionRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MentorRejectAsync_WhenLabPendingReviewNotExpired_RejectsNormally()
    {
        var service = CreateService(out var competitionRepositoryMock, out _);
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;
        var competition = CreateCompetition(competitionId, "PENDING_MENTOR_REVIEW", "LAB", "PENDING");
        competition.RegistrationOpenAt = DateTime.UtcNow.AddHours(2);

        competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, cancellationToken))
            .ReturnsAsync(competition);
        competitionRepositoryMock
            .Setup(x => x.SaveChangesAsync(cancellationToken))
            .Returns(Task.CompletedTask);

        var result = await service.MentorRejectAsync(
            competitionId,
            currentUserId,
            reason: "Không đạt yêu cầu",
            cancellationToken);

        result.StatusCode.Should().Be("DRAFT");
        result.MentorReviewStatusCode.Should().Be("REJECTED");
        competition.StatusCode.Should().Be("DRAFT");
        competition.MentorReviewStatusCode.Should().Be("REJECTED");
        competitionRepositoryMock.Verify(x => x.AddAuditLog(It.IsAny<AuditLog>()), Times.Once);
        competitionRepositoryMock.Verify(x => x.SaveChangesAsync(cancellationToken), Times.Once);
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
            CompetitionCode = "COMP-REJECT-01",
            Title = "Reject Expiry Test",
            Summary = "Summary",
            Description = "Description",
            RulesText = "Rules",
            SubmissionDriveUrl = "https://example.com/drive",
            StatusCode = statusCode,
            ParticipationModeCode = "INDIVIDUAL",
            EvaluationModeCode = "LIKE_ONLY",
            FundingSourceCode = fundingSourceCode,
            TotalBudgetVnd = 1000000m,
            OrganizerWeightPct = 0m,
            LikeWeightPct = 100m,
            RegistrationOpenAt = DateTime.UtcNow.AddDays(1),
            RegistrationCloseAt = DateTime.UtcNow.AddDays(2),
            SubmissionOpenAt = DateTime.UtcNow.AddDays(3),
            SubmissionCloseAt = DateTime.UtcNow.AddDays(4),
            ExpectedResultsPublishedAt = DateTime.UtcNow.AddDays(5),
            MentorReviewStatusCode = mentorReviewStatusCode,
            CreatedByUserId = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1),
            RowVersion = [1, 2, 3]
        };
    }
}
