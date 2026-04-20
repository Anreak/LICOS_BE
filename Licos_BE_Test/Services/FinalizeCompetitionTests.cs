using System.Collections;
using System.Linq.Expressions;
using FluentAssertions;
using licos_be.Constants;
using licos_be.DTOs.FinalizeCompetition;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;

namespace Licos_BE_Test.Services;

public class FinalizeCompetitionTests
{

    [Fact]
    public async Task FinalizeAsync_Should_Throw_WhenCompetitionNotFound()
    {
        var setup = CreateValidSetup();
        setup.RepoMock
            .Setup(x => x.GetByIdAsync(setup.CompetitionId))
            .ReturnsAsync((Competition?)null);

        Func<Task> act = () => setup.Service.FinalizeAsync(setup.CompetitionId, setup.OwnerId);

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("Không tìm thấy cuộc thi.");
    }

    [Fact]
    public async Task FinalizeAsync_Should_Throw_WhenUserIsNotOwner()
    {
        var setup = CreateValidSetup();
        var nonOwnerId = Guid.Parse("99999999-9999-9999-9999-999999999999");

        Func<Task> act = () => setup.Service.FinalizeAsync(setup.CompetitionId, nonOwnerId);

        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("Không có quyền truy cập.");
    }

    [Fact]
    public async Task FinalizeAsync_Should_Throw_WhenCompetitionAlreadyClosed()
    {
        var setup = CreateValidSetup();
        setup.Competition.StatusCode = CompetitionStatusCode.Closed;

        Func<Task> act = () => setup.Service.FinalizeAsync(setup.CompetitionId, setup.OwnerId);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Cuộc thi đã được hoàn tất.");
    }

    [Fact]
    public async Task FinalizeAsync_Should_Throw_WhenValidateFinalizeRulesAsyncReturnsReasons()
    {
        var setup = CreateValidSetup();
        var serviceMock = new Mock<FinalizeCompetitionService>(
            setup.ContextMock.Object,
            setup.RepoMock.Object,
            setup.LoggerMock.Object,
            setup.NotificationServiceMock.Object,
            setup.PrizeServiceMock.Object,
            setup.CertificateServiceMock.Object) { CallBase = true };

        serviceMock.Protected()
            .Setup<Task<List<string>>>("ValidateFinalizeRulesAsync", setup.CompetitionId, setup.Competition)
            .ReturnsAsync(new List<string> { "Submission vẫn còn mở", "Voting vẫn còn mở" });

        Func<Task> act = () => serviceMock.Object.FinalizeAsync(setup.CompetitionId, setup.OwnerId);

        var exception = await act.Should().ThrowAsync<InvalidOperationException>();
        exception.Which.Message.Should().Contain("Cannot finalize:");
        exception.Which.Message.Should().Contain("Submission vẫn còn mở");
        exception.Which.Message.Should().Contain("Voting vẫn còn mở");
    }

    [Fact]
    public async Task FinalizeAsync_Should_Throw_WhenExecuteUpdateAsyncReturnsZero()
    {
        var setup = CreateValidSetup();
        setup.RepoMock
            .Setup(x => x.FinalizeCompetitionAsync(setup.CompetitionId, setup.OwnerId, It.IsAny<DateTime>()))
            .ReturnsAsync(0);

        Func<Task> act = () => setup.Service.FinalizeAsync(setup.CompetitionId, setup.OwnerId);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Trạng thái cuộc thi đã thay đổi. Vui lòng làm mới trang.");
    }

    [Fact]
    public async Task FinalizeAsync_Should_Rollback_WhenExceptionOccursDuringDbOperation()
    {
        var setup = CreateValidSetup();
        setup.RepoMock
            .Setup(x => x.SaveChangesAsync())
            .ThrowsAsync(new InvalidOperationException("Database error"));

        Func<Task> act = () => setup.Service.FinalizeAsync(setup.CompetitionId, setup.OwnerId);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Database error");

        setup.TransactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        setup.TransactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task FinalizeAsync_Should_SendNotificationsToAllParticipants()
    {
        var setup = CreateValidSetup();

        var result = await setup.Service.FinalizeAsync(setup.CompetitionId, setup.OwnerId);

        setup.NotificationServiceMock.Verify(x => x.NotifyBulkAsync(
            It.Is<List<(Guid, Dictionary<string, string>)>>(payloads =>
                payloads.Count == setup.Participants.Count &&
                payloads.All(p => setup.Participants.Select(cp => cp.UserId).Contains(p.Item1)) &&
                payloads.All(p => p.Item2["CompetitionId"] == setup.CompetitionId.ToString()) &&
                payloads.All(p => p.Item2["title"] == "Cuộc thi đã kết thúc")),
            NotificationTypes.CompetitionClosed, true), Times.Once);
    }

    [Fact]
    public async Task FinalizeAsync_Should_NotFail_WhenNotificationSendingThrowsException()
    {
        var setup = CreateValidSetup();
        setup.NotificationServiceMock
            .Setup(x => x.NotifyBulkAsync(It.IsAny<List<(Guid, Dictionary<string, string>)>>(), It.IsAny<string>(), It.IsAny<bool>()))
            .ThrowsAsync(new Exception("Notification service error"));

        var result = await setup.Service.FinalizeAsync(setup.CompetitionId, setup.OwnerId);

        result.Should().NotBeNull();
        result.CompetitionId.Should().Be(setup.CompetitionId);
        result.StatusCode.Should().Be(CompetitionStatusCode.Closed);

        setup.LoggerMock.Verify(x => x.Log(
            LogLevel.Warning,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, _) => v.ToString()!.Contains("Failed to send completion notifications for competition")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    private static FinalizeCompetitionTestSetup CreateValidSetup()
    {
        var competitionId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var ownerId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var participant1Id = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var participant2Id = Guid.Parse("44444444-4444-4444-4444-444444444444");

        var competition = new Competition
        {
            CompetitionId = competitionId,
            Title = "Test Competition",
            StatusCode = CompetitionStatusCode.Awarding,
            CreatedByUserId = ownerId,
            SubmissionCloseAt = DateTime.UtcNow.AddDays(-1),
            VotingCloseAt = DateTime.UtcNow.AddDays(-1),
            ResultsPublishedAt = DateTime.UtcNow.AddHours(-1),
            AppealCloseAt = DateTime.UtcNow.AddHours(-1),
            AwardedAt = DateTime.UtcNow.AddMinutes(-30),
            CreatedAt = DateTime.UtcNow.AddDays(-10),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        };

        var participants = new List<CompetitionParticipant>
        {
            new() { CompetitionId = competitionId, UserId = participant1Id },
            new() { CompetitionId = competitionId, UserId = participant2Id }
        };

        var auditLogs = new List<AuditLog>();

        var competitionsSetMock = BuildMockDbSet(new List<Competition> { competition });
        var participantsSetMock = BuildMockDbSet(participants);
        var auditLogsSetMock = BuildMockDbSet(
            auditLogs,
            onAdd: entity => auditLogs.Add(entity));

        var transactionMock = new Mock<IDbContextTransaction>();
        transactionMock
            .Setup(x => x.CommitAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        transactionMock
            .Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var contextMock = new Mock<LicosDbContext>();
        contextMock.Setup(x => x.Competitions).Returns(competitionsSetMock.Object);
        contextMock.Setup(x => x.CompetitionParticipants).Returns(participantsSetMock.Object);
        contextMock.Setup(x => x.AuditLogs).Returns(auditLogsSetMock.Object);

        var repoMock = new Mock<IFinalizeRepository>();
        repoMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);
        repoMock
            .Setup(x => x.BeginTransactionAsync())
            .ReturnsAsync(transactionMock.Object);
        repoMock
            .Setup(x => x.FinalizeCompetitionAsync(competitionId, ownerId, It.IsAny<DateTime>()))
            .ReturnsAsync(1);
        repoMock
            .Setup(x => x.SaveChangesAsync())
            .Returns(Task.CompletedTask);

        var loggerMock = new Mock<ILogger<FinalizeCompetitionService>>();
        var notificationServiceMock = new Mock<INotificationService>();
        var prizeServiceMock = new Mock<IPrizeService>();
        var certificateServiceMock = new Mock<ICertificateService>();

        var serviceMock = new Mock<FinalizeCompetitionService>(
            contextMock.Object,
            repoMock.Object,
            loggerMock.Object,
            notificationServiceMock.Object,
            prizeServiceMock.Object,
            certificateServiceMock.Object) { CallBase = true };

        serviceMock.Protected()
            .Setup<Task<List<string>>>("ValidateFinalizeRulesAsync", competitionId, competition)
            .ReturnsAsync(new List<string>());

        return new FinalizeCompetitionTestSetup
        {
            Service = serviceMock.Object,
            ContextMock = contextMock,
            RepoMock = repoMock,
            TransactionMock = transactionMock,
            LoggerMock = loggerMock,
            NotificationServiceMock = notificationServiceMock,
            PrizeServiceMock = prizeServiceMock,
            CertificateServiceMock = certificateServiceMock,
            CompetitionId = competitionId,
            OwnerId = ownerId,
            Competition = competition,
            Participants = participants,
            AuditLogs = auditLogs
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

    private sealed class FinalizeCompetitionTestSetup
    {
        public required FinalizeCompetitionService Service { get; init; }
        public required Mock<LicosDbContext> ContextMock { get; init; }
        public required Mock<IFinalizeRepository> RepoMock { get; init; }
        public required Mock<IDbContextTransaction> TransactionMock { get; init; }
        public required Mock<ILogger<FinalizeCompetitionService>> LoggerMock { get; init; }
        public required Mock<INotificationService> NotificationServiceMock { get; init; }
        public required Mock<IPrizeService> PrizeServiceMock { get; init; }
        public required Mock<ICertificateService> CertificateServiceMock { get; init; }
        public required Guid CompetitionId { get; init; }
        public required Guid OwnerId { get; init; }
        public required Competition Competition { get; init; }
        public required List<CompetitionParticipant> Participants { get; init; }
        public required List<AuditLog> AuditLogs { get; init; }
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
