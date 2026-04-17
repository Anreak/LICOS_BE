using System.Collections;
using System.Linq.Expressions;
using FluentAssertions;
using licos_be.Constants;
using licos_be.DTOs.Score;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Models;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;

namespace Licos_BE_Test.Services;

public class GradeSubmissionTests
{
    [Fact]
    public async Task GradeSubmission_Should_Success_WhenValidInput()
    {
        var setup = CreateValidSetup();

        var result = await setup.Service.GradeSubmission(
            setup.Submission.SubmissionId,
            setup.JudgeId,
            setup.Request);

        result.Should().Be("Gửi điểm thành công");
        setup.JudgeScoreSheets.Should().ContainSingle();
        setup.JudgeScoreItems.Should().HaveCount(2);

        var sheet = setup.JudgeScoreSheets.Single();
        sheet.SubmissionId.Should().Be(setup.Submission.SubmissionId);
        sheet.JudgeUserId.Should().Be(setup.JudgeId);
        sheet.IsFinalized.Should().BeTrue();
        sheet.RawTotalScore.Should().Be(17m);
        sheet.NormalizedScore.Should().Be(85m);

        setup.ContextMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        setup.JudgeScoreSheetsSetMock.Verify(
            x => x.AddAsync(It.IsAny<JudgeScoreSheet>(), It.IsAny<CancellationToken>()),
            Times.Once);
        setup.JudgeScoreItemsSetMock.Verify(
            x => x.AddRangeAsync(It.IsAny<IEnumerable<JudgeScoreItem>>(), It.IsAny<CancellationToken>()),
            Times.Once);
        setup.ScoreRepositoryMock.Verify(x => x.BeginTransactionAsync(), Times.Once);
        setup.TransactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        setup.TransactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
        setup.SubmissionRepositoryMock.Verify(
            x => x.UpdateSubmissionStatus(setup.Submission.SubmissionId, SubmissionStatus.Graded),
            Times.Once);
    }

    [Fact]
    public async Task GradeSubmission_Should_Throw_WhenSubmissionNotFound()
    {
        var setup = CreateValidSetup();
        setup.SubmissionRepositoryMock
            .Setup(x => x.GetById(setup.Submission.SubmissionId))
            .ReturnsAsync((Submission?)null);

        Func<Task> act = () => setup.Service.GradeSubmission(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>();
        VerifyNothingPersisted(setup);
    }

    [Fact]
    public async Task GradeSubmission_Should_Throw_WhenCompetitionNotFound()
    {
        var setup = CreateValidSetup();
        setup.Competitions.Clear();

        Func<Task> act = () => setup.Service.GradeSubmission(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>();
        VerifyNothingPersisted(setup);
    }

    [Fact]
    public async Task GradeSubmission_Should_Throw_WhenCompetitionAlreadyPublishedResults()
    {
        var setup = CreateValidSetup();
        setup.Competition.StatusCode = CompetitionStatusCode.StatusResultsPublished;

        Func<Task> act = () => setup.Service.GradeSubmission(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<InvalidOperationException>();
        VerifyNothingPersisted(setup);
    }

    [Fact]
    public async Task GradeSubmission_Should_Throw_WhenSubmissionCloseAtIsNotSet()
    {
        var setup = CreateValidSetup();
        setup.Competition.SubmissionCloseAt = default;

        Func<Task> act = () => setup.Service.GradeSubmission(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>();
        VerifyNothingPersisted(setup);
    }

    [Fact]
    public async Task GradeSubmission_Should_Throw_WhenGradingBeforeSubmissionCloseTime()
    {
        var setup = CreateValidSetup();
        setup.Competition.SubmissionCloseAt = DateTime.UtcNow.AddMinutes(30);

        Func<Task> act = () => setup.Service.GradeSubmission(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<InvalidOperationException>();
        VerifyNothingPersisted(setup);
    }

    [Fact]
    public async Task GradeSubmission_Should_Throw_WhenCompetitionIsClosed()
    {
        var setup = CreateValidSetup();
        setup.Competition.StatusCode = CompetitionStatusCode.Closed;

        Func<Task> act = () => setup.Service.GradeSubmission(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<InvalidOperationException>();
        VerifyNothingPersisted(setup);
    }

    [Fact]
    public async Task GradeSubmission_Should_Throw_WhenJudgeIsNotAssigned()
    {
        var setup = CreateValidSetup();
        setup.CompetitionOrganizerJudges.Clear();

        Func<Task> act = () => setup.Service.GradeSubmission(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>();
        VerifyNothingPersisted(setup);
    }

    [Fact]
    public async Task GradeSubmission_Should_Throw_WhenScoresAreEmpty()
    {
        var setup = CreateValidSetup();
        setup.Request.Scores.Clear();

        Func<Task> act = () => setup.Service.GradeSubmission(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>();
        VerifyNothingPersisted(setup);
    }

    [Fact]
    public async Task GradeSubmission_Should_Throw_WhenAlreadyGradedByThisJudge()
    {
        var setup = CreateValidSetup();
        setup.JudgeScoreSheets.Add(new JudgeScoreSheet
        {
            JudgeScoreSheetId = Guid.NewGuid(),
            CompetitionId = setup.Competition.CompetitionId,
            SubmissionId = setup.Submission.SubmissionId,
            ScoredVersionId = setup.LatestVersion.SubmissionVersionId,
            JudgeUserId = setup.JudgeId,
            IsFinalized = true,
            CreatedAt = DateTime.UtcNow.AddMinutes(-5),
            UpdatedAt = DateTime.UtcNow.AddMinutes(-5),
            RowVersion = new byte[8]
        });

        Func<Task> act = () => setup.Service.GradeSubmission(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>();
        setup.JudgeScoreSheets.Should().HaveCount(1);
        setup.ContextMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GradeSubmission_Should_Throw_WhenNoSubmissionVersionExists()
    {
        var setup = CreateValidSetup();
        setup.Submission.SubmissionVersions.Clear();

        Func<Task> act = () => setup.Service.GradeSubmission(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>();
        VerifyNothingPersisted(setup);
    }

    [Fact]
    public async Task GradeSubmission_Should_Throw_WhenNoCriteriaExists()
    {
        var setup = CreateValidSetup();
        setup.ScoreRepositoryMock
            .Setup(x => x.GetCriteriaByCompetition(setup.Competition.CompetitionId))
            .ReturnsAsync(new List<ScoringCriterion>());

        Func<Task> act = () => setup.Service.GradeSubmission(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>();
        VerifyNothingPersisted(setup);
    }

    [Fact]
    public async Task GradeSubmission_Should_Throw_WhenScoreCountDoesNotMatchCriteriaCount()
    {
        var setup = CreateValidSetup();
        setup.Request.Scores.RemoveAt(1);

        Func<Task> act = () => setup.Service.GradeSubmission(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>();
        VerifyNothingPersisted(setup);
    }

    [Fact]
    public async Task GradeSubmission_Should_Throw_WhenAnyRawScoreIsNull()
    {
        var setup = CreateValidSetup();
        setup.Request.Scores[0].RawScore = null;

        Func<Task> act = () => setup.Service.GradeSubmission(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>();
        VerifyNothingPersisted(setup);
    }

    [Fact]
    public async Task GradeSubmission_Should_Throw_WhenDuplicateCriterionIdsExist()
    {
        var setup = CreateValidSetup();
        setup.Request.Scores[1].CriterionId = setup.Request.Scores[0].CriterionId;

        Func<Task> act = () => setup.Service.GradeSubmission(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>();
        VerifyNothingPersisted(setup);
    }

    [Fact]
    public async Task GradeSubmission_Should_Throw_WhenCriterionIsNotFoundInDictionary()
    {
        var setup = CreateValidSetup();
        setup.Request.Scores[0].CriterionId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

        Func<Task> act = () => setup.Service.GradeSubmission(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>();
        setup.TransactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        setup.TransactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        setup.ContextMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GradeSubmission_Should_Throw_WhenMaxScoreIsNotPositive()
    {
        var setup = CreateValidSetup();
        setup.Criteria[0].MaxScore = 0;

        Func<Task> act = () => setup.Service.GradeSubmission(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>();
        setup.TransactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        setup.ContextMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GradeSubmission_Should_Throw_WhenScoreIsLessThanZero()
    {
        var setup = CreateValidSetup();
        setup.Request.Scores[0].RawScore = -1;

        Func<Task> act = () => setup.Service.GradeSubmission(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>();
        setup.TransactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        setup.ContextMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GradeSubmission_Should_Throw_WhenScoreExceedsMaxScore()
    {
        var setup = CreateValidSetup();
        setup.Request.Scores[0].RawScore = setup.Criteria[0].MaxScore + 1;

        Func<Task> act = () => setup.Service.GradeSubmission(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>();
        setup.TransactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        setup.ContextMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GradeSubmission_Should_Rollback_WhenExceptionOccurs()
    {
        var setup = CreateValidSetup();
        setup.ContextMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("save failed"));

        Func<Task> act = () => setup.Service.GradeSubmission(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        var exception = await act.Should().ThrowAsync<InvalidOperationException>();

        exception.Which.Message.Should().Be("save failed");
        setup.TransactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        setup.TransactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        setup.SubmissionRepositoryMock.Verify(
            x => x.UpdateSubmissionStatus(It.IsAny<Guid>(), It.IsAny<string>()),
            Times.Never);
    }

    private static void VerifyNothingPersisted(GradeSubmissionTestSetup setup)
    {
        setup.JudgeScoreSheets.Should().BeEmpty();
        setup.JudgeScoreItems.Should().BeEmpty();
        setup.ContextMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        setup.SubmissionRepositoryMock.Verify(
            x => x.UpdateSubmissionStatus(It.IsAny<Guid>(), It.IsAny<string>()),
            Times.Never);
        setup.TransactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        setup.TransactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private static GradeSubmissionTestSetup CreateValidSetup()
    {
        var competitionId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var submissionId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var judgeId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var latestVersionId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        var criterionId1 = Guid.Parse("55555555-5555-5555-5555-555555555555");
        var criterionId2 = Guid.Parse("66666666-6666-6666-6666-666666666666");

        var latestVersion = new SubmissionVersion
        {
            SubmissionVersionId = latestVersionId,
            SubmissionId = submissionId,
            VersionNumber = 2,
            SubmittedByUserId = Guid.Parse("77777777-7777-7777-7777-777777777777"),
            SubmittedAt = DateTime.UtcNow.AddDays(-2),
            Title = "Version 2",
            IsValid = true,
            IsLate = false,
            CreatedAt = DateTime.UtcNow.AddDays(-2)
        };

        var submission = new Submission
        {
            SubmissionId = submissionId,
            CompetitionId = competitionId,
            OwnerTypeCode = "INDIVIDUAL",
            Title = "Submission A",
            StatusCode = SubmissionStatus.Submitted,
            LastVersionNumber = 2,
            CreatedByUserId = Guid.Parse("88888888-8888-8888-8888-888888888888"),
            CreatedAt = DateTime.UtcNow.AddDays(-5),
            UpdatedAt = DateTime.UtcNow.AddDays(-1),
            RowVersion = new byte[8],
            SubmissionVersions = new List<SubmissionVersion>
            {
                new()
                {
                    SubmissionVersionId = Guid.Parse("99999999-9999-9999-9999-999999999999"),
                    SubmissionId = submissionId,
                    VersionNumber = 1,
                    SubmittedByUserId = Guid.Parse("77777777-7777-7777-7777-777777777777"),
                    SubmittedAt = DateTime.UtcNow.AddDays(-3),
                    Title = "Version 1",
                    IsValid = true,
                    IsLate = false,
                    CreatedAt = DateTime.UtcNow.AddDays(-3)
                },
                latestVersion
            }
        };

        var competition = new Competition
        {
            CompetitionId = competitionId,
            CompetitionCode = "COMP-11111111",
            Title = "Mocked Competition",
            SubmissionDriveUrl = "https://example.com/submissions",
            StatusCode = CompetitionStatusCode.Judging,
            ParticipationModeCode = "INDIVIDUAL",
            EvaluationModeCode = "WEIGHTED",
            FundingSourceCode = "ORG",
            TotalBudgetVnd = 1000,
            OrganizerWeightPct = 50,
            LikeWeightPct = 50,
            RegistrationOpenAt = DateTime.UtcNow.AddDays(-10),
            RegistrationCloseAt = DateTime.UtcNow.AddDays(-8),
            SubmissionOpenAt = DateTime.UtcNow.AddDays(-7),
            SubmissionCloseAt = DateTime.UtcNow.AddHours(-1),
            ExpectedResultsPublishedAt = DateTime.UtcNow.AddDays(2),
            MentorReviewStatusCode = "APPROVED",
            CreatedByUserId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            CreatedAt = DateTime.UtcNow.AddDays(-12),
            UpdatedAt = DateTime.UtcNow.AddDays(-1),
            RowVersion = new byte[8]
        };

        var assignments = new List<CompetitionOrganizerJudge>
        {
            new()
            {
                CompetitionOrganizerJudgeId = Guid.Parse("12121212-1212-1212-1212-121212121212"),
                CompetitionId = competitionId,
                OrganizerUserId = judgeId,
                AssignedByUserId = Guid.Parse("13131313-1313-1313-1313-131313131313"),
                AssignedAt = DateTime.UtcNow.AddDays(-4)
            }
        };

        var criteria = new List<ScoringCriterion>
        {
            new()
            {
                CriterionId = criterionId1,
                CompetitionId = competitionId,
                CriterionCode = "IDEA",
                CriterionName = "Idea",
                MaxScore = 10,
                WeightPct = 50,
                SortOrder = 1,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-10)
            },
            new()
            {
                CriterionId = criterionId2,
                CompetitionId = competitionId,
                CriterionCode = "EXEC",
                CriterionName = "Execution",
                MaxScore = 10,
                WeightPct = 50,
                SortOrder = 2,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-10)
            }
        };

        var request = new ScoreRequestDto
        {
            Scores = new List<ScoringCriterionDto>
            {
                new() { CriterionId = criterionId1, RawScore = 8, Comment = "Strong idea" },
                new() { CriterionId = criterionId2, RawScore = 9, Comment = "Well executed" }
            }
        };

        var competitions = new List<Competition> { competition };
        var judgeScoreSheets = new List<JudgeScoreSheet>();
        var judgeScoreItems = new List<JudgeScoreItem>();

        var competitionsSetMock = BuildMockDbSet(competitions);
        var assignmentsSetMock = BuildMockDbSet(assignments);
        var judgeScoreSheetsSetMock = BuildMockDbSet(
            judgeScoreSheets,
            onAdd: entity => judgeScoreSheets.Add(entity));
        var judgeScoreItemsSetMock = BuildMockDbSet(
            judgeScoreItems,
            onAddRange: entities => judgeScoreItems.AddRange(entities));

        var transactionMock = new Mock<IDbContextTransaction>();
        transactionMock
            .Setup(x => x.CommitAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        transactionMock
            .Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var contextMock = new Mock<LicosDbContext>();
        contextMock.Setup(x => x.Competitions).Returns(competitionsSetMock.Object);
        contextMock.Setup(x => x.CompetitionOrganizerJudges).Returns(assignmentsSetMock.Object);
        contextMock.Setup(x => x.JudgeScoreSheets).Returns(judgeScoreSheetsSetMock.Object);
        contextMock.Setup(x => x.JudgeScoreItems).Returns(judgeScoreItemsSetMock.Object);
        contextMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var scoreRepositoryMock = new Mock<IScoreRepository>();
        scoreRepositoryMock
            .Setup(x => x.GetCriteriaByCompetition(competitionId))
            .ReturnsAsync(criteria);
        scoreRepositoryMock
            .Setup(x => x.BeginTransactionAsync())
            .ReturnsAsync(transactionMock.Object);

        var submissionRepositoryMock = new Mock<ISubmissionRepository>();
        submissionRepositoryMock
            .Setup(x => x.GetById(submissionId))
            .ReturnsAsync(submission);
        submissionRepositoryMock
            .Setup(x => x.UpdateSubmissionStatus(submissionId, SubmissionStatus.Graded))
            .Returns(Task.CompletedTask);

        var service = new ScoreService(
            contextMock.Object,
            scoreRepositoryMock.Object,
            submissionRepositoryMock.Object,
            new Mock<INotificationService>().Object,
            new Mock<IUserRepository>().Object);

        return new GradeSubmissionTestSetup
        {
            Service = service,
            ContextMock = contextMock,
            ScoreRepositoryMock = scoreRepositoryMock,
            SubmissionRepositoryMock = submissionRepositoryMock,
            TransactionMock = transactionMock,
            Competitions = competitions,
            Competition = competition,
            Submission = submission,
            LatestVersion = latestVersion,
            CompetitionOrganizerJudges = assignments,
            JudgeScoreSheets = judgeScoreSheets,
            JudgeScoreItems = judgeScoreItems,
            Criteria = criteria,
            Request = request,
            JudgeId = judgeId,
            JudgeScoreSheetsSetMock = judgeScoreSheetsSetMock,
            JudgeScoreItemsSetMock = judgeScoreItemsSetMock
        };
    }

    private static Mock<DbSet<T>> BuildMockDbSet<T>(
        List<T> source,
        Action<T>? onAdd = null,
        Action<IEnumerable<T>>? onAddRange = null)
        where T : class
    {
        var queryable = source.AsQueryable();
        var mockSet = new Mock<DbSet<T>>();

        mockSet.As<IAsyncEnumerable<T>>()
            .Setup(x => x.GetAsyncEnumerator(It.IsAny<CancellationToken>()))
            .Returns(() => new TestAsyncEnumerator<T>(source.AsQueryable().GetEnumerator()));

        mockSet.As<IQueryable<T>>()
            .Setup(x => x.Provider)
            .Returns(() => new TestAsyncQueryProvider<T>(source.AsQueryable().Provider));
        mockSet.As<IQueryable<T>>().Setup(x => x.Expression).Returns(() => source.AsQueryable().Expression);
        mockSet.As<IQueryable<T>>().Setup(x => x.ElementType).Returns(() => source.AsQueryable().ElementType);
        mockSet.As<IQueryable<T>>().Setup(x => x.GetEnumerator()).Returns(() => source.AsQueryable().GetEnumerator());

        mockSet
            .Setup(x => x.AddAsync(It.IsAny<T>(), It.IsAny<CancellationToken>()))
            .Callback<T, CancellationToken>((entity, _) => onAdd?.Invoke(entity))
            .Returns<T, CancellationToken>((_, _) => ValueTask.FromResult((EntityEntry<T>)null!));

        mockSet
            .Setup(x => x.AddRangeAsync(It.IsAny<IEnumerable<T>>(), It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<T>, CancellationToken>((entities, _) => onAddRange?.Invoke(entities))
            .Returns(Task.CompletedTask);

        return mockSet;
    }

    private sealed class GradeSubmissionTestSetup
    {
        public required ScoreService Service { get; init; }
        public required Mock<LicosDbContext> ContextMock { get; init; }
        public required Mock<IScoreRepository> ScoreRepositoryMock { get; init; }
        public required Mock<ISubmissionRepository> SubmissionRepositoryMock { get; init; }
        public required Mock<IDbContextTransaction> TransactionMock { get; init; }
        public required List<Competition> Competitions { get; init; }
        public required Competition Competition { get; init; }
        public required Submission Submission { get; init; }
        public required SubmissionVersion LatestVersion { get; init; }
        public required List<CompetitionOrganizerJudge> CompetitionOrganizerJudges { get; init; }
        public required List<JudgeScoreSheet> JudgeScoreSheets { get; init; }
        public required List<JudgeScoreItem> JudgeScoreItems { get; init; }
        public required List<ScoringCriterion> Criteria { get; init; }
        public required ScoreRequestDto Request { get; init; }
        public required Guid JudgeId { get; init; }
        public required Mock<DbSet<JudgeScoreSheet>> JudgeScoreSheetsSetMock { get; init; }
        public required Mock<DbSet<JudgeScoreItem>> JudgeScoreItemsSetMock { get; init; }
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
                .GetMethod(nameof(IQueryProvider.Execute), 1, new[] { typeof(Expression) })!
                .MakeGenericMethod(resultType)
                .Invoke(inner, new object[] { expression });

            return (TResult)typeof(Task)
                .GetMethod(nameof(Task.FromResult))!
                .MakeGenericMethod(resultType)
                .Invoke(null, new[] { executionResult })!;
        }
    }

    private sealed class TestAsyncEnumerable<T>(Expression expression) : EnumerableQuery<T>(expression), IAsyncEnumerable<T>, IQueryable<T>
    {
        public TestAsyncEnumerable(IEnumerable<T> enumerable) : this(enumerable.AsQueryable().Expression)
        {
        }

        public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
            => new TestAsyncEnumerator<T>(((IEnumerable<T>)this).GetEnumerator());

        IQueryProvider IQueryable.Provider => new TestAsyncQueryProvider<T>(this);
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
