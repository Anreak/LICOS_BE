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

public class AppealCaseServiceTests
{
    [Fact]
    public async Task CreateAppealAsync_CompetitionDoesNotExist_ThrowsInvalidOperationException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var dto = new CreateAppealCaseDto
        {
            CompetitionId = Guid.NewGuid(),
            AppealReason = "Need review"
        };

        var contextMock = new Mock<LicosDbContext>();
        contextMock.Setup(x => x.Competitions).Returns(BuildMockDbSet(new List<Competition>()).Object);

        var service = new AppealCaseService(contextMock.Object);

        // Act
        var act = async () => await service.CreateAppealAsync(userId, dto);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Không tìm thấy Competition.");
    }

    [Fact]
    public async Task CreateAppealAsync_AppealWindowClosed_ThrowsInvalidOperationException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var competition = CreateCompetition(competitionId, Guid.NewGuid(), DateTime.UtcNow.AddMinutes(-1), "Competition");

        var dto = new CreateAppealCaseDto
        {
            CompetitionId = competitionId,
            AppealReason = "Need review"
        };

        var contextMock = new Mock<LicosDbContext>();
        contextMock.Setup(x => x.Competitions).Returns(BuildMockDbSet(new List<Competition> { competition }).Object);

        var service = new AppealCaseService(contextMock.Object);

        // Act
        var act = async () => await service.CreateAppealAsync(userId, dto);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Thời hạn khiếu nại cho cuộc thi này đã kết thúc.");
    }

    [Fact]
    public async Task CreateAppealAsync_UserHasNoSubmission_ThrowsInvalidOperationException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var competition = CreateCompetition(competitionId, Guid.NewGuid(), DateTime.UtcNow.AddDays(2), "Competition");

        var dto = new CreateAppealCaseDto
        {
            CompetitionId = competitionId,
            AppealReason = "Need review"
        };

        var contextMock = new Mock<LicosDbContext>();
        contextMock.Setup(x => x.Competitions).Returns(BuildMockDbSet(new List<Competition> { competition }).Object);
        contextMock.Setup(x => x.Submissions).Returns(BuildMockDbSet(new List<Submission>()).Object);

        var service = new AppealCaseService(contextMock.Object);

        // Act
        var act = async () => await service.CreateAppealAsync(userId, dto);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Bạn chưa gửi bài dự thi nào cho cuộc thi này.");
    }

    [Fact]
    public async Task CreateAppealAsync_ValidDataWithOfficialScore_AddsConversationParticipantsAndReturnsResponse()
    {
        // Arrange
        var requesterId = Guid.NewGuid();
        var organizerId = Guid.NewGuid();
        var judge1Id = Guid.NewGuid();
        var judge2Id = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var longTitle = new string('A', 260);

        var competition = CreateCompetition(competitionId, organizerId, DateTime.UtcNow.AddDays(5), longTitle);
        var submission = CreateSubmission(submissionId, competitionId, requesterId);
        var officialScore = CreateOfficialScore(submissionId, competitionId, 88.75m, 2);

        var judges = new List<CompetitionOrganizerJudge>
        {
            CreateJudge(competitionId, requesterId),
            CreateJudge(competitionId, organizerId),
            CreateJudge(competitionId, judge1Id),
            CreateJudge(competitionId, judge1Id),
            CreateJudge(competitionId, judge2Id)
        };

        var dto = new CreateAppealCaseDto
        {
            CompetitionId = competitionId,
            AppealReason = "Please re-check score",
            TargetScoreComponent = "Accuracy"
        };

        var conversations = new List<Conversation>();
        var participants = new List<ConversationParticipant>();
        var appealCases = new List<AppealCase>();
        var appealEvents = new List<AppealEvent>();

        var contextMock = new Mock<LicosDbContext>();
        contextMock.Setup(x => x.Competitions).Returns(BuildMockDbSet(new List<Competition> { competition }).Object);
        contextMock.Setup(x => x.Submissions).Returns(BuildMockDbSet(new List<Submission> { submission }).Object);
        contextMock.Setup(x => x.OfficialScores).Returns(BuildMockDbSet(new List<OfficialScore> { officialScore }).Object);
        contextMock.Setup(x => x.CompetitionOrganizerJudges).Returns(BuildMockDbSet(judges).Object);
        contextMock.Setup(x => x.Conversations).Returns(BuildCaptureDbSet(conversations).Object);
        contextMock.Setup(x => x.ConversationParticipants).Returns(BuildCaptureDbSet(participants).Object);
        contextMock.Setup(x => x.AppealCases).Returns(BuildCaptureDbSet(appealCases).Object);
        contextMock.Setup(x => x.AppealEvents).Returns(BuildCaptureDbSet(appealEvents).Object);
        contextMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var service = new AppealCaseService(contextMock.Object);

        // Act
        var response = await service.CreateAppealAsync(requesterId, dto);

        // Assert
        response.CompetitionId.Should().Be(competitionId);
        response.SubmissionId.Should().Be(submissionId);
        response.StatusCode.Should().Be("PROCESSING");
        response.AppealReason.Should().Be(dto.AppealReason);
        response.OfficialScoreValue.Should().Be(88.75m);
        response.RankNumber.Should().Be(2);
        response.OldFinalScore.Should().Be(88.75m);
        response.OldRankNumber.Should().Be(2);
        response.TotalJudgesRequired.Should().Be(5);
        response.TotalJudgesResponded.Should().Be(0);
        response.Events.Should().ContainSingle();
        response.Events.Single().EventTypeCode.Should().Be("SUBMITTED");
        response.Events.Single().EventNote.Should().Be("Đã gửi khiếu nại cho mục: Accuracy");
        response.Events.Single().OldValue.Should().Be("88.75");

        conversations.Should().ContainSingle();
        conversations.Single().Title.Length.Should().Be(200);
        conversations.Single().Title.Should().EndWith("...");
        conversations.Single().ConversationTypeCode.Should().Be("APPEAL");
        conversations.Single().CompetitionId.Should().Be(competitionId);
        conversations.Single().InitiatorUserId.Should().Be(requesterId);

        participants.Should().HaveCount(4);
        participants.Should().ContainSingle(p => p.UserId == requesterId && p.ParticipantRoleCode == "MEMBER");
        participants.Should().ContainSingle(p => p.UserId == organizerId && p.ParticipantRoleCode == "ORGANIZER");
        participants.Should().ContainSingle(p => p.UserId == judge1Id && p.ParticipantRoleCode == "ORGANIZER");
        participants.Should().ContainSingle(p => p.UserId == judge2Id && p.ParticipantRoleCode == "ORGANIZER");

        appealCases.Should().ContainSingle();
        appealCases.Single().OfficialScoreId.Should().Be(officialScore.OfficialScoreId);
        appealCases.Single().AssignedOrganizerUserId.Should().Be(organizerId);
        appealCases.Single().OldFinalScore.Should().Be(88.75m);
        appealCases.Single().OldRankNumber.Should().Be(2);
        appealCases.Single().TotalJudgesRequired.Should().Be(5);

        appealEvents.Should().ContainSingle();
        appealEvents.Single().EventTypeCode.Should().Be("SUBMITTED");
        appealEvents.Single().EventByUserId.Should().Be(requesterId);
        appealEvents.Single().EventNote.Should().Be("Appeal submitted targeting: Accuracy");
        appealEvents.Single().OldValue.Should().Be("88.75");

        contextMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAppealAsync_RequesterIsOrganizerAndNoOfficialScore_AddsOnlyRequesterAndUsesFallbackValues()
    {
        // Arrange
        var organizerId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();

        var competition = CreateCompetition(competitionId, organizerId, DateTime.UtcNow.AddDays(5), "Summer Contest");
        var submission = CreateSubmission(submissionId, competitionId, organizerId);

        var dto = new CreateAppealCaseDto
        {
            CompetitionId = competitionId,
            AppealReason = "General issue",
            TargetScoreComponent = null
        };

        var conversations = new List<Conversation>();
        var participants = new List<ConversationParticipant>();
        var appealCases = new List<AppealCase>();
        var appealEvents = new List<AppealEvent>();

        var contextMock = new Mock<LicosDbContext>();
        contextMock.Setup(x => x.Competitions).Returns(BuildMockDbSet(new List<Competition> { competition }).Object);
        contextMock.Setup(x => x.Submissions).Returns(BuildMockDbSet(new List<Submission> { submission }).Object);
        contextMock.Setup(x => x.OfficialScores).Returns(BuildMockDbSet(new List<OfficialScore>()).Object);
        contextMock.Setup(x => x.CompetitionOrganizerJudges).Returns(BuildMockDbSet(new List<CompetitionOrganizerJudge>()).Object);
        contextMock.Setup(x => x.Conversations).Returns(BuildCaptureDbSet(conversations).Object);
        contextMock.Setup(x => x.ConversationParticipants).Returns(BuildCaptureDbSet(participants).Object);
        contextMock.Setup(x => x.AppealCases).Returns(BuildCaptureDbSet(appealCases).Object);
        contextMock.Setup(x => x.AppealEvents).Returns(BuildCaptureDbSet(appealEvents).Object);
        contextMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var service = new AppealCaseService(contextMock.Object);

        // Act
        var response = await service.CreateAppealAsync(organizerId, dto);

        // Assert
        participants.Should().ContainSingle(p => p.UserId == organizerId && p.ParticipantRoleCode == "MEMBER");

        appealCases.Should().ContainSingle();
        appealCases.Single().OfficialScoreId.Should().BeNull();
        appealCases.Single().OldFinalScore.Should().Be(0m);
        appealCases.Single().OldRankNumber.Should().BeNull();
        appealCases.Single().TotalJudgesRequired.Should().Be(0);

        appealEvents.Should().ContainSingle();
        appealEvents.Single().EventNote.Should().Be("Đã gửi khiếu nại");
        appealEvents.Single().OldValue.Should().BeNull();

        response.OfficialScoreValue.Should().BeNull();
        response.RankNumber.Should().BeNull();
        response.OldFinalScore.Should().Be(0m);
        response.OldRankNumber.Should().BeNull();
        response.Events.Should().ContainSingle();
        response.Events.Single().EventNote.Should().Be("Đã gửi khiếu nại");
    }

    [Fact]
    public async Task CreateAppealAsync_SaveChangesThrowsDbUpdateException_ThrowsInvalidOperationException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var organizerId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();

        var competition = CreateCompetition(competitionId, organizerId, DateTime.UtcNow.AddDays(5), "Competition");
        var submission = CreateSubmission(submissionId, competitionId, userId);

        var dto = new CreateAppealCaseDto
        {
            CompetitionId = competitionId,
            AppealReason = "Need review",
            TargetScoreComponent = "UI"
        };

        var contextMock = new Mock<LicosDbContext>();
        contextMock.Setup(x => x.Competitions).Returns(BuildMockDbSet(new List<Competition> { competition }).Object);
        contextMock.Setup(x => x.Submissions).Returns(BuildMockDbSet(new List<Submission> { submission }).Object);
        contextMock.Setup(x => x.OfficialScores).Returns(BuildMockDbSet(new List<OfficialScore>()).Object);
        contextMock.Setup(x => x.CompetitionOrganizerJudges).Returns(BuildMockDbSet(new List<CompetitionOrganizerJudge>()).Object);
        contextMock.Setup(x => x.Conversations).Returns(BuildCaptureDbSet(new List<Conversation>()).Object);
        contextMock.Setup(x => x.ConversationParticipants).Returns(BuildCaptureDbSet(new List<ConversationParticipant>()).Object);
        contextMock.Setup(x => x.AppealCases).Returns(BuildCaptureDbSet(new List<AppealCase>()).Object);
        contextMock.Setup(x => x.AppealEvents).Returns(BuildCaptureDbSet(new List<AppealEvent>()).Object);

        var dbError = new DbUpdateException("outer", new Exception("inner"));
        contextMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(dbError);

        var service = new AppealCaseService(contextMock.Object);

        // Act
        var act = async () => await service.CreateAppealAsync(userId, dto);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Lỗi cơ sở dữ liệu: inner");
    }

    private static Competition CreateCompetition(Guid competitionId, Guid createdByUserId, DateTime? appealCloseAt, string title)
    {
        return new Competition
        {
            CompetitionId = competitionId,
            CompetitionCode = "COMP-001",
            Title = title,
            SubmissionDriveUrl = "https://example.com",
            StatusCode = "OPEN",
            ParticipationModeCode = "INDIVIDUAL",
            EvaluationModeCode = "JUDGE",
            FundingSourceCode = "PRIVATE",
            MentorReviewStatusCode = "NOT_REQUIRED",
            RegistrationOpenAt = DateTime.UtcNow.AddDays(-2),
            RegistrationCloseAt = DateTime.UtcNow.AddDays(2),
            SubmissionOpenAt = DateTime.UtcNow.AddDays(-1),
            SubmissionCloseAt = DateTime.UtcNow.AddDays(3),
            ExpectedResultsPublishedAt = DateTime.UtcNow.AddDays(4),
            CreatedByUserId = createdByUserId,
            AppealCloseAt = appealCloseAt,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            RowVersion = [1]
        };
    }

    private static Submission CreateSubmission(Guid submissionId, Guid competitionId, Guid createdByUserId)
    {
        return new Submission
        {
            SubmissionId = submissionId,
            CompetitionId = competitionId,
            CreatedByUserId = createdByUserId,
            OwnerTypeCode = "INDIVIDUAL",
            Title = "Submission",
            StatusCode = "SUBMITTED",
            LastVersionNumber = 1,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            RowVersion = [1]
        };
    }

    private static OfficialScore CreateOfficialScore(Guid submissionId, Guid competitionId, decimal finalScore, int? rankNumber)
    {
        return new OfficialScore
        {
            OfficialScoreId = Guid.NewGuid(),
            SubmissionId = submissionId,
            CompetitionId = competitionId,
            ScoredVersionId = Guid.NewGuid(),
            FinalScore = finalScore,
            RankNumber = rankNumber,
            IsPublished = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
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
            .Returns((T entity) => null!);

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
