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

public class NO_15_CompetitionServiceGetByIdTests
{
    private readonly Mock<ICompetitionRepository> _competitionRepositoryMock;
    private readonly Mock<IParticipantRepository> _participantRepositoryMock;
    private readonly Mock<INotificationService> _notificationServiceMock;
    private readonly Mock<ILogger<CompetitionService>> _loggerMock;
    private readonly Mock<ITeamService> _teamServiceMock;
    private readonly Mock<IMediaService> _mediaServiceMock;
    private readonly CompetitionService _service;

    public NO_15_CompetitionServiceGetByIdTests()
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
    public async Task GetByIdAsync_WhenCompetitionExists_ReturnsCompetition()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;
        var expected = new CompetitionResponse
        {
            CompetitionId = competitionId,
            CompetitionCode = "COMP-001",
            Title = "Competition",
            SubmissionDriveUrl = "https://example.com/submission",
            StatusCode = "DRAFT",
            ParticipationModeCode = "INDIVIDUAL",
            EvaluationModeCode = "ORGANIZER_ONLY",
            FundingSourceCode = "LAB",
            MentorReviewStatusCode = "NOT_REQUESTED",
            CreatedByUserId = Guid.NewGuid()
        };

        _competitionRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId, cancellationToken))
            .ReturnsAsync(expected);

        // Act
        var result = await _service.GetByIdAsync(competitionId, cancellationToken);

        // Assert
        result.Should().BeSameAs(expected);
        _competitionRepositoryMock.Verify(
            x => x.GetByIdAsync(competitionId, cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_WhenCompetitionDoesNotExist_ThrowsCompetitionServiceExceptionWith404StatusCode()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var cancellationToken = new CancellationTokenSource().Token;

        _competitionRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId, cancellationToken))
            .ReturnsAsync((CompetitionResponse?)null);

        // Act
        var act = async () => await _service.GetByIdAsync(competitionId, cancellationToken);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(404);
        _competitionRepositoryMock.Verify(
            x => x.GetByIdAsync(competitionId, cancellationToken),
            Times.Once);
    }

}
