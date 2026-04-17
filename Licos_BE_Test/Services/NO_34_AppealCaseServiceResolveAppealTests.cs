using System.Collections;
using System.Linq.Expressions;
using FluentAssertions;
using licos_be.DTOs.Appeal;
using licos_be.Models;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using Moq;

namespace Licos_BE_Test;

public class AppealCaseServiceResolveAppealAsyncTests
{
    [Fact]
    public async Task ResolveAppealAsync_AppealCaseDoesNotExist_ThrowsInvalidOperationException()
    {
        // Arrange
        var organizerUserId = Guid.NewGuid();
        var appealCaseId = Guid.NewGuid();
        var dto = new ResolveAppealCaseDto
        {
            ActionTaken = "APPROVED",
            ResolutionSummary = "Resolved"
        };

        var dbMock = new Mock<LicosDbContext>();
        dbMock.Setup(x => x.AppealCases).Returns(BuildMockDbSet(new List<AppealCase>()).Object);

        var service = new AppealCaseService(dbMock.Object);

        // Act
        var act = async () => await service.ResolveAppealAsync(organizerUserId, appealCaseId, dto);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Không tìm thấy trường hợp khiếu nại.");
    }

    [Theory]
    [InlineData("PROCESSED")]
    [InlineData("REJECTED")]
    [InlineData("CLOSED")]
    public async Task ResolveAppealAsync_AppealNotInProcessingStatus_ThrowsInvalidOperationException(string status)
    {
        // Arrange
        var organizerUserId = Guid.NewGuid();
        var appealCaseId = Guid.NewGuid();
        var appeal = CreateAppealCase(appealCaseId, Guid.NewGuid(), status, 1, 0, new List<AppealEvent>(), CreateOfficialScore(88m, 2));

        var dbMock = new Mock<LicosDbContext>();
        dbMock.Setup(x => x.AppealCases).Returns(BuildMockDbSet(new List<AppealCase> { appeal }).Object);

        var service = new AppealCaseService(dbMock.Object);

        // Act
        var act = async () => await service.ResolveAppealAsync(organizerUserId, appealCaseId, new ResolveAppealCaseDto { ActionTaken = "APPROVED" });

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"Trường hợp khiếu nại đã ở trạng thái {status}.");
    }

    [Fact]
    public async Task ResolveAppealAsync_OrganizerIsNotAssignedJudge_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        var organizerUserId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var appealCaseId = Guid.NewGuid();
        var appeal = CreateAppealCase(appealCaseId, competitionId, "PROCESSING", 2, 0, new List<AppealEvent>(), CreateOfficialScore(76m, 4));

        var dbMock = new Mock<LicosDbContext>();
        dbMock.Setup(x => x.AppealCases).Returns(BuildMockDbSet(new List<AppealCase> { appeal }).Object);
        dbMock.Setup(x => x.CompetitionOrganizerJudges).Returns(BuildMockDbSet(new List<CompetitionOrganizerJudge>()).Object);

        var service = new AppealCaseService(dbMock.Object);

        // Act
        var act = async () => await service.ResolveAppealAsync(organizerUserId, appealCaseId, new ResolveAppealCaseDto { ActionTaken = "APPROVED" });

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("Chỉ những giám khảo được chỉ định mới có thể giải quyết khiếu nại này.");
    }

    [Fact]
    public async Task ResolveAppealAsync_JudgeAlreadyResolved_ThrowsInvalidOperationException()
    {
        // Arrange
        var organizerUserId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var appealCaseId = Guid.NewGuid();
        var events = new List<AppealEvent>
        {
            CreateAppealEvent(appealCaseId, "APPROVED", organizerUserId, oldValue: "75", newValue: "80")
        };
        var appeal = CreateAppealCase(appealCaseId, competitionId, "PROCESSING", 2, 1, events, CreateOfficialScore(80m, 3));

        var judges = new List<CompetitionOrganizerJudge>
        {
            CreateJudge(competitionId, organizerUserId)
        };

        var dbMock = new Mock<LicosDbContext>();
        dbMock.Setup(x => x.AppealCases).Returns(BuildMockDbSet(new List<AppealCase> { appeal }).Object);
        dbMock.Setup(x => x.CompetitionOrganizerJudges).Returns(BuildMockDbSet(judges).Object);

        var service = new AppealCaseService(dbMock.Object);

        // Act
        var act = async () => await service.ResolveAppealAsync(organizerUserId, appealCaseId, new ResolveAppealCaseDto { ActionTaken = "REJECTED" });

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Bạn đã xử lý khiếu nại này rồi.");
    }

    [Fact]
    public async Task ResolveAppealAsync_ApprovedWithOriginalFinalScore_UpdatesSubmittedBaselineAndAddsApprovedEvent()
    {
        // Arrange
        var organizerUserId = Guid.NewGuid();
        var requesterId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var appealCaseId = Guid.NewGuid();
        var submittedEvent = CreateAppealEvent(appealCaseId, "SUBMITTED", requesterId, oldValue: "60", newValue: null);
        var events = new List<AppealEvent> { submittedEvent };
        var officialScore = CreateOfficialScore(90m, 1);
        var appeal = CreateAppealCase(appealCaseId, competitionId, "PROCESSING", 3, 0, events, officialScore);

        var capturedEvents = new List<AppealEvent>();
        var judges = new List<CompetitionOrganizerJudge> { CreateJudge(competitionId, organizerUserId) };

        var dbMock = new Mock<LicosDbContext>();
        dbMock.Setup(x => x.AppealCases).Returns(BuildMockDbSet(new List<AppealCase> { appeal }).Object);
        dbMock.Setup(x => x.CompetitionOrganizerJudges).Returns(BuildMockDbSet(judges).Object);
        dbMock.Setup(x => x.AppealEvents).Returns(BuildCaptureDbSet(capturedEvents).Object);
        dbMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var service = new AppealCaseService(dbMock.Object);
        var dto = new ResolveAppealCaseDto
        {
            ActionTaken = "approved",
            ResolutionSummary = "Accepted",
            OriginalFinalScore = 80m
        };

        // Act
        var response = await service.ResolveAppealAsync(organizerUserId, appealCaseId, dto);

        // Assert
        submittedEvent.OldValue.Should().Be("80");
        capturedEvents.Should().ContainSingle();
        capturedEvents.Single().EventTypeCode.Should().Be("APPROVED");
        capturedEvents.Single().EventByUserId.Should().Be(organizerUserId);
        capturedEvents.Single().EventNote.Should().Be("Accepted");
        capturedEvents.Single().OldValue.Should().Be("80");
        capturedEvents.Single().NewValue.Should().Be("90");

        appeal.TotalJudgesResponded.Should().Be(1);
        appeal.StatusCode.Should().Be("PROCESSING");
        appeal.ResolvedAt.Should().BeNull();
        appeal.ClosedAt.Should().BeNull();

        response.StatusCode.Should().Be("PROCESSING");
        response.OfficialScoreValue.Should().Be(90m);

        dbMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ResolveAppealAsync_ActionTakenNotRejected_DefaultsToApprovedAndUsesSubmittedOldValueFallback()
    {
        // Arrange
        var organizerUserId = Guid.NewGuid();
        var requesterId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var appealCaseId = Guid.NewGuid();
        var submittedEvent = CreateAppealEvent(appealCaseId, "SUBMITTED", requesterId, oldValue: "77.5", newValue: null);
        var events = new List<AppealEvent> { submittedEvent };
        var appeal = CreateAppealCase(appealCaseId, competitionId, "PROCESSING", 2, 0, events, CreateOfficialScore(81m, 2));

        var capturedEvents = new List<AppealEvent>();
        var judges = new List<CompetitionOrganizerJudge> { CreateJudge(competitionId, organizerUserId) };

        var dbMock = new Mock<LicosDbContext>();
        dbMock.Setup(x => x.AppealCases).Returns(BuildMockDbSet(new List<AppealCase> { appeal }).Object);
        dbMock.Setup(x => x.CompetitionOrganizerJudges).Returns(BuildMockDbSet(judges).Object);
        dbMock.Setup(x => x.AppealEvents).Returns(BuildCaptureDbSet(capturedEvents).Object);
        dbMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var service = new AppealCaseService(dbMock.Object);

        // Act
        await service.ResolveAppealAsync(organizerUserId, appealCaseId, new ResolveAppealCaseDto
        {
            ActionTaken = "something-else",
            ResolutionSummary = "Resolved without explicit original score"
        });

        // Assert
        capturedEvents.Should().ContainSingle();
        capturedEvents.Single().EventTypeCode.Should().Be("APPROVED");
        capturedEvents.Single().OldValue.Should().Be("77.5");
        capturedEvents.Single().NewValue.Should().Be("81");
        submittedEvent.OldValue.Should().Be("77.5");
    }

    [Fact]
    public async Task ResolveAppealAsync_RejectedWhenLastJudgeResponds_SetsRejectedStatusAndFinalScore()
    {
        // Arrange
        var organizerUserId = Guid.NewGuid();
        var requesterId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var appealCaseId = Guid.NewGuid();

        var events = new List<AppealEvent>
        {
            CreateAppealEvent(appealCaseId, "SUBMITTED", requesterId, oldValue: "70", newValue: null)
        };

        var officialScore = CreateOfficialScore(70m, 5);
        var appeal = CreateAppealCase(appealCaseId, competitionId, "PROCESSING", 1, 0, events, officialScore);

        var capturedEvents = new List<AppealEvent>();
        var judges = new List<CompetitionOrganizerJudge> { CreateJudge(competitionId, organizerUserId) };

        var dbMock = new Mock<LicosDbContext>();
        dbMock.Setup(x => x.AppealCases).Returns(BuildMockDbSet(new List<AppealCase> { appeal }).Object);
        dbMock.Setup(x => x.CompetitionOrganizerJudges).Returns(BuildMockDbSet(judges).Object);
        dbMock.Setup(x => x.AppealEvents).Returns(BuildCaptureDbSet(capturedEvents).Object);
        dbMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var service = new AppealCaseService(dbMock.Object);

        // Act
        var response = await service.ResolveAppealAsync(organizerUserId, appealCaseId, new ResolveAppealCaseDto
        {
            ActionTaken = "REJECTED",
            ResolutionSummary = "Rejected"
        });

        // Assert
        capturedEvents.Should().ContainSingle();
        capturedEvents.Single().EventTypeCode.Should().Be("REJECTED");
        capturedEvents.Single().OldValue.Should().Be("70");
        capturedEvents.Single().NewValue.Should().Be("70");

        appeal.FinalResolvedScore.Should().Be(70m);
        appeal.StatusCode.Should().Be("REJECTED");
        appeal.ResolutionSummary.Should().Be("Tất cả giám khảo đã từ chối khiếu nại. Giữ nguyên điểm cũ.");
        appeal.ResolvedAt.Should().NotBeNull();
        appeal.ClosedAt.Should().NotBeNull();

        officialScore.FinalScore.Should().Be(70m);
        officialScore.UpdatedByUserId.Should().Be(organizerUserId);
        appeal.OldFinalScore.Should().Be(70m);
        appeal.OldRankNumber.Should().Be(5);

        response.StatusCode.Should().Be("REJECTED");
        response.FinalResolvedScore.Should().Be(70m);
    }

    [Fact]
    public async Task ResolveAppealAsync_LastJudgeWithMixedDecisions_SetsProcessedAndAveragesScores()
    {
        // Arrange
        var organizerUserId = Guid.NewGuid();
        var requesterId = Guid.NewGuid();
        var anotherJudgeId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var appealCaseId = Guid.NewGuid();

        var events = new List<AppealEvent>
        {
            CreateAppealEvent(appealCaseId, "SUBMITTED", requesterId, oldValue: "80", newValue: null),
            CreateAppealEvent(appealCaseId, "REJECTED", anotherJudgeId, oldValue: "80", newValue: "80")
        };

        var officialScore = CreateOfficialScore(90m, 2);
        var appeal = CreateAppealCase(appealCaseId, competitionId, "PROCESSING", 2, 1, events, officialScore);

        var capturedEvents = new List<AppealEvent>();
        var judges = new List<CompetitionOrganizerJudge> { CreateJudge(competitionId, organizerUserId) };

        var dbMock = new Mock<LicosDbContext>();
        dbMock.Setup(x => x.AppealCases).Returns(BuildMockDbSet(new List<AppealCase> { appeal }).Object);
        dbMock.Setup(x => x.CompetitionOrganizerJudges).Returns(BuildMockDbSet(judges).Object);
        dbMock.Setup(x => x.AppealEvents).Returns(BuildCaptureDbSet(capturedEvents).Object);
        dbMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var service = new AppealCaseService(dbMock.Object);

        // Act
        var response = await service.ResolveAppealAsync(organizerUserId, appealCaseId, new ResolveAppealCaseDto
        {
            ActionTaken = "APPROVED",
            ResolutionSummary = "Approved with adjustment",
            OriginalFinalScore = 80m
        });

        // Assert
        appeal.FinalResolvedScore.Should().Be(85m);
        appeal.StatusCode.Should().Be("PROCESSED");
        appeal.ResolutionSummary.Should().Be("Điểm cuối cùng sau khi xử lý khiếu nại: 85");
        officialScore.FinalScore.Should().Be(85m);
        officialScore.UpdatedByUserId.Should().Be(organizerUserId);

        capturedEvents.Should().ContainSingle();
        capturedEvents.Single().EventTypeCode.Should().Be("APPROVED");
        capturedEvents.Single().OldValue.Should().Be("80");
        capturedEvents.Single().NewValue.Should().Be("90");

        response.StatusCode.Should().Be("PROCESSED");
        response.FinalResolvedScore.Should().Be(85m);
    }

    [Fact]
    public async Task ResolveAppealAsync_LastJudgeWithUnparseableScores_KeepsFinalResolvedScoreNullButStillProcesses()
    {
        // Arrange
        var organizerUserId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var appealCaseId = Guid.NewGuid();
        var anotherJudgeId = Guid.NewGuid();

        var events = new List<AppealEvent>
        {
            CreateAppealEvent(appealCaseId, "REJECTED", anotherJudgeId, oldValue: "bad-decimal", newValue: null)
        };

        var appeal = CreateAppealCase(appealCaseId, competitionId, "PROCESSING", 2, 1, events, officialScore: null);

        var capturedEvents = new List<AppealEvent>();
        var judges = new List<CompetitionOrganizerJudge> { CreateJudge(competitionId, organizerUserId) };

        var dbMock = new Mock<LicosDbContext>();
        dbMock.Setup(x => x.AppealCases).Returns(BuildMockDbSet(new List<AppealCase> { appeal }).Object);
        dbMock.Setup(x => x.CompetitionOrganizerJudges).Returns(BuildMockDbSet(judges).Object);
        dbMock.Setup(x => x.AppealEvents).Returns(BuildCaptureDbSet(capturedEvents).Object);
        dbMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var service = new AppealCaseService(dbMock.Object);

        // Act
        var response = await service.ResolveAppealAsync(organizerUserId, appealCaseId, new ResolveAppealCaseDto
        {
            ActionTaken = "APPROVED",
            ResolutionSummary = "Cannot calculate due to bad history"
        });

        // Assert
        capturedEvents.Should().ContainSingle();
        capturedEvents.Single().EventTypeCode.Should().Be("APPROVED");
        capturedEvents.Single().OldValue.Should().BeNull();
        capturedEvents.Single().NewValue.Should().BeNull();

        appeal.FinalResolvedScore.Should().BeNull();
        appeal.StatusCode.Should().Be("PROCESSED");
        appeal.ResolutionSummary.Should().Be("Điểm cuối cùng sau khi xử lý khiếu nại: ");
        appeal.ResolvedAt.Should().NotBeNull();
        appeal.ClosedAt.Should().NotBeNull();

        response.StatusCode.Should().Be("PROCESSED");
        response.FinalResolvedScore.Should().BeNull();
    }

    private static AppealCase CreateAppealCase(
        Guid appealCaseId,
        Guid competitionId,
        string statusCode,
        int totalJudgesRequired,
        int totalJudgesResponded,
        List<AppealEvent> events,
        OfficialScore? officialScore)
    {
        return new AppealCase
        {
            AppealCaseId = appealCaseId,
            CompetitionId = competitionId,
            SubmissionId = Guid.NewGuid(),
            RequesterUserId = Guid.NewGuid(),
            DirectConversationId = Guid.NewGuid(),
            OfficialScoreId = officialScore?.OfficialScoreId,
            StatusCode = statusCode,
            SubmittedAt = DateTime.UtcNow.AddDays(-1),
            AppealReason = "Review",
            TotalJudgesRequired = totalJudgesRequired,
            TotalJudgesResponded = totalJudgesResponded,
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1),
            OldFinalScore = officialScore?.FinalScore ?? 0m,
            OldRankNumber = officialScore?.RankNumber,
            RowVersion = [1],
            OfficialScore = officialScore,
            AppealEvents = events,
            RequesterUser = new User
            {
                UserId = Guid.NewGuid(),
                Email = "requester@example.com",
                FullName = "Requester",
                Status = "ACTIVE",
                CreatedAt = DateTime.UtcNow,
                RowVersion = [1]
            }
        };
    }

    private static AppealEvent CreateAppealEvent(Guid appealCaseId, string eventTypeCode, Guid eventByUserId, string? oldValue, string? newValue)
    {
        return new AppealEvent
        {
            AppealEventId = Guid.NewGuid(),
            AppealCaseId = appealCaseId,
            EventTypeCode = eventTypeCode,
            EventByUserId = eventByUserId,
            EventAt = DateTime.UtcNow.AddMinutes(-10),
            EventNote = "note",
            OldValue = oldValue,
            NewValue = newValue
        };
    }

    private static OfficialScore CreateOfficialScore(decimal finalScore, int? rankNumber)
    {
        return new OfficialScore
        {
            OfficialScoreId = Guid.NewGuid(),
            SubmissionId = Guid.NewGuid(),
            CompetitionId = Guid.NewGuid(),
            ScoredVersionId = Guid.NewGuid(),
            FinalScore = finalScore,
            RankNumber = rankNumber,
            IsPublished = true,
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1),
            RowVersion = [1],
            ScoredVersion = null!,
            Submission = null!
        };
    }

    private static CompetitionOrganizerJudge CreateJudge(Guid competitionId, Guid organizerUserId)
    {
        return new CompetitionOrganizerJudge
        {
            CompetitionOrganizerJudgeId = Guid.NewGuid(),
            CompetitionId = competitionId,
            OrganizerUserId = organizerUserId,
            AssignedByUserId = Guid.NewGuid(),
            AssignedAt = DateTime.UtcNow,
            AssignedByUser = null!,
            Competition = null!,
            OrganizerUser = null!
        };
    }

    private static Mock<DbSet<T>> BuildCaptureDbSet<T>(ICollection<T> sink) where T : class
    {
        var dbSetMock = BuildMockDbSet(new List<T>());
        dbSetMock.Setup(m => m.Add(It.IsAny<T>()))
            .Callback<T>(sink.Add)
            .Returns((T _) => null!);

        return dbSetMock;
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
            .Returns((CancellationToken _) => new TestAsyncEnumerator<T>(queryable.GetEnumerator()));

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
