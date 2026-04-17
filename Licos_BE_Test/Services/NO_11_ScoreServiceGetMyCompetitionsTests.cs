using System.Collections;
using System.Linq.Expressions;
using FluentAssertions;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Models;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using Moq;

namespace Licos_BE_Test.Services;

public class NO_11_ScoreServiceGetMyCompetitionsTests
{
    [Fact]
    public async Task GetMyCompetitions_UserParticipatesInCompetitions_ReturnsProjectedDtosWithBestPublishedScore()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();

        var firstCompetition = CreateCompetition("COMP-001", "First competition");
        var secondCompetition = CreateCompetition("COMP-002", "Second competition");
        var thirdCompetition = CreateCompetition("COMP-003", "Third competition");

        firstCompetition.CompetitionParticipants.Add(CreateParticipant(firstCompetition.CompetitionId, userId));
        secondCompetition.CompetitionParticipants.Add(CreateParticipant(secondCompetition.CompetitionId, userId));
        thirdCompetition.CompetitionParticipants.Add(CreateParticipant(thirdCompetition.CompetitionId, otherUserId));

        var competitions = new List<Competition> { firstCompetition, secondCompetition, thirdCompetition };

        var submissionForUser = new Submission
        {
            SubmissionId = Guid.NewGuid(),
            CompetitionId = firstCompetition.CompetitionId,
            CreatedByUserId = userId
        };

        var submissionForOtherUser = new Submission
        {
            SubmissionId = Guid.NewGuid(),
            CompetitionId = firstCompetition.CompetitionId,
            CreatedByUserId = otherUserId
        };

        var officialScores = new List<OfficialScore>
        {
            CreateOfficialScore(firstCompetition.CompetitionId, submissionForUser, 70m, 3, isPublished: true),
            CreateOfficialScore(firstCompetition.CompetitionId, submissionForUser, 85m, 1, isPublished: true),
            CreateOfficialScore(firstCompetition.CompetitionId, submissionForUser, 99m, 1, isPublished: false),
            CreateOfficialScore(firstCompetition.CompetitionId, submissionForOtherUser, 100m, 1, isPublished: true)
        };

        var contextMock = new Mock<LicosDbContext>();
        contextMock.Setup(x => x.Competitions).Returns(BuildMockDbSet(competitions).Object);
        contextMock.Setup(x => x.OfficialScores).Returns(BuildMockDbSet(officialScores).Object);

        var service = CreateService(contextMock.Object);

        // Act
        var result = await service.GetMyCompetitions(userId);

        // Assert
        result.Should().HaveCount(2);

        var firstResult = result.Should().ContainSingle(x => x.CompetitionId == firstCompetition.CompetitionId).Subject;
        firstResult.CompetitionCode.Should().Be(firstCompetition.CompetitionCode);
        firstResult.Title.Should().Be(firstCompetition.Title);
        firstResult.StatusCode.Should().Be(firstCompetition.StatusCode);
        firstResult.ParticipationModeCode.Should().Be(firstCompetition.ParticipationModeCode);
        firstResult.OpenAt.Should().Be(firstCompetition.RegistrationOpenAt);
        firstResult.CloseAt.Should().Be(firstCompetition.ClosedAt);
        firstResult.FinalScore.Should().Be(85m);
        firstResult.RankNumber.Should().Be(1);

        var secondResult = result.Should().ContainSingle(x => x.CompetitionId == secondCompetition.CompetitionId).Subject;
        secondResult.FinalScore.Should().BeNull();
        secondResult.RankNumber.Should().BeNull();

        result.Should().NotContain(x => x.CompetitionId == thirdCompetition.CompetitionId);
    }

    [Fact]
    public async Task GetMyCompetitions_UserDoesNotParticipate_ReturnsEmptyList()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();

        var competition = CreateCompetition("COMP-004", "No participation competition");
        competition.CompetitionParticipants.Add(CreateParticipant(competition.CompetitionId, otherUserId));

        var contextMock = new Mock<LicosDbContext>();
        contextMock.Setup(x => x.Competitions).Returns(BuildMockDbSet(new List<Competition> { competition }).Object);
        contextMock.Setup(x => x.OfficialScores).Returns(BuildMockDbSet(new List<OfficialScore>()).Object);

        var service = CreateService(contextMock.Object);

        // Act
        var result = await service.GetMyCompetitions(userId);

        // Assert
        result.Should().BeEmpty();
    }

    private static ScoreService CreateService(LicosDbContext context)
    {
        return new ScoreService(
            context,
            new Mock<IScoreRepository>().Object,
            new Mock<ISubmissionRepository>().Object,
            new Mock<INotificationService>().Object,
            new Mock<IUserRepository>().Object);
    }

    private static CompetitionParticipant CreateParticipant(Guid competitionId, Guid userId)
    {
        return new CompetitionParticipant
        {
            ParticipantId = Guid.NewGuid(),
            CompetitionId = competitionId,
            UserId = userId,
            RegistrationStatusCode = "ACTIVE",
            RegisteredAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            RowVersion = [1]
        };
    }

    private static OfficialScore CreateOfficialScore(Guid competitionId, Submission submission, decimal finalScore, int? rankNumber, bool isPublished)
    {
        return new OfficialScore
        {
            OfficialScoreId = Guid.NewGuid(),
            CompetitionId = competitionId,
            SubmissionId = submission.SubmissionId,
            ScoredVersionId = Guid.NewGuid(),
            FinalScore = finalScore,
            RankNumber = rankNumber,
            IsPublished = isPublished,
            Submission = submission,
            ScoredVersion = null!
        };
    }

    private static Competition CreateCompetition(string code, string title)
    {
        return new Competition
        {
            CompetitionId = Guid.NewGuid(),
            CompetitionCode = code,
            Title = title,
            SubmissionDriveUrl = "https://example.com",
            StatusCode = "OPEN",
            ParticipationModeCode = "INDIVIDUAL",
            EvaluationModeCode = "JUDGE",
            FundingSourceCode = "PRIVATE",
            MentorReviewStatusCode = "NOT_REQUIRED",
            RegistrationOpenAt = DateTime.UtcNow.AddDays(-5),
            RegistrationCloseAt = DateTime.UtcNow.AddDays(1),
            SubmissionOpenAt = DateTime.UtcNow.AddDays(-4),
            SubmissionCloseAt = DateTime.UtcNow.AddDays(2),
            ExpectedResultsPublishedAt = DateTime.UtcNow.AddDays(3),
            ClosedAt = DateTime.UtcNow.AddDays(4),
            RowVersion = [1]
        };
    }

    private static Mock<DbSet<T>> BuildMockDbSet<T>(List<T> source) where T : class
    {
        var queryable = source.AsQueryable();
        var dbSetMock = new Mock<DbSet<T>>();

        dbSetMock.As<IQueryable<T>>()
            .Setup(m => m.Provider)
            .Returns(new TestAsyncQueryProvider<T>(queryable.Provider));
        dbSetMock.As<IQueryable<T>>().Setup(m => m.Expression).Returns(queryable.Expression);
        dbSetMock.As<IQueryable<T>>().Setup(m => m.ElementType).Returns(queryable.ElementType);
        dbSetMock.As<IQueryable<T>>().Setup(m => m.GetEnumerator()).Returns(() => queryable.GetEnumerator());
        dbSetMock.As<IAsyncEnumerable<T>>()
            .Setup(m => m.GetAsyncEnumerator(It.IsAny<CancellationToken>()))
            .Returns((CancellationToken cancellationToken) => new TestAsyncEnumerator<T>(queryable.GetEnumerator()));

        return dbSetMock;
    }

    private sealed class TestAsyncQueryProvider<TEntity>(IQueryProvider inner) : IAsyncQueryProvider
    {
        public IQueryable CreateQuery(Expression expression)
            => new TestAsyncEnumerable<TEntity>(expression);

        public IQueryable<TElement> CreateQuery<TElement>(Expression expression)
            => new TestAsyncEnumerable<TElement>(expression);

        public object? Execute(Expression expression)
            => inner.Execute(expression);

        public TResult Execute<TResult>(Expression expression)
            => inner.Execute<TResult>(expression);

        public TResult ExecuteAsync<TResult>(Expression expression, CancellationToken cancellationToken = default)
        {
            var resultType = typeof(TResult).GetGenericArguments().Single();
            var executionResult = typeof(IQueryProvider)
                .GetMethod(nameof(IQueryProvider.Execute), 1, [typeof(Expression)])!
                .MakeGenericMethod(resultType)
                .Invoke(inner, [expression]);

            return (TResult)typeof(Task)
                .GetMethod(nameof(Task.FromResult))!
                .MakeGenericMethod(resultType)
                .Invoke(null, [executionResult])!;
        }
    }

    private sealed class TestAsyncEnumerable<T>(Expression expression) : EnumerableQuery<T>(expression), IAsyncEnumerable<T>, IQueryable<T>
    {
        public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
            => new TestAsyncEnumerator<T>(((IEnumerable<T>)this).GetEnumerator());

        IQueryProvider IQueryable.Provider
            => new TestAsyncQueryProvider<T>(this);
    }

    private sealed class TestAsyncEnumerator<T>(IEnumerator<T> inner) : IAsyncEnumerator<T>
    {
        public T Current => inner.Current;

        public ValueTask DisposeAsync()
        {
            inner.Dispose();
            return ValueTask.CompletedTask;
        }

        public ValueTask<bool> MoveNextAsync()
            => ValueTask.FromResult(inner.MoveNext());
    }
}
