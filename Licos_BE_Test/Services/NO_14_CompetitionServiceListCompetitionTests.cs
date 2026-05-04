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

public class NO_14_CompetitionServiceListCompetitionTests
{
    private readonly Mock<ICompetitionRepository> _competitionRepositoryMock;
    private readonly Mock<IParticipantRepository> _participantRepositoryMock;
    private readonly Mock<INotificationService> _notificationServiceMock;
    private readonly Mock<ILogger<CompetitionService>> _loggerMock;
    private readonly Mock<ITeamService> _teamServiceMock;
    private readonly Mock<IMediaService> _mediaServiceMock;
    private readonly CompetitionService _service;

    public NO_14_CompetitionServiceListCompetitionTests()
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
    public async Task ListAsync_WithNonWhitespaceStatus_NormalizesToUpperAndForwardsArguments()
    {
        // Arrange
        var currentUserId = Guid.NewGuid();
        const string status = "pending_mentor_review";
        const bool mine = true;
        var cancellationToken = new CancellationTokenSource().Token;
        IReadOnlyCollection<CompetitionResponse> expected = Array.Empty<CompetitionResponse>();

        _competitionRepositoryMock
            .Setup(x => x.ListAsync("PENDING_MENTOR_REVIEW", mine, currentUserId, cancellationToken))
            .ReturnsAsync(expected);

        // Act
        var result = await _service.ListAsync(currentUserId, status, mine, cancellationToken);

        // Assert
        result.Should().BeSameAs(expected);
        _competitionRepositoryMock.Verify(
            x => x.ListAsync("PENDING_MENTOR_REVIEW", mine, currentUserId, cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task ListAsync_WithNullStatus_ForwardsNullStatusToRepository()
    {
        // Arrange
        var currentUserId = Guid.NewGuid();
        string? status = null;
        const bool mine = false;
        var cancellationToken = new CancellationTokenSource().Token;
        IReadOnlyCollection<CompetitionResponse> expected = Array.Empty<CompetitionResponse>();

        _competitionRepositoryMock
            .Setup(x => x.ListAsync(null, mine, currentUserId, cancellationToken))
            .ReturnsAsync(expected);

        // Act
        var result = await _service.ListAsync(currentUserId, status, mine, cancellationToken);

        // Assert
        result.Should().BeSameAs(expected);
        _competitionRepositoryMock.Verify(
            x => x.ListAsync(null, mine, currentUserId, cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task ListAsync_WithWhitespaceStatus_ForwardsNullStatusToRepository()
    {
        // Arrange
        var currentUserId = Guid.NewGuid();
        const string status = "   \t   ";
        const bool mine = true;
        var cancellationToken = new CancellationTokenSource().Token;
        IReadOnlyCollection<CompetitionResponse> expected = Array.Empty<CompetitionResponse>();

        _competitionRepositoryMock
            .Setup(x => x.ListAsync(null, mine, currentUserId, cancellationToken))
            .ReturnsAsync(expected);

        // Act
        var result = await _service.ListAsync(currentUserId, status, mine, cancellationToken);

        // Assert
        result.Should().BeSameAs(expected);
        _competitionRepositoryMock.Verify(
            x => x.ListAsync(null, mine, currentUserId, cancellationToken),
            Times.Once);
    }
}
