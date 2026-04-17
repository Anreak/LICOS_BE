using FluentAssertions;
using licos_be.Constants;
using licos_be.Interfaces.IRepositories;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Licos_BE_Test.Services;

public class PublishResultsServiceTests
{
    private readonly Mock<LicosDbContext> _contextMock;
    private readonly Mock<IScoreFinalizationRepository> _scoreFinalizationRepositoryMock;
    private readonly Mock<ILogger<PublishResultService>> _loggerMock;
    private readonly PublishResultService _service;

    public PublishResultsServiceTests()
    {
        _contextMock = new Mock<LicosDbContext>();
        _scoreFinalizationRepositoryMock = new Mock<IScoreFinalizationRepository>();
        _loggerMock = new Mock<ILogger<PublishResultService>>();

        _service = new PublishResultService(
            _contextMock.Object,
            _scoreFinalizationRepositoryMock.Object,
            _loggerMock.Object);
    }

    #region Validation Cases

    [Fact]
    public async Task PublishResultsAsync_Should_ThrowException_WhenCompetitionNotFound()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _scoreFinalizationRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync((Competition)null!);

        // Act
        Func<Task> act = async () => await _service.PublishResultsAsync(competitionId, userId);

        // Assert
        var exception = await act.Should().ThrowAsync<Exception>();
        exception.Which.Message.Should().Be("Không tìm thấy cuộc thi");

        _scoreFinalizationRepositoryMock.Verify(
            x => x.GetByIdAsync(competitionId),
            Times.Once);
    }

    [Fact]
    public async Task PublishResultsAsync_Should_ThrowUnauthorizedAccessException_WhenUserIsNotOwner()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var competition = CreateCompetition(competitionId, ownerId);

        _scoreFinalizationRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        // Act
        Func<Task> act = async () => await _service.PublishResultsAsync(competitionId, userId);

        // Assert
        var exception = await act.Should().ThrowAsync<UnauthorizedAccessException>();
        exception.Which.Message.Should().Be("Không có quyền truy cập");

        _scoreFinalizationRepositoryMock.Verify(
            x => x.GetByIdAsync(competitionId),
            Times.Once);
    }

    [Fact]
    public async Task PublishResultsAsync_Should_ThrowInvalidOperationException_WhenCompetitionStatusIsNotJudging()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateCompetition(
            competitionId,
            userId,
            statusCode: CompetitionStatusCode.Open);

        _scoreFinalizationRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        // Act
        Func<Task> act = async () => await _service.PublishResultsAsync(competitionId, userId);

        // Assert
        var exception = await act.Should().ThrowAsync<InvalidOperationException>();
        exception.Which.Message.Should().Be("Cuộc thi phải ở trạng thái ĐANG CHẤM ĐIỂM");

        _scoreFinalizationRepositoryMock.Verify(
            x => x.GetByIdAsync(competitionId),
            Times.Once);
    }

    [Fact]
    public async Task PublishResultsAsync_Should_ThrowException_WhenNoOfficialScoresExist()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateCompetition(
            competitionId,
            userId,
            statusCode: CompetitionStatusCode.Judging);

        var mockOfficialScoresDbSet = CreateMockDbSet(new List<OfficialScore>());

        _scoreFinalizationRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        _contextMock.Setup(x => x.OfficialScores)
            .Returns(mockOfficialScoresDbSet.Object);

        var mockTransaction = new Mock<IDbContextTransaction>();
        _contextMock.Setup(x => x.Database.BeginTransactionAsync(default))
            .ReturnsAsync(mockTransaction.Object);

        // Act
        Func<Task> act = async () => await _service.PublishResultsAsync(competitionId, userId);

        // Assert
        var exception = await act.Should().ThrowAsync<Exception>();
        exception.Which.Message.Should().Be("Không có điểm số");

        _scoreFinalizationRepositoryMock.Verify(
            x => x.GetByIdAsync(competitionId),
            Times.Once);
    }

    [Fact]
    public async Task PublishResultsAsync_Should_ThrowException_WhenAnyScoreHasNullRankNumber()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateCompetition(
            competitionId,
            userId,
            statusCode: CompetitionStatusCode.Judging);

        var scores = new List<OfficialScore>
        {
            new()
            {
                CompetitionId = competitionId,
                RankNumber = 1
            },
            new()
            {
                CompetitionId = competitionId,
                RankNumber = null
            }
        };

        var mockOfficialScoresDbSet = CreateMockDbSet(scores);

        _scoreFinalizationRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        _contextMock.Setup(x => x.OfficialScores)
            .Returns(mockOfficialScoresDbSet.Object);

        var mockTransaction = new Mock<IDbContextTransaction>();
        _contextMock.Setup(x => x.Database.BeginTransactionAsync(default))
            .ReturnsAsync(mockTransaction.Object);

        // Act
        Func<Task> act = async () => await _service.PublishResultsAsync(competitionId, userId);

        // Assert
        var exception = await act.Should().ThrowAsync<Exception>();
        exception.Which.Message.Should().Be("Xếp hạng chưa sẵn sàng");

        _scoreFinalizationRepositoryMock.Verify(
            x => x.GetByIdAsync(competitionId),
            Times.Once);
    }

    #endregion

    #region Success Flow

    [Fact]
    public async Task PublishResultsAsync_Should_PublishResults_WhenValidInput()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var competition = CreateCompetition(
            competitionId,
            userId,
            statusCode: CompetitionStatusCode.Judging,
            appealReceptionDays: 7);

        var scores = new List<OfficialScore>
        {
            new()
            {
                CompetitionId = competitionId,
                RankNumber = 1,
                IsPublished = false
            },
            new()
            {
                CompetitionId = competitionId,
                RankNumber = 2,
                IsPublished = false
            }
        };

        var mockOfficialScoresDbSet = CreateMockDbSet(scores);
        var mockCompetitionsDbSet = CreateMockDbSet(new List<Competition> { competition });

        _scoreFinalizationRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        _contextMock.Setup(x => x.OfficialScores)
            .Returns(mockOfficialScoresDbSet.Object);

        _contextMock.Setup(x => x.Competitions)
            .Returns(mockCompetitionsDbSet.Object);

        // Mock ExecuteUpdateAsync
        _contextMock
            .Setup(x => x.SaveChangesAsync(default))
            .ReturnsAsync(1);

        var mockTransaction = new Mock<IDbContextTransaction>();
        _contextMock.Setup(x => x.Database.BeginTransactionAsync(default))
            .ReturnsAsync(mockTransaction.Object);

        // Act
        await _service.PublishResultsAsync(competitionId, userId);

        // Assert
        _scoreFinalizationRepositoryMock.Verify(
            x => x.GetByIdAsync(competitionId),
            Times.Once);

        _contextMock.Verify(
            x => x.SaveChangesAsync(default),
            Times.Once);

        mockTransaction.Verify(
            x => x.CommitAsync(default),
            Times.Once);

        // Verify OfficialScores were updated
        scores.Should().AllSatisfy(s =>
        {
            s.IsPublished.Should().BeTrue();
            s.PublishedAt.Should().NotBeNull();
            s.UpdatedAt.Should().NotBeNull();
            s.UpdatedByUserId.Should().Be(userId);
        });
    }

    [Fact]
    public async Task PublishResultsAsync_Should_UpdateCompetitionFields_WhenPublishingResults()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var ownerId = userId;
        var competition = CreateCompetition(
            competitionId,
            ownerId,
            statusCode: CompetitionStatusCode.Judging,
            appealReceptionDays: 5);

        var scores = new List<OfficialScore>
        {
            new()
            {
                CompetitionId = competitionId,
                RankNumber = 1
            }
        };

        var mockOfficialScoresDbSet = CreateMockDbSet(scores);
        var mockCompetitionsDbSet = CreateMockDbSet(new List<Competition> { competition });

        _scoreFinalizationRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        _contextMock.Setup(x => x.OfficialScores)
            .Returns(mockOfficialScoresDbSet.Object);

        _contextMock.Setup(x => x.Competitions)
            .Returns(mockCompetitionsDbSet.Object);

        _contextMock
            .Setup(x => x.SaveChangesAsync(default))
            .ReturnsAsync(1);

        var mockTransaction = new Mock<IDbContextTransaction>();
        _contextMock.Setup(x => x.Database.BeginTransactionAsync(default))
            .ReturnsAsync(mockTransaction.Object);

        // Act
        await _service.PublishResultsAsync(competitionId, userId);

        // Assert
        competition.StatusCode.Should().Be(CompetitionStatusCode.StatusResultsPublished);
        competition.PreviousStatusCode.Should().Be(CompetitionStatusCode.Judging);
        competition.ResultsPublishedAt.Should().NotBeNull();
        competition.AppealCloseAt.Should().NotBeNull();
        competition.UpdatedByUserId.Should().Be(userId);
        competition.UpdatedAt.Should().NotBeNull();

        // Verify AppealCloseAt was calculated correctly
        if (competition.AppealReceptionDays.HasValue)
        {
            var expectedAppealCloseAt = competition.ResultsPublishedAt?.AddDays(competition.AppealReceptionDays.Value);
            competition.AppealCloseAt.Should().BeCloseTo(expectedAppealCloseAt.GetValueOrDefault(), TimeSpan.FromSeconds(5));
        }
    }

    [Fact]
    public async Task PublishResultsAsync_Should_UpdateAllOfficialScores_WhenMultipleScoresExist()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateCompetition(
            competitionId,
            userId,
            statusCode: CompetitionStatusCode.Judging);

        var scores = new List<OfficialScore>
        {
            new()
            {
                CompetitionId = competitionId,
                RankNumber = 1,
                IsPublished = false,
                UpdatedAt = null,
                UpdatedByUserId = Guid.Empty
            },
            new()
            {
                CompetitionId = competitionId,
                RankNumber = 2,
                IsPublished = false,
                UpdatedAt = null,
                UpdatedByUserId = Guid.Empty
            },
            new()
            {
                CompetitionId = competitionId,
                RankNumber = 3,
                IsPublished = false,
                UpdatedAt = null,
                UpdatedByUserId = Guid.Empty
            }
        };

        var mockOfficialScoresDbSet = CreateMockDbSet(scores);
        var mockCompetitionsDbSet = CreateMockDbSet(new List<Competition> { competition });

        _scoreFinalizationRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        _contextMock.Setup(x => x.OfficialScores)
            .Returns(mockOfficialScoresDbSet.Object);

        _contextMock.Setup(x => x.Competitions)
            .Returns(mockCompetitionsDbSet.Object);

        _contextMock
            .Setup(x => x.SaveChangesAsync(default))
            .ReturnsAsync(1);

        var mockTransaction = new Mock<IDbContextTransaction>();
        _contextMock.Setup(x => x.Database.BeginTransactionAsync(default))
            .ReturnsAsync(mockTransaction.Object);

        // Act
        await _service.PublishResultsAsync(competitionId, userId);

        // Assert
        scores.Should().HaveCount(3);
        scores.Should().AllSatisfy(s =>
        {
            s.IsPublished.Should().BeTrue();
            s.PublishedAt.Should().NotBeNull();
            s.UpdatedAt.Should().NotBeNull();
            s.UpdatedByUserId.Should().Be(userId);
        });
    }

    #endregion

    #region Update Failure Case

    [Fact]
    public async Task PublishResultsAsync_Should_ThrowException_WhenExecuteUpdateReturnsZero()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateCompetition(
            competitionId,
            userId,
            statusCode: CompetitionStatusCode.Judging);

        var scores = new List<OfficialScore>
        {
            new()
            {
                CompetitionId = competitionId,
                RankNumber = 1
            }
        };

        var mockOfficialScoresDbSet = CreateMockDbSet(scores);
        var mockCompetitionsDbSet = CreateMockDbSet(new List<Competition>());

        _scoreFinalizationRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        _contextMock.Setup(x => x.OfficialScores)
            .Returns(mockOfficialScoresDbSet.Object);

        _contextMock.Setup(x => x.Competitions)
            .Returns(mockCompetitionsDbSet.Object);

        var mockTransaction = new Mock<IDbContextTransaction>();
        _contextMock.Setup(x => x.Database.BeginTransactionAsync(default))
            .ReturnsAsync(mockTransaction.Object);

        // Act
        Func<Task> act = async () => await _service.PublishResultsAsync(competitionId, userId);

        // Assert
        var exception = await act.Should().ThrowAsync<Exception>();
        exception.Which.Message.Should().Be("Cập nhật thất bại");

        mockTransaction.Verify(
            x => x.RollbackAsync(default),
            Times.Once);
    }

    #endregion

    #region Transaction Handling

    [Fact]
    public async Task PublishResultsAsync_Should_RollbackTransaction_WhenExceptionOccursDuringSave()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateCompetition(
            competitionId,
            userId,
            statusCode: CompetitionStatusCode.Judging);

        var scores = new List<OfficialScore>
        {
            new()
            {
                CompetitionId = competitionId,
                RankNumber = 1
            }
        };

        var mockOfficialScoresDbSet = CreateMockDbSet(scores);
        var mockCompetitionsDbSet = CreateMockDbSet(new List<Competition> { competition });

        _scoreFinalizationRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        _contextMock.Setup(x => x.OfficialScores)
            .Returns(mockOfficialScoresDbSet.Object);

        _contextMock.Setup(x => x.Competitions)
            .Returns(mockCompetitionsDbSet.Object);

        // Simulate SaveChangesAsync throwing exception
        _contextMock
            .Setup(x => x.SaveChangesAsync(default))
            .ThrowsAsync(new DbUpdateException("Database error"));

        var mockTransaction = new Mock<IDbContextTransaction>();
        _contextMock.Setup(x => x.Database.BeginTransactionAsync(default))
            .ReturnsAsync(mockTransaction.Object);

        // Act
        Func<Task> act = async () => await _service.PublishResultsAsync(competitionId, userId);

        // Assert
        await act.Should().ThrowAsync<DbUpdateException>();

        mockTransaction.Verify(
            x => x.RollbackAsync(default),
            Times.Once);

        mockTransaction.Verify(
            x => x.CommitAsync(default),
            Times.Never);
    }

    [Fact]
    public async Task PublishResultsAsync_Should_CommitTransaction_WhenPublishingSuccessfully()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateCompetition(
            competitionId,
            userId,
            statusCode: CompetitionStatusCode.Judging);

        var scores = new List<OfficialScore>
        {
            new()
            {
                CompetitionId = competitionId,
                RankNumber = 1
            }
        };

        var mockOfficialScoresDbSet = CreateMockDbSet(scores);
        var mockCompetitionsDbSet = CreateMockDbSet(new List<Competition> { competition });

        _scoreFinalizationRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        _contextMock.Setup(x => x.OfficialScores)
            .Returns(mockOfficialScoresDbSet.Object);

        _contextMock.Setup(x => x.Competitions)
            .Returns(mockCompetitionsDbSet.Object);

        _contextMock
            .Setup(x => x.SaveChangesAsync(default))
            .ReturnsAsync(1);

        var mockTransaction = new Mock<IDbContextTransaction>();
        _contextMock.Setup(x => x.Database.BeginTransactionAsync(default))
            .ReturnsAsync(mockTransaction.Object);

        // Act
        await _service.PublishResultsAsync(competitionId, userId);

        // Assert
        mockTransaction.Verify(
            x => x.CommitAsync(default),
            Times.Once);

        mockTransaction.Verify(
            x => x.RollbackAsync(default),
            Times.Never);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public async Task PublishResultsAsync_Should_SetAppealCloseAtToNull_WhenAppealReceptionDaysIsNull()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateCompetition(
            competitionId,
            userId,
            statusCode: CompetitionStatusCode.Judging,
            appealReceptionDays: null);

        var scores = new List<OfficialScore>
        {
            new()
            {
                CompetitionId = competitionId,
                RankNumber = 1
            }
        };

        var mockOfficialScoresDbSet = CreateMockDbSet(scores);
        var mockCompetitionsDbSet = CreateMockDbSet(new List<Competition> { competition });

        _scoreFinalizationRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        _contextMock.Setup(x => x.OfficialScores)
            .Returns(mockOfficialScoresDbSet.Object);

        _contextMock.Setup(x => x.Competitions)
            .Returns(mockCompetitionsDbSet.Object);

        _contextMock
            .Setup(x => x.SaveChangesAsync(default))
            .ReturnsAsync(1);

        var mockTransaction = new Mock<IDbContextTransaction>();
        _contextMock.Setup(x => x.Database.BeginTransactionAsync(default))
            .ReturnsAsync(mockTransaction.Object);

        // Act
        await _service.PublishResultsAsync(competitionId, userId);

        // Assert
        competition.AppealCloseAt.Should().BeNull();
    }

    [Fact]
    public async Task PublishResultsAsync_Should_CalculateAppealCloseAtCorrectly_WhenAppealReceptionDaysIsProvided()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        const int appealReceptionDays = 10;
        var competition = CreateCompetition(
            competitionId,
            userId,
            statusCode: CompetitionStatusCode.Judging,
            appealReceptionDays: appealReceptionDays);

        var scores = new List<OfficialScore>
        {
            new()
            {
                CompetitionId = competitionId,
                RankNumber = 1
            }
        };

        var mockOfficialScoresDbSet = CreateMockDbSet(scores);
        var mockCompetitionsDbSet = CreateMockDbSet(new List<Competition> { competition });

        _scoreFinalizationRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        _contextMock.Setup(x => x.OfficialScores)
            .Returns(mockOfficialScoresDbSet.Object);

        _contextMock.Setup(x => x.Competitions)
            .Returns(mockCompetitionsDbSet.Object);

        _contextMock
            .Setup(x => x.SaveChangesAsync(default))
            .ReturnsAsync(1);

        var mockTransaction = new Mock<IDbContextTransaction>();
        _contextMock.Setup(x => x.Database.BeginTransactionAsync(default))
            .ReturnsAsync(mockTransaction.Object);

        var resultPublishedAtBefore = competition.ResultsPublishedAt;

        // Act
        await _service.PublishResultsAsync(competitionId, userId);

        // Assert
        competition.AppealCloseAt.Should().NotBeNull();
        var expectedAppealCloseAt = competition.ResultsPublishedAt?.AddDays(appealReceptionDays);
        competition.AppealCloseAt.Should().BeCloseTo(expectedAppealCloseAt.GetValueOrDefault(), TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task PublishResultsAsync_Should_PreservePreviousStatusCode_WhenPublishingResults()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateCompetition(
            competitionId,
            userId,
            statusCode: CompetitionStatusCode.Judging,
            previousStatusCode: CompetitionStatusCode.Voting);

        var scores = new List<OfficialScore>
        {
            new()
            {
                CompetitionId = competitionId,
                RankNumber = 1
            }
        };

        var mockOfficialScoresDbSet = CreateMockDbSet(scores);
        var mockCompetitionsDbSet = CreateMockDbSet(new List<Competition> { competition });

        _scoreFinalizationRepositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        _contextMock.Setup(x => x.OfficialScores)
            .Returns(mockOfficialScoresDbSet.Object);

        _contextMock.Setup(x => x.Competitions)
            .Returns(mockCompetitionsDbSet.Object);

        _contextMock
            .Setup(x => x.SaveChangesAsync(default))
            .ReturnsAsync(1);

        var mockTransaction = new Mock<IDbContextTransaction>();
        _contextMock.Setup(x => x.Database.BeginTransactionAsync(default))
            .ReturnsAsync(mockTransaction.Object);

        // Act
        await _service.PublishResultsAsync(competitionId, userId);

        // Assert
        competition.PreviousStatusCode.Should().Be(CompetitionStatusCode.Judging);
    }

    #endregion

    #region Helper Methods

    private static Competition CreateCompetition(
        Guid competitionId,
        Guid createdByUserId,
        string statusCode = CompetitionStatusCode.Judging,
        int? appealReceptionDays = null,
        string? previousStatusCode = null)
    {
        return new Competition
        {
            CompetitionId = competitionId,
            CreatedByUserId = createdByUserId,
            StatusCode = statusCode,
            PreviousStatusCode = previousStatusCode,
            AppealReceptionDays = appealReceptionDays,
            CompetitionCode = "TEST-001",
            Title = "Test Competition",
            SubmissionDriveUrl = "https://example.com",
            ParticipationModeCode = "INDIVIDUAL",
            EvaluationModeCode = "WEIGHTED",
            FundingSourceCode = "ORG",
            OrganizerWeightPct = 50,
            LikeWeightPct = 50,
            TotalBudgetVnd = 1000,
            RegistrationOpenAt = DateTime.UtcNow,
            RegistrationCloseAt = DateTime.UtcNow.AddDays(1),
            SubmissionOpenAt = DateTime.UtcNow.AddDays(2),
            SubmissionCloseAt = DateTime.UtcNow.AddDays(3),
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };
    }

    private static Mock<DbSet<T>> CreateMockDbSet<T>(List<T> sourceList) where T : class
    {
        var queryable = sourceList.AsQueryable();
        var dbSetMock = new Mock<DbSet<T>>();

        dbSetMock.As<IQueryable<T>>().Setup(m => m.Provider).Returns(queryable.Provider);
        dbSetMock.As<IQueryable<T>>().Setup(m => m.Expression).Returns(queryable.Expression);
        dbSetMock.As<IQueryable<T>>().Setup(m => m.ElementType).Returns(queryable.ElementType);
        dbSetMock.As<IQueryable<T>>().Setup(m => m.GetEnumerator()).Returns(queryable.GetEnumerator());

        dbSetMock
            .Setup(x => x.Where(It.IsAny<Expression<Func<T, bool>>>()))
            .Returns((Expression<Func<T, bool>> predicate) => sourceList.Where(predicate.Compile()).AsQueryable());

        // Setup async methods
        dbSetMock
            .Setup(x => x.ToListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(sourceList);

        dbSetMock
            .Setup(x => x.ExecuteUpdateAsync(
                It.IsAny<Func<SetPropertyCalls<T>, SetPropertyCalls<T>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Func<SetPropertyCalls<T>, SetPropertyCalls<T>> _, CancellationToken __) => sourceList.Count);

        return dbSetMock;
    }

    #endregion
}