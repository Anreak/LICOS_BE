//using System.Collections;
//using System.Linq.Expressions;
//using FluentAssertions;
//using licos_be.Constants;
//using licos_be.DTOs.FinalizeCompetition;
//using licos_be.Interfaces.IRepositories;
//using licos_be.Interfaces.IServices;
//using licos_be.Models;
//using licos_be.Services;
//using Microsoft.EntityFrameworkCore;
//using Microsoft.EntityFrameworkCore.ChangeTracking;
//using Microsoft.EntityFrameworkCore.Query;
//using Microsoft.EntityFrameworkCore.Storage;
//using Microsoft.Extensions.Logging;
//using Moq;
//using Moq.Protected;

//namespace Licos_BE_Test.Services;

//public class FinalizeCompetitionTests
//{
//    [Fact]
//    public async Task FinalizeAsync_Should_Success_WhenValidInput()
//    {
//        var setup = CreateSetup();

//        var result = await setup.ServiceMock.Object.FinalizeAsync(setup.CompetitionId, setup.OwnerId);

//        result.CompetitionId.Should().Be(setup.CompetitionId);
//        result.StatusCode.Should().Be(CompetitionStatusCode.Closed);
//        result.ClosedAt.Should().NotBe(default);

//        setup.AuditLogs.Should().ContainSingle();
//        var auditLog = setup.AuditLogs.Single();
//        auditLog.ActorUserId.Should().Be(setup.OwnerId);
//        auditLog.ActionCode.Should().Be("COMPETITION_FINALIZED");
//        auditLog.EntityId.Should().Be(setup.CompetitionId);
//        auditLog.CompetitionId.Should().Be(setup.CompetitionId);

//        setup.FinalizeRepositoryMock.Verify(x => x.FinalizeCompetitionAsync(
//                setup.CompetitionId,
//                setup.OwnerId,
//                It.IsAny<DateTime>()),
//            Times.Once);
//        setup.FinalizeRepositoryMock.Verify(x => x.SaveChangesAsync(), Times.Once);
//        setup.TransactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
//        setup.TransactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
//        setup.NotificationServiceMock.Verify(x => x.NotifyBulkAsync(
//                It.Is<List<(Guid userId, Dictionary<string, string> data)>>(payloads =>
//                    payloads.Count == 2 &&
//                    payloads.Select(p => p.userId).OrderBy(x => x).SequenceEqual(setup.ParticipantIds.OrderBy(x => x))),
//                NotificationTypes.CompetitionClosed,
//                true),
//            Times.Once);
//    }

//    [Fact]
//    public async Task FinalizeAsync_Should_Throw_WhenCompetitionNotFound()
//    {
//        var setup = CreateSetup();
//        setup.FinalizeRepositoryMock
//            .Setup(x => x.GetByIdAsync(setup.CompetitionId))
//            .ReturnsAsync((Competition?)null);

//        Func<Task> act = () => setup.ServiceMock.Object.FinalizeAsync(setup.CompetitionId, setup.OwnerId);

//        await act.Should().ThrowAsync<KeyNotFoundException>();
//        VerifyNoTransactionWork(setup);
//    }

//    [Fact]
//    public async Task FinalizeAsync_Should_Throw_WhenUserIsNotOwner()
//    {
//        var setup = CreateSetup();

//        Func<Task> act = () => setup.ServiceMock.Object.FinalizeAsync(setup.CompetitionId, setup.OtherUserId);

//        await act.Should().ThrowAsync<UnauthorizedAccessException>();
//        VerifyNoTransactionWork(setup);
//    }

//    [Fact]
//    public async Task FinalizeAsync_Should_Throw_WhenCompetitionAlreadyClosed()
//    {
//        var setup = CreateSetup();
//        setup.Competition.StatusCode = CompetitionStatusCode.Closed;

//        Func<Task> act = () => setup.ServiceMock.Object.FinalizeAsync(setup.CompetitionId, setup.OwnerId);

//        await act.Should().ThrowAsync<InvalidOperationException>();
//        VerifyNoTransactionWork(setup);
//    }

//    [Fact]
//    public async Task FinalizeAsync_Should_Throw_WhenValidationReturnsReasons()
//    {
//        var setup = CreateSetup();
//        var reasons = new List<string> { "Missing ranking", "Results not published" };

//        setup.ServiceMock.Protected()
//            .Setup<Task<List<string>>>("ValidateFinalizeRulesAsync", setup.CompetitionId, setup.Competition)
//            .ReturnsAsync(reasons);

//        Func<Task> act = () => setup.ServiceMock.Object.FinalizeAsync(setup.CompetitionId, setup.OwnerId);

//        var exception = await act.Should().ThrowAsync<InvalidOperationException>();

//        exception.Which.Message.Should().Contain("Missing ranking");
//        exception.Which.Message.Should().Contain("Results not published");
//        VerifyLog(setup.LoggerMock, LogLevel.Error, "Finalize blocked for competition", Times.Once());
//        VerifyNoTransactionWork(setup);
//    }

//    [Fact]
//    public async Task FinalizeAsync_Should_Throw_WhenExecuteUpdateReturnsZero()
//    {
//        var setup = CreateSetup();
//        setup.FinalizeRepositoryMock
//            .Setup(x => x.FinalizeCompetitionAsync(setup.CompetitionId, setup.OwnerId, It.IsAny<DateTime>()))
//            .ReturnsAsync(0);

//        Func<Task> act = () => setup.ServiceMock.Object.FinalizeAsync(setup.CompetitionId, setup.OwnerId);

//        var exception = await act.Should().ThrowAsync<InvalidOperationException>();

//        exception.Which.Message.Should().Contain("Trạng thái cuộc thi đã thay đổi");
//        setup.TransactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
//        setup.TransactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
//    }

//    [Fact]
//    public async Task FinalizeAsync_Should_Rollback_WhenExceptionOccurs()
//    {
//        var setup = CreateSetup();
//        setup.FinalizeRepositoryMock
//            .Setup(x => x.SaveChangesAsync())
//            .ThrowsAsync(new InvalidOperationException("save failed"));

//        Func<Task> act = () => setup.ServiceMock.Object.FinalizeAsync(setup.CompetitionId, setup.OwnerId);

//        var exception = await act.Should().ThrowAsync<InvalidOperationException>();

//        exception.Which.Message.Should().Be("save failed");
//        setup.TransactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
//        setup.TransactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
//    }

//    [Fact]
//    public async Task FinalizeAsync_Should_SendNotificationsToAllParticipants()
//    {
//        var setup = CreateSetup();

//        await setup.ServiceMock.Object.FinalizeAsync(setup.CompetitionId, setup.OwnerId);

//        setup.NotificationServiceMock.Verify(x => x.NotifyBulkAsync(
//                It.Is<List<(Guid userId, Dictionary<string, string> data)>>(payloads =>
//                    payloads.Count == 2 &&
//                    payloads.All(p => setup.ParticipantIds.Contains(p.userId)) &&
//                    payloads.All(p => p.data["CompetitionId"] == setup.CompetitionId.ToString()) &&
//                    payloads.All(p => p.data["title"] == "Cuộc thi đã kết thúc")),
//                NotificationTypes.CompetitionClosed,
//                true),
//            Times.Once);
//    }

//    [Fact]
//    public async Task FinalizeAsync_Should_NotFail_WhenNotificationFails()
//    {
//        var setup = CreateSetup();
//        setup.NotificationServiceMock
//            .Setup(x => x.NotifyBulkAsync(
//                It.IsAny<List<(Guid userId, Dictionary<string, string> data)>>(),
//                NotificationTypes.CompetitionClosed,
//                true))
//            .ThrowsAsync(new Exception("notify failed"));

//        var result = await setup.ServiceMock.Object.FinalizeAsync(setup.CompetitionId, setup.OwnerId);

//        result.StatusCode.Should().Be(CompetitionStatusCode.Closed);
//        VerifyLog(setup.LoggerMock, LogLevel.Warning, "Failed to send completion notifications", Times.Once());
//        setup.TransactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
//    }

//    private static void VerifyNoTransactionWork(FinalizeCompetitionTestSetup setup)
//    {
//        setup.FinalizeRepositoryMock.Verify(x => x.BeginTransactionAsync(), Times.Never);
//        setup.FinalizeRepositoryMock.Verify(x => x.FinalizeCompetitionAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<DateTime>()), Times.Never);
//        setup.FinalizeRepositoryMock.Verify(x => x.SaveChangesAsync(), Times.Never);
//        setup.NotificationServiceMock.Verify(x => x.NotifyBulkAsync(
//            It.IsAny<List<(Guid userId, Dictionary<string, string> data)>>(),
//            It.IsAny<string>(),
//            It.IsAny<bool>()), Times.Never);
//    }

//    private static FinalizeCompetitionTestSetup CreateSetup()
//    {
//        var competitionId = Guid.Parse("aaaaaaaa-1111-2222-3333-bbbbbbbbbbbb");
//        var ownerId = Guid.Parse("11111111-2222-3333-4444-555555555555");
//        var otherUserId = Guid.Parse("66666666-7777-8888-9999-aaaaaaaaaaaa");
//        var participantIds = new[]
//        {
//            Guid.Parse("12121212-3434-5656-7878-909090909090"),
//            Guid.Parse("abababab-cdcd-efef-1212-343434343434")
//        };

//        var competition = new Competition
//        {
//            CompetitionId = competitionId,
//            CreatedByUserId = ownerId,
//            StatusCode = CompetitionStatusCode.StatusResultsPublished,
//            PreviousStatusCode = CompetitionStatusCode.Judging,
//            Title = "Spring Hackathon",
//            SubmissionDriveUrl = "https://example.com/drive",
//            ParticipationModeCode = "INDIVIDUAL",
//            EvaluationModeCode = "WEIGHTED",
//            FundingSourceCode = "ORG",
//            TotalBudgetVnd = 1000,
//            OrganizerWeightPct = 50,
//            LikeWeightPct = 50,
//            RegistrationOpenAt = DateTime.UtcNow.AddDays(-10),
//            RegistrationCloseAt = DateTime.UtcNow.AddDays(-8),
//            SubmissionOpenAt = DateTime.UtcNow.AddDays(-7),
//            SubmissionCloseAt = DateTime.UtcNow.AddDays(-5),
//            ExpectedResultsPublishedAt = DateTime.UtcNow.AddDays(1),
//            MentorReviewStatusCode = "APPROVED",
//            CreatedAt = DateTime.UtcNow.AddDays(-12),
//            UpdatedAt = DateTime.UtcNow.AddDays(-1),
//            RowVersion = new byte[8]
//        };

//        var participants = participantIds.Select(userId => new CompetitionParticipant
//        {
//            ParticipantId = Guid.NewGuid(),
//            CompetitionId = competitionId,
//            UserId = userId,
//            RegistrationStatusCode = "REGISTERED",
//            RegisteredAt = DateTime.UtcNow.AddDays(-6),
//            CreatedAt = DateTime.UtcNow.AddDays(-6),
//            RowVersion = new byte[8]
//        }).ToList();

//        var auditLogs = new List<AuditLog>();
//        var participantSetMock = BuildMockDbSet(participants);
//        var auditLogSetMock = BuildMockDbSet(
//            auditLogs,
//            onAdd: entity => auditLogs.Add(entity));

//        var contextMock = new Mock<LicosDbContext>();
//        contextMock.Setup(x => x.CompetitionParticipants).Returns(participantSetMock.Object);
//        contextMock.Setup(x => x.AuditLogs).Returns(auditLogSetMock.Object);

//        var transactionMock = new Mock<IDbContextTransaction>();
//        transactionMock.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
//        transactionMock.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

//        var finalizeRepositoryMock = new Mock<IFinalizeRepository>();
//        finalizeRepositoryMock.Setup(x => x.GetByIdAsync(competitionId)).ReturnsAsync(competition);
//        finalizeRepositoryMock.Setup(x => x.BeginTransactionAsync()).ReturnsAsync(transactionMock.Object);
//        finalizeRepositoryMock.Setup(x => x.FinalizeCompetitionAsync(competitionId, ownerId, It.IsAny<DateTime>())).ReturnsAsync(1);
//        finalizeRepositoryMock.Setup(x => x.SaveChangesAsync()).Returns(Task.CompletedTask);

//        var notificationServiceMock = new Mock<INotificationService>();
//        notificationServiceMock
//            .Setup(x => x.NotifyBulkAsync(
//                It.IsAny<List<(Guid userId, Dictionary<string, string> data)>>(),
//                It.IsAny<string>(),
//                It.IsAny<bool>()))
//            .Returns(Task.CompletedTask);

//        var loggerMock = new Mock<ILogger<FinalizeCompetitionService>>();

//        var serviceMock = new Mock<FinalizeCompetitionService>(
//            contextMock.Object,
//            finalizeRepositoryMock.Object,
//            loggerMock.Object,
//            notificationServiceMock.Object)
//        {
//            CallBase = true
//        };

//        serviceMock.Protected()
//            .Setup<Task<List<string>>>("ValidateFinalizeRulesAsync", competitionId, competition)
//            .ReturnsAsync(new List<string>());

//        return new FinalizeCompetitionTestSetup
//        {
//            ServiceMock = serviceMock,
//            ContextMock = contextMock,
//            FinalizeRepositoryMock = finalizeRepositoryMock,
//            NotificationServiceMock = notificationServiceMock,
//            LoggerMock = loggerMock,
//            TransactionMock = transactionMock,
//            Competition = competition,
//            CompetitionId = competitionId,
//            OwnerId = ownerId,
//            OtherUserId = otherUserId,
//            ParticipantIds = participantIds,
//            AuditLogs = auditLogs
//        };
//    }

//    private static Mock<DbSet<T>> BuildMockDbSet<T>(
//        List<T> source,
//        Action<T>? onAdd = null)
//        where T : class
//    {
//        var mockSet = new Mock<DbSet<T>>();

//        mockSet.As<IAsyncEnumerable<T>>()
//            .Setup(x => x.GetAsyncEnumerator(It.IsAny<CancellationToken>()))
//            .Returns(() => new TestAsyncEnumerator<T>(source.AsQueryable().GetEnumerator()));

//        mockSet.As<IQueryable<T>>()
//            .Setup(x => x.Provider)
//            .Returns(() => new TestAsyncQueryProvider<T>(source.AsQueryable().Provider));
//        mockSet.As<IQueryable<T>>().Setup(x => x.Expression).Returns(() => source.AsQueryable().Expression);
//        mockSet.As<IQueryable<T>>().Setup(x => x.ElementType).Returns(() => source.AsQueryable().ElementType);
//        mockSet.As<IQueryable<T>>().Setup(x => x.GetEnumerator()).Returns(() => source.AsQueryable().GetEnumerator());

//        mockSet
//            .Setup(x => x.Add(It.IsAny<T>()))
//            .Callback<T>(entity => onAdd?.Invoke(entity))
//            .Returns((EntityEntry<T>)null!);

//        return mockSet;
//    }

//    private static void VerifyLog<T>(
//        Mock<ILogger<T>> loggerMock,
//        LogLevel level,
//        string expectedMessageFragment,
//        Times times)
//    {
//        loggerMock.Verify(
//            x => x.Log(
//                level,
//                It.IsAny<EventId>(),
//                It.Is<It.IsAnyType>((v, _) => v.ToString()!.Contains(expectedMessageFragment)),
//                It.IsAny<Exception>(),
//                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
//            times);
//    }

//    private sealed class FinalizeCompetitionTestSetup
//    {
//        public required Mock<FinalizeCompetitionService> ServiceMock { get; init; }
//        public required Mock<LicosDbContext> ContextMock { get; init; }
//        public required Mock<IFinalizeRepository> FinalizeRepositoryMock { get; init; }
//        public required Mock<INotificationService> NotificationServiceMock { get; init; }
//        public required Mock<ILogger<FinalizeCompetitionService>> LoggerMock { get; init; }
//        public required Mock<IDbContextTransaction> TransactionMock { get; init; }
//        public required Competition Competition { get; init; }
//        public required Guid CompetitionId { get; init; }
//        public required Guid OwnerId { get; init; }
//        public required Guid OtherUserId { get; init; }
//        public required IReadOnlyCollection<Guid> ParticipantIds { get; init; }
//        public required List<AuditLog> AuditLogs { get; init; }
//    }

//    private sealed class TestAsyncQueryProvider<TEntity>(IQueryProvider inner) : IAsyncQueryProvider
//    {
//        public IQueryable CreateQuery(Expression expression) => new TestAsyncEnumerable<TEntity>(expression);

//        public IQueryable<TElement> CreateQuery<TElement>(Expression expression) => new TestAsyncEnumerable<TElement>(expression);

//        public object? Execute(Expression expression) => inner.Execute(expression);

//        public TResult Execute<TResult>(Expression expression) => inner.Execute<TResult>(expression);

//        public TResult ExecuteAsync<TResult>(Expression expression, CancellationToken cancellationToken = default)
//        {
//            var resultType = typeof(TResult).GetGenericArguments().Single();
//            var executionResult = typeof(IQueryProvider)
//                .GetMethod(nameof(IQueryProvider.Execute), 1, new[] { typeof(Expression) })!
//                .MakeGenericMethod(resultType)
//                .Invoke(inner, new object[] { expression });

//            return (TResult)typeof(Task)
//                .GetMethod(nameof(Task.FromResult))!
//                .MakeGenericMethod(resultType)
//                .Invoke(null, new[] { executionResult })!;
//        }
//    }

//    private sealed class TestAsyncEnumerable<T>(Expression expression) : EnumerableQuery<T>(expression), IAsyncEnumerable<T>, IQueryable<T>
//    {
//        public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
//            => new TestAsyncEnumerator<T>(((IEnumerable<T>)this).GetEnumerator());

//        IQueryProvider IQueryable.Provider => new TestAsyncQueryProvider<T>(this);
//    }

//    private sealed class TestAsyncEnumerator<T>(IEnumerator<T> inner) : IAsyncEnumerator<T>
//    {
//        public T Current => inner.Current;

//        public ValueTask DisposeAsync()
//        {
//            inner.Dispose();
//            return ValueTask.CompletedTask;
//        }

//        public ValueTask<bool> MoveNextAsync() => ValueTask.FromResult(inner.MoveNext());
//    }
//}
