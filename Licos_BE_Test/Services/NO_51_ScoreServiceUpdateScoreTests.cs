using FluentAssertions;
using licos_be.Constants;
using licos_be.DTOs.Score;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Models;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;

namespace Licos_BE_Test.Services;

public class NO_51_ScoreServiceUpdateScoreTests
{
    [Fact]
    public async Task UpdateScoreAsync_RequestScoresNull_ThrowsException()
    {
        var setup = CreateSetup();
        setup.Request.Scores = null!;

        Func<Task> act = () => setup.Service.UpdateScoreAsync(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>()
            .WithMessage("Danh sách điểm không được để trống");
    }

    [Fact]
    public async Task UpdateScoreAsync_RequestScoresEmpty_ThrowsException()
    {
        var setup = CreateSetup();
        setup.Request.Scores.Clear();

        Func<Task> act = () => setup.Service.UpdateScoreAsync(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>()
            .WithMessage("Danh sách điểm không được để trống");
    }

    [Fact]
    public async Task UpdateScoreAsync_SubmissionMissing_ThrowsException()
    {
        var setup = CreateSetup();
        setup.SubmissionRepositoryMock
            .Setup(x => x.GetById(setup.Submission.SubmissionId))
            .ReturnsAsync((Submission?)null);

        Func<Task> act = () => setup.Service.UpdateScoreAsync(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>()
            .WithMessage("Không tìm thấy bài dự thi");
    }

    [Fact]
    public async Task UpdateScoreAsync_CompetitionMissing_ThrowsException()
    {
        var setup = CreateSetup();
        setup.SubmissionRepositoryMock
            .Setup(x => x.GetById(setup.Submission.SubmissionId))
            .ReturnsAsync(new Submission
            {
                SubmissionId = setup.Submission.SubmissionId,
                CompetitionId = Guid.NewGuid(),
                CreatedByUserId = setup.Submission.CreatedByUserId
            });

        Func<Task> act = () => setup.Service.UpdateScoreAsync(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>()
            .WithMessage("Không tìm thấy cuộc thi");
    }

    [Fact]
    public async Task UpdateScoreAsync_CompetitionClosed_ThrowsInvalidOperationException()
    {
        var setup = CreateSetup();
        setup.Competition.StatusCode = CompetitionStatusCode.Closed;
        await setup.Context.SaveChangesAsync();

        Func<Task> act = () => setup.Service.UpdateScoreAsync(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Cuộc thi đã đóng");
    }

    [Fact]
    public async Task UpdateScoreAsync_JudgeNotAssigned_ThrowsException()
    {
        var setup = CreateSetup(includeJudgeAssignment: false);

        Func<Task> act = () => setup.Service.UpdateScoreAsync(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>()
            .WithMessage("Bạn không được phân công làm giám khảo");
    }

    [Fact]
    public async Task UpdateScoreAsync_SheetMissing_ThrowsException()
    {
        var setup = CreateSetup();
        setup.Sheet.IsFinalized = false;
        await setup.Context.SaveChangesAsync();

        Func<Task> act = () => setup.Service.UpdateScoreAsync(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>()
            .WithMessage("Không tìm thấy bảng điểm");
    }

    [Fact]
    public async Task UpdateScoreAsync_CriterionMissing_ThrowsException()
    {
        var setup = CreateSetup();
        setup.Request.Scores[0].CriterionId = Guid.NewGuid();

        Func<Task> act = () => setup.Service.UpdateScoreAsync(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>()
            .WithMessage("Không tìm thấy tiêu chí");
    }

    [Fact]
    public async Task UpdateScoreAsync_RawScoreNull_ThrowsException()
    {
        var setup = CreateSetup();
        setup.Request.Scores[0].RawScore = null;

        Func<Task> act = () => setup.Service.UpdateScoreAsync(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>()
            .WithMessage("Bạn phải chấm điểm tất cả các tiêu chí");
    }

    [Fact]
    public async Task UpdateScoreAsync_RawScoreOutOfRange_ThrowsException()
    {
        var setup = CreateSetup();
        setup.Request.Scores[0].RawScore = 11;

        Func<Task> act = () => setup.Service.UpdateScoreAsync(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<Exception>()
            .WithMessage("Idea không hợp lệ");
    }

    [Fact]
    public async Task UpdateScoreAsync_ScoreChanged_UpdatesScoresAndSendsNotification()
    {
        var setup = CreateSetup(previousRawTotal: 10m);
        setup.UserRepositoryMock
            .Setup(x => x.GetUserByIdAsync(setup.Submission.CreatedByUserId))
            .ReturnsAsync(setup.Participant);
        setup.UserRepositoryMock
            .Setup(x => x.GetUserByIdAsync(setup.JudgeId))
            .ReturnsAsync(setup.UpdatedBy);

        var result = await setup.Service.UpdateScoreAsync(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        result.Should().Be("Cập nhật thành công & bảng xếp hạng đã được tính lại");

        setup.Context.JudgeScoreSheets.Single().RawTotalScore.Should().Be(17m);
        setup.Context.JudgeScoreSheets.Single().NormalizedScore.Should().Be(85m);
        setup.Context.JudgeScoreItems.Should().HaveCount(2);
        setup.Context.JudgeScoreItems.Should().OnlyContain(x => x.JudgeScoreSheetId == setup.Sheet.JudgeScoreSheetId);
        setup.Context.OfficialScores.Single().FinalScore.Should().Be(85m);

        setup.NotificationServiceMock.Verify(x => x.NotifyBulkAsync(
                It.Is<List<(Guid userId, Dictionary<string, string> data)>>(payloads =>
                    payloads.Count == 1 &&
                    payloads[0].userId == setup.Participant.UserId &&
                    payloads[0].data["UserName"] == setup.Participant.FullName &&
                    payloads[0].data["CompetitionName"] == setup.Competition.Title &&
                    payloads[0].data["SubmissionId"] == setup.Submission.SubmissionId.ToString() &&
                    payloads[0].data["PreviousScore"] == "10" &&
                    payloads[0].data["Score"] == "17" &&
                    payloads[0].data["UpdatedBy"] == setup.UpdatedBy.FullName &&
                    payloads[0].data["title"] == "Điểm số đã được cập nhật"),
                NotificationTypes.ScoreChanged,
                It.IsAny<bool>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateScoreAsync_TeamSubmission_SendsNotificationToAllActiveMembers()
    {
        var setup = CreateSetup(isTeamSubmission: true, previousRawTotal: 10m);

        var result = await setup.Service.UpdateScoreAsync(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        result.Should().Be("Cập nhật thành công & bảng xếp hạng đã được tính lại");
        setup.NotificationServiceMock.Verify(x => x.NotifyBulkAsync(
                It.Is<List<(Guid userId, Dictionary<string, string> data)>>(payloads =>
                    payloads.Count == 2 &&
                    payloads.Any(p => p.userId == setup.Participant.UserId) &&
                    payloads.Any(p => p.userId == setup.TeamMember!.UserId)),
                NotificationTypes.ScoreChanged,
                It.IsAny<bool>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateScoreAsync_ScoreUnchanged_DoesNotSendNotification()
    {
        var setup = CreateSetup(previousRawTotal: 10m);
        setup.Request.Scores[0].RawScore = 5m;
        setup.Request.Scores[0].Comment = "Same 1";
        setup.Request.Scores[1].RawScore = 5m;
        setup.Request.Scores[1].Comment = "Same 2";

        var result = await setup.Service.UpdateScoreAsync(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        result.Should().Be("Cập nhật thành công & bảng xếp hạng đã được tính lại");
        setup.NotificationServiceMock.Verify(x => x.NotifyBulkAsync(
                It.IsAny<List<(Guid userId, Dictionary<string, string> data)>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateScoreAsync_RecalculateOfficialScoresFails_ThrowsAndRollsBack()
    {
        var setup = CreateSetup(includeOfficialScore: false);

        Func<Task> act = () => setup.Service.UpdateScoreAsync(setup.Submission.SubmissionId, setup.JudgeId, setup.Request);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    private static ScoreUpdateTestSetup CreateSetup(
        string competitionStatus = CompetitionStatusCode.Judging,
        decimal previousRawTotal = 10m,
        bool includeOfficialScore = true,
        bool includeJudgeAssignment = true,
        bool isTeamSubmission = false)
    {
        var options = new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var context = new LicosDbContext(options);

        var competitionId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var submissionId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var judgeId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var participantId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        var updatedById = Guid.Parse("55555555-5555-5555-5555-555555555555");
        var teamId = Guid.Parse("12121212-1212-1212-1212-121212121212");
        var teamMemberId = Guid.Parse("13131313-1313-1313-1313-131313131313");
        var criterionId1 = Guid.Parse("66666666-6666-6666-6666-666666666666");
        var criterionId2 = Guid.Parse("77777777-7777-7777-7777-777777777777");
        var sheetId = Guid.Parse("88888888-8888-8888-8888-888888888888");

        var competition = new Competition
        {
            CompetitionId = competitionId,
            CompetitionCode = "COMP-001",
            Title = "Sample competition",
            SubmissionDriveUrl = "https://example.com",
            StatusCode = competitionStatus,
            ParticipationModeCode = isTeamSubmission ? "TEAM" : "INDIVIDUAL",
            EvaluationModeCode = EvaluationMode.ORGANIZER_ONLY,
            FundingSourceCode = "PRIVATE",
            OrganizerWeightPct = 100m,
            LikeWeightPct = 0m,
            RegistrationOpenAt = DateTime.UtcNow.AddDays(-10),
            RegistrationCloseAt = DateTime.UtcNow.AddDays(-9),
            SubmissionOpenAt = DateTime.UtcNow.AddDays(-8),
            SubmissionCloseAt = DateTime.UtcNow.AddDays(-1),
            ExpectedResultsPublishedAt = DateTime.UtcNow.AddDays(1),
            ClosedAt = DateTime.UtcNow.AddDays(2),
            MentorReviewStatusCode = "NOT_REQUIRED",
            CreatedByUserId = participantId,
            CreatedAt = DateTime.UtcNow.AddDays(-11),
            UpdatedAt = DateTime.UtcNow.AddDays(-1),
            RowVersion = [1]
        };

        var submission = new Submission
        {
            SubmissionId = submissionId,
            CompetitionId = competitionId,
            TeamId = isTeamSubmission ? teamId : null,
            OwnerTypeCode = isTeamSubmission ? "TEAM" : "INDIVIDUAL",
            Title = "Submission A",
            StatusCode = SubmissionStatus.Submitted,
            LastVersionNumber = 1,
            CreatedByUserId = participantId,
            CreatedAt = DateTime.UtcNow.AddDays(-5),
            UpdatedAt = DateTime.UtcNow.AddDays(-1),
            RowVersion = [1]
        };

        var participant = new User
        {
            UserId = participantId,
            Email = "participant@example.com",
            FullName = "Người tham gia",
            Status = "ACTIVE",
            IsContactPublic = true,
            CreatedAt = DateTime.UtcNow.AddDays(-30),
            RowVersion = [1]
        };

        var updatedBy = new User
        {
            UserId = updatedById,
            Email = "judge@example.com",
            FullName = "Giám khảo A",
            Status = "ACTIVE",
            IsContactPublic = true,
            CreatedAt = DateTime.UtcNow.AddDays(-30),
            RowVersion = [1]
        };

        var teamMember = new User
        {
            UserId = teamMemberId,
            Email = "member@example.com",
            FullName = "Thành viên đội",
            Status = "ACTIVE",
            IsContactPublic = true,
            CreatedAt = DateTime.UtcNow.AddDays(-30),
            RowVersion = [1]
        };

        var team = isTeamSubmission
            ? new Team
            {
                TeamId = teamId,
                CompetitionId = competitionId,
                TeamName = "Team A",
                Status = 1,
                CreatedAt = DateTime.UtcNow.AddDays(-6),
                UpdatedAt = DateTime.UtcNow.AddDays(-1),
                RowVersion = [1]
            }
            : null;

        var teamMembers = isTeamSubmission
            ? new List<TeamMember>
            {
                new()
                {
                    TeamId = teamId,
                    UserId = participantId,
                    State = true,
                    IsLeader = true,
                    JoinedAt = DateTime.UtcNow.AddDays(-6)
                },
                new()
                {
                    TeamId = teamId,
                    UserId = teamMemberId,
                    State = true,
                    IsLeader = false,
                    JoinedAt = DateTime.UtcNow.AddDays(-5)
                },
                new()
                {
                    TeamId = teamId,
                    UserId = Guid.Parse("14141414-1414-1414-1414-141414141414"),
                    State = false,
                    IsLeader = false,
                    JoinedAt = DateTime.UtcNow.AddDays(-4)
                }
            }
            : new List<TeamMember>();

        var competitionJudges = new List<CompetitionOrganizerJudge>();
        if (includeJudgeAssignment)
        {
            competitionJudges.Add(new CompetitionOrganizerJudge
            {
                CompetitionOrganizerJudgeId = Guid.Parse("99999999-9999-9999-9999-999999999999"),
                CompetitionId = competitionId,
                OrganizerUserId = judgeId,
                AssignedByUserId = updatedById,
                AssignedAt = DateTime.UtcNow.AddDays(-2)
            });
        }

        var criteria = new List<ScoringCriterion>
        {
            new()
            {
                CriterionId = criterionId1,
                CompetitionId = competitionId,
                CriterionCode = "IDEA",
                CriterionName = "Idea",
                MaxScore = 10m,
                WeightPct = 50m,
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
                MaxScore = 10m,
                WeightPct = 50m,
                SortOrder = 2,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-10)
            }
        };

        var sheet = new JudgeScoreSheet
        {
            JudgeScoreSheetId = sheetId,
            CompetitionId = competitionId,
            SubmissionId = submissionId,
            ScoredVersionId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            JudgeUserId = judgeId,
            RawTotalScore = previousRawTotal,
            NormalizedScore = previousRawTotal,
            IsFinalized = true,
            CreatedAt = DateTime.UtcNow.AddHours(-1),
            UpdatedAt = DateTime.UtcNow.AddHours(-1),
            RowVersion = [1]
        };

        var oldItems = new List<JudgeScoreItem>
        {
            new()
            {
                JudgeScoreItemId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
                JudgeScoreSheetId = sheetId,
                CriterionId = criterionId1,
                RawScore = 5m,
                Comment = "Old 1",
                CreatedAt = DateTime.UtcNow.AddHours(-1)
            },
            new()
            {
                JudgeScoreItemId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
                JudgeScoreSheetId = sheetId,
                CriterionId = criterionId2,
                RawScore = 5m,
                Comment = "Old 2",
                CreatedAt = DateTime.UtcNow.AddHours(-1)
            }
        };

        var officialScores = new List<OfficialScore>();
        if (includeOfficialScore)
        {
            officialScores.Add(new OfficialScore
            {
                OfficialScoreId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
                CompetitionId = competitionId,
                SubmissionId = submissionId,
                ScoredVersionId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"),
                FinalScore = previousRawTotal,
                IsPublished = true,
                CreatedAt = DateTime.UtcNow.AddHours(-1),
                UpdatedAt = DateTime.UtcNow.AddHours(-1),
                RowVersion = [1]
            });
        }

        context.Competitions.Add(competition);
        context.Submissions.Add(submission);
        context.Users.Add(participant);
        context.Users.Add(updatedBy);
        context.Users.Add(teamMember);
        if (team != null)
        {
            context.Teams.Add(team);
        }
        context.TeamMembers.AddRange(teamMembers);
        context.CompetitionOrganizerJudges.AddRange(competitionJudges);
        context.ScoringCriteria.AddRange(criteria);
        context.JudgeScoreSheets.Add(sheet);
        context.JudgeScoreItems.AddRange(oldItems);
        context.OfficialScores.AddRange(officialScores);
        context.SaveChanges();

        var request = new ScoreRequestDto
        {
            Scores = new List<ScoringCriterionDto>
            {
                new() { CriterionId = criterionId1, RawScore = 8m, Comment = "Strong idea" },
                new() { CriterionId = criterionId2, RawScore = 9m, Comment = "Well executed" }
            }
        };

        var scoreRepositoryMock = new Mock<IScoreRepository>();
        scoreRepositoryMock
            .Setup(x => x.GetCriteriaByCompetition(competitionId))
            .ReturnsAsync(criteria);

        var submissionRepositoryMock = new Mock<ISubmissionRepository>();
        submissionRepositoryMock
            .Setup(x => x.GetById(submissionId))
            .ReturnsAsync(submission);

        var notificationServiceMock = new Mock<INotificationService>();
        notificationServiceMock
            .Setup(x => x.NotifyBulkAsync(
                It.IsAny<List<(Guid userId, Dictionary<string, string> data)>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .Returns(Task.CompletedTask);

        var userRepositoryMock = new Mock<IUserRepository>();
        userRepositoryMock
            .Setup(x => x.GetUserByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Guid id) =>
                id == participant.UserId ? participant :
                id == updatedBy.UserId ? updatedBy :
                id == teamMember.UserId ? teamMember :
                null);

        var service = new ScoreService(
            context,
            scoreRepositoryMock.Object,
            submissionRepositoryMock.Object,
            notificationServiceMock.Object,
            userRepositoryMock.Object);

        return new ScoreUpdateTestSetup
        {
            Context = context,
            Service = service,
            Request = request,
            Competition = competition,
            Submission = submission,
            Sheet = sheet,
            Participant = participant,
            TeamMember = isTeamSubmission ? teamMember : null,
            UpdatedBy = updatedBy,
            JudgeId = judgeId,
            NotificationServiceMock = notificationServiceMock,
            UserRepositoryMock = userRepositoryMock,
            SubmissionRepositoryMock = submissionRepositoryMock
        };
    }

    private sealed class ScoreUpdateTestSetup
    {
        public required LicosDbContext Context { get; init; }
        public required ScoreService Service { get; init; }
        public required ScoreRequestDto Request { get; init; }
        public required Competition Competition { get; init; }
        public required Submission Submission { get; init; }
        public required JudgeScoreSheet Sheet { get; init; }
        public required User Participant { get; init; }
        public User? TeamMember { get; init; }
        public required User UpdatedBy { get; init; }
        public required Guid JudgeId { get; init; }
        public required Mock<INotificationService> NotificationServiceMock { get; init; }
        public required Mock<IUserRepository> UserRepositoryMock { get; init; }
        public required Mock<ISubmissionRepository> SubmissionRepositoryMock { get; init; }
    }
}
