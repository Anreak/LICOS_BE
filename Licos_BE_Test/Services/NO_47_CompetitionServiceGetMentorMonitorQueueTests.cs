using FluentAssertions;
using licos_be.DTOs;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Services;
using Microsoft.Extensions.Logging;
using Moq;

namespace Licos_BE_Test.Services;

public class NO_47_CompetitionServiceGetMentorMonitorQueueTests
{
    [Fact]
    public async Task GetMentorMonitorQueueAsync_WhenRepositoryReturnsQueue_ReturnsSameQueueAndForwardsCancellationToken()
    {
        // Arrange
        var competitionRepositoryMock = new Mock<ICompetitionRepository>();
        var notificationServiceMock = new Mock<INotificationService>();
        var participantRepositoryMock = new Mock<IParticipantRepository>();
        var loggerMock = new Mock<ILogger<CompetitionService>>();
        var teamServiceMock = new Mock<ITeamService>();
        var mediaServiceMock = new Mock<IMediaService>();
        var service = new CompetitionService(
            competitionRepositoryMock.Object,
            participantRepositoryMock.Object,
            notificationServiceMock.Object,
            loggerMock.Object,
            teamServiceMock.Object,
            mediaServiceMock.Object);

        var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;
        IReadOnlyCollection<CompetitionResponse> expected = new List<CompetitionResponse>
        {
            new()
            {
                CompetitionId = Guid.NewGuid(),
                CompetitionCode = "COMP-001",
                Title = "Mentor Queue",
                SubmissionDriveUrl = "https://example.com/submission",
                StatusCode = "SUBMISSION_OPEN",
                ParticipationModeCode = "TEAM",
                EvaluationModeCode = "LIKE_ONLY",
                FundingSourceCode = "SPONSOR",
                MentorReviewStatusCode = "PENDING",
                CreatedByUserId = Guid.NewGuid()
            }
        };

        competitionRepositoryMock
            .Setup(x => x.GetMentorMonitorQueueAsync(cancellationToken))
            .ReturnsAsync(expected);

        // Act
        var result = await service.GetMentorMonitorQueueAsync(cancellationToken);

        // Assert
        result.Should().BeSameAs(expected);
        competitionRepositoryMock.Verify(
            x => x.GetMentorMonitorQueueAsync(cancellationToken),
            Times.Once);
        competitionRepositoryMock.VerifyNoOtherCalls();
    }
}
