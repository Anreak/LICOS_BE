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
using Xunit;

namespace Licos_BE_Test.Services;

public class ScoreServiceTests
{
    private static DbContextOptions<LicosDbContext> CreateNewContextOptions()
    {
        return new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .ConfigureWarnings(x => x.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
    }

    [Fact]
    public async Task GetScoreSheet_FinalizedSheetExists_ReturnsCriteriaWithSavedScores()
    {
        var options = CreateNewContextOptions();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var judgeId = Guid.NewGuid();
        var versionId = Guid.NewGuid();
        var criterionId1 = Guid.NewGuid();
        var criterionId2 = Guid.NewGuid();
        var sheetId = Guid.NewGuid();

        var submission = MakeSubmission(submissionId, competitionId, Guid.NewGuid(), versionId);
        var criteria = new List<ScoringCriterion>
        {
            MakeCriterion(criterionId1, competitionId, "CR1", "Idea", 10, 50),
            MakeCriterion(criterionId2, competitionId, "CR2", "Execution", 20, 50)
        };

        using var context = new LicosDbContext(options);
        context.Competitions.Add(MakeCompetition(competitionId));
        context.Submissions.Add(submission);
        context.SubmissionVersions.Add(submission.SubmissionVersions.Single());
        context.CompetitionOrganizerJudges.Add(MakeJudgeAssignment(competitionId, judgeId));
        context.JudgeScoreSheets.Add(new JudgeScoreSheet
        {
            JudgeScoreSheetId = sheetId,
            CompetitionId = competitionId,
            SubmissionId = submissionId,
            ScoredVersionId = versionId,
            JudgeUserId = judgeId,
            RawTotalScore = 24,
            NormalizedScore = 80,
            IsFinalized = true,
            FinalizedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        });
        context.JudgeScoreItems.AddRange(
            new JudgeScoreItem
            {
                JudgeScoreItemId = Guid.NewGuid(),
                JudgeScoreSheetId = sheetId,
                CriterionId = criterionId1,
                RawScore = 8,
                Comment = "Strong idea",
                CreatedAt = DateTime.UtcNow
            },
            new JudgeScoreItem
            {
                JudgeScoreItemId = Guid.NewGuid(),
                JudgeScoreSheetId = sheetId,
                CriterionId = criterionId2,
                RawScore = 16,
                Comment = "Good execution",
                CreatedAt = DateTime.UtcNow
            });
        await context.SaveChangesAsync();

        var scoreRepoMock = new Mock<IScoreRepository>();
        scoreRepoMock.Setup(x => x.GetCriteriaByCompetition(competitionId)).ReturnsAsync(criteria);

        var submissionRepoMock = new Mock<ISubmissionRepository>();
        submissionRepoMock.Setup(x => x.GetById(submissionId)).ReturnsAsync(submission);

        var service = CreateService(context, scoreRepoMock, submissionRepoMock);

        var result = await service.GetScoreSheet(submissionId, judgeId);

        result.Should().HaveCount(2);
        result.Should().ContainSingle(x => x.CriterionId == criterionId1 && x.RawScore == 8 && x.Comment == "Strong idea");
        result.Should().ContainSingle(x => x.CriterionId == criterionId2 && x.RawScore == 16 && x.Comment == "Good execution");
    }

    [Fact]
    public async Task GetScorePage_WithAttachments_SetsAttachmentCount()
    {
        var options = CreateNewContextOptions();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var judgeId = Guid.NewGuid();
        var versionId = Guid.NewGuid();
        var criterionId = Guid.NewGuid();

        var submission = MakeSubmission(submissionId, competitionId, Guid.NewGuid(), versionId);

        using var context = new LicosDbContext(options);
        context.Competitions.Add(MakeCompetition(competitionId));
        context.Submissions.Add(submission);
        context.SubmissionVersions.Add(submission.SubmissionVersions.Single());
        context.CompetitionOrganizerJudges.Add(MakeJudgeAssignment(competitionId, judgeId));
        await context.SaveChangesAsync();

        var scoreRepoMock = new Mock<IScoreRepository>();
        scoreRepoMock.Setup(x => x.GetCriteriaByCompetition(competitionId)).ReturnsAsync(
            new List<ScoringCriterion> { MakeCriterion(criterionId, competitionId, "CR1", "Idea", 10, 100) });
        scoreRepoMock.Setup(x => x.GetScoreSubmissionDetail(submissionId)).ReturnsAsync(new ScoreSubmissionDetailDto
        {
            SubmissionId = submissionId,
            Title = "Submission",
            SourceCodeUrl = "https://example.com/source",
            DemoUrl = "https://example.com/demo",
            ArtifactPath = "/artifacts/file.zip"
        });

        var submissionRepoMock = new Mock<ISubmissionRepository>();
        submissionRepoMock.Setup(x => x.GetById(submissionId)).ReturnsAsync(submission);

        var service = CreateService(context, scoreRepoMock, submissionRepoMock);

        var result = await service.GetScorePage(submissionId, judgeId);

        result.scoreSubmissionDetail.AttachmentCount.Should().Be(3);
        result.Scores.Should().ContainSingle(x => x.CriterionId == criterionId && x.RawScore == null);
    }

    [Fact]
    public async Task GradeSubmission_AllJudgesHaveGraded_SavesSheetAndMarksSubmissionGraded()
    {
        var options = CreateNewContextOptions();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var judgeId = Guid.NewGuid();
        var otherJudgeId = Guid.NewGuid();
        var participantId = Guid.NewGuid();
        var versionId = Guid.NewGuid();
        var criterionId1 = Guid.NewGuid();
        var criterionId2 = Guid.NewGuid();

        var competition = MakeCompetition(competitionId);
        competition.SubmissionCloseAt = DateTime.UtcNow.AddDays(-1);
        competition.StatusCode = CompetitionStatusCode.Open;

        var submission = MakeSubmission(submissionId, competitionId, participantId, versionId);
        var criteria = new List<ScoringCriterion>
        {
            MakeCriterion(criterionId1, competitionId, "CR1", "Idea", 10, 40),
            MakeCriterion(criterionId2, competitionId, "CR2", "Execution", 20, 60)
        };

        using var context = new LicosDbContext(options);
        context.Competitions.Add(competition);
        context.Submissions.Add(submission);
        context.SubmissionVersions.Add(submission.SubmissionVersions.Single());
        context.CompetitionOrganizerJudges.AddRange(
            MakeJudgeAssignment(competitionId, judgeId),
            MakeJudgeAssignment(competitionId, otherJudgeId));
        context.JudgeScoreSheets.Add(new JudgeScoreSheet
        {
            JudgeScoreSheetId = Guid.NewGuid(),
            CompetitionId = competitionId,
            SubmissionId = submissionId,
            ScoredVersionId = versionId,
            JudgeUserId = otherJudgeId,
            RawTotalScore = 24,
            NormalizedScore = 84,
            IsFinalized = true,
            FinalizedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        });
        await context.SaveChangesAsync();

        var scoreRepoMock = new Mock<IScoreRepository>();
        scoreRepoMock.Setup(x => x.GetCriteriaByCompetition(competitionId)).ReturnsAsync(criteria);

        var submissionRepoMock = new Mock<ISubmissionRepository>();
        submissionRepoMock.Setup(x => x.GetById(submissionId)).ReturnsAsync(submission);
        submissionRepoMock.Setup(x => x.UpdateSubmissionStatus(submissionId, SubmissionStatus.Graded)).Returns(Task.CompletedTask);

        var service = CreateService(context, scoreRepoMock, submissionRepoMock);

        var result = await service.GradeSubmission(submissionId, judgeId, new ScoreRequestDto
        {
            Scores = new List<ScoringCriterionDto>
            {
                new() { CriterionId = criterionId1, RawScore = 9, Comment = "Very strong" },
                new() { CriterionId = criterionId2, RawScore = 18, Comment = "Well executed" }
            }
        });

        result.Should().NotBeNullOrWhiteSpace();

        var savedSheet = await context.JudgeScoreSheets.SingleAsync(x => x.JudgeUserId == judgeId);
        savedSheet.RawTotalScore.Should().Be(27);
        savedSheet.NormalizedScore.Should().Be(90);
        savedSheet.IsFinalized.Should().BeTrue();

        var savedItems = await context.JudgeScoreItems
            .Where(x => x.JudgeScoreSheetId == savedSheet.JudgeScoreSheetId)
            .ToListAsync();

        savedItems.Should().HaveCount(2);
        submissionRepoMock.Verify(x => x.UpdateSubmissionStatus(submissionId, SubmissionStatus.Graded), Times.Once);
    }

    [Fact]
    public async Task GradeSubmission_DuplicateCriterionIds_ThrowsAndDoesNotPersist()
    {
        var options = CreateNewContextOptions();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var judgeId = Guid.NewGuid();
        var participantId = Guid.NewGuid();
        var versionId = Guid.NewGuid();
        var criterionId1 = Guid.NewGuid();
        var criterionId2 = Guid.NewGuid();

        var competition = MakeCompetition(competitionId);
        competition.SubmissionCloseAt = DateTime.UtcNow.AddDays(-1);

        var submission = MakeSubmission(submissionId, competitionId, participantId, versionId);

        using var context = new LicosDbContext(options);
        context.Competitions.Add(competition);
        context.Submissions.Add(submission);
        context.SubmissionVersions.Add(submission.SubmissionVersions.Single());
        context.CompetitionOrganizerJudges.Add(MakeJudgeAssignment(competitionId, judgeId));
        await context.SaveChangesAsync();

        var scoreRepoMock = new Mock<IScoreRepository>();
        scoreRepoMock.Setup(x => x.GetCriteriaByCompetition(competitionId)).ReturnsAsync(
            new List<ScoringCriterion>
            {
                MakeCriterion(criterionId1, competitionId, "CR1", "Idea", 10, 50),
                MakeCriterion(criterionId2, competitionId, "CR2", "Execution", 10, 50)
            });

        var submissionRepoMock = new Mock<ISubmissionRepository>();
        submissionRepoMock.Setup(x => x.GetById(submissionId)).ReturnsAsync(submission);

        var service = CreateService(context, scoreRepoMock, submissionRepoMock);

        Func<Task> act = async () => await service.GradeSubmission(submissionId, judgeId, new ScoreRequestDto
        {
            Scores = new List<ScoringCriterionDto>
            {
                new() { CriterionId = criterionId1, RawScore = 8 },
                new() { CriterionId = criterionId1, RawScore = 9 }
            }
        });

        await act.Should().ThrowAsync<Exception>();
        context.JudgeScoreSheets.Should().BeEmpty();
        context.JudgeScoreItems.Should().BeEmpty();
    }

    [Fact]
    public async Task UpdateScoreAsync_PublishedCompetition_RecalculatesOfficialScoreAndSendsNotification()
    {
        var options = CreateNewContextOptions();
        var competitionId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var judgeId = Guid.NewGuid();
        var participantId = Guid.NewGuid();
        var versionId = Guid.NewGuid();
        var criterionId1 = Guid.NewGuid();
        var criterionId2 = Guid.NewGuid();
        var sheetId = Guid.NewGuid();

        var competition = MakeCompetition(competitionId);
        competition.StatusCode = CompetitionStatusCode.StatusResultsPublished;
        competition.EvaluationModeCode = EvaluationMode.WEIGHTED;
        competition.OrganizerWeightPct = 70;
        competition.LikeWeightPct = 30;

        var submission = MakeSubmission(submissionId, competitionId, participantId, versionId);

        using var context = new LicosDbContext(options);
        context.Competitions.Add(competition);
        context.Submissions.Add(submission);
        context.SubmissionVersions.Add(submission.SubmissionVersions.Single());
        context.CompetitionOrganizerJudges.Add(MakeJudgeAssignment(competitionId, judgeId));
        context.JudgeScoreSheets.Add(new JudgeScoreSheet
        {
            JudgeScoreSheetId = sheetId,
            CompetitionId = competitionId,
            SubmissionId = submissionId,
            ScoredVersionId = versionId,
            JudgeUserId = judgeId,
            RawTotalScore = 15,
            NormalizedScore = 75,
            IsFinalized = true,
            FinalizedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        });
        context.JudgeScoreItems.AddRange(
            new JudgeScoreItem
            {
                JudgeScoreItemId = Guid.NewGuid(),
                JudgeScoreSheetId = sheetId,
                CriterionId = criterionId1,
                RawScore = 8,
                Comment = "Old idea",
                CreatedAt = DateTime.UtcNow
            },
            new JudgeScoreItem
            {
                JudgeScoreItemId = Guid.NewGuid(),
                JudgeScoreSheetId = sheetId,
                CriterionId = criterionId2,
                RawScore = 7,
                Comment = "Old execution",
                CreatedAt = DateTime.UtcNow
            });
        context.OfficialScores.Add(new OfficialScore
        {
            OfficialScoreId = Guid.NewGuid(),
            CompetitionId = competitionId,
            SubmissionId = submissionId,
            ScoredVersionId = versionId,
            OrganizerRawScore = 15,
            OrganizerNormalizedScore = 75,
            LikeCount = 0,
            LikeNormalizedScore = 0,
            FinalScore = 52.5m,
            RankNumber = 1,
            IsPublished = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            UpdatedByUserId = judgeId,
            RowVersion = new byte[8]
        });
        context.SubmissionLikes.Add(new SubmissionLike
        {
            SubmissionLikeId = Guid.NewGuid(),
            CompetitionId = competitionId,
            SubmissionId = submissionId,
            LikedByUserId = Guid.NewGuid(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            LikedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var scoreRepoMock = new Mock<IScoreRepository>();
        scoreRepoMock.Setup(x => x.GetCriteriaByCompetition(competitionId)).ReturnsAsync(
            new List<ScoringCriterion>
            {
                MakeCriterion(criterionId1, competitionId, "CR1", "Idea", 10, 50),
                MakeCriterion(criterionId2, competitionId, "CR2", "Execution", 10, 50)
            });

        var submissionRepoMock = new Mock<ISubmissionRepository>();
        submissionRepoMock.Setup(x => x.GetById(submissionId)).ReturnsAsync(submission);

        var notificationServiceMock = new Mock<INotificationService>();
        notificationServiceMock
            .Setup(x => x.NotifyBulkAsync(It.IsAny<List<(Guid userId, Dictionary<string, string> data)>>(), It.IsAny<string>(), It.IsAny<bool>()))
            .Returns(Task.CompletedTask);

        var userRepoMock = new Mock<IUserRepository>();
        userRepoMock.Setup(x => x.GetUserByIdAsync(participantId))
            .ReturnsAsync(new User { UserId = participantId, FullName = "Participant", Email = "participant@example.com" });
        userRepoMock.Setup(x => x.GetUserByIdAsync(judgeId))
            .ReturnsAsync(new User { UserId = judgeId, FullName = "Judge", Email = "judge@example.com" });

        var service = CreateService(context, scoreRepoMock, submissionRepoMock, notificationServiceMock, userRepoMock);

        var result = await service.UpdateScoreAsync(submissionId, judgeId, new ScoreRequestDto
        {
            Scores = new List<ScoringCriterionDto>
            {
                new() { CriterionId = criterionId1, RawScore = 9, Comment = "Updated idea" },
                new() { CriterionId = criterionId2, RawScore = 9, Comment = "Updated execution" }
            }
        });

        result.Should().NotBeNullOrWhiteSpace();

        var updatedSheet = await context.JudgeScoreSheets.SingleAsync();
        updatedSheet.RawTotalScore.Should().Be(18);
        updatedSheet.NormalizedScore.Should().Be(90);

        var updatedItems = await context.JudgeScoreItems
            .Where(x => x.JudgeScoreSheetId == sheetId)
            .ToListAsync();
        updatedItems.Should().HaveCount(2);
        updatedItems.Should().ContainSingle(x => x.CriterionId == criterionId1 && x.RawScore == 9);
        updatedItems.Should().ContainSingle(x => x.CriterionId == criterionId2 && x.RawScore == 9);

        var officialScore = await context.OfficialScores.SingleAsync();
        officialScore.OrganizerRawScore.Should().Be(18);
        officialScore.OrganizerNormalizedScore.Should().Be(90);
        officialScore.LikeCount.Should().Be(1);
        officialScore.LikeNormalizedScore.Should().Be(100);
        officialScore.FinalScore.Should().Be(93);
        officialScore.RankNumber.Should().Be(1);

        notificationServiceMock.Verify(
            x => x.NotifyBulkAsync(
                It.Is<List<(Guid userId, Dictionary<string, string> data)>>(payloads => payloads.Count == 1 && payloads[0].userId == participantId),
                NotificationTypes.ScoreChanged,
                true),
            Times.Once);
    }

    private static ScoreService CreateService(
        LicosDbContext context,
        Mock<IScoreRepository>? scoreRepoMock = null,
        Mock<ISubmissionRepository>? submissionRepoMock = null,
        Mock<INotificationService>? notificationServiceMock = null,
        Mock<IUserRepository>? userRepoMock = null)
    {
        return new ScoreService(
            context,
            (scoreRepoMock ?? new Mock<IScoreRepository>()).Object,
            (submissionRepoMock ?? new Mock<ISubmissionRepository>()).Object,
            (notificationServiceMock ?? new Mock<INotificationService>()).Object,
            (userRepoMock ?? new Mock<IUserRepository>()).Object);
    }

    private static Competition MakeCompetition(Guid competitionId)
    {
        return new Competition
        {
            CompetitionId = competitionId,
            CompetitionCode = $"COMP-{competitionId.ToString("N")[..8]}",
            Title = "Score Test Competition",
            CreatedByUserId = Guid.NewGuid(),
            StatusCode = CompetitionStatusCode.Open,
            ParticipationModeCode = "INDIVIDUAL",
            EvaluationModeCode = EvaluationMode.WEIGHTED,
            OrganizerWeightPct = 50,
            LikeWeightPct = 50,
            RegistrationOpenAt = DateTime.UtcNow.AddDays(-10),
            RegistrationCloseAt = DateTime.UtcNow.AddDays(-5),
            SubmissionOpenAt = DateTime.UtcNow.AddDays(-4),
            SubmissionCloseAt = DateTime.UtcNow.AddDays(-1),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };
    }

    private static Submission MakeSubmission(Guid submissionId, Guid competitionId, Guid createdByUserId, Guid versionId)
    {
        var submission = new Submission
        {
            SubmissionId = submissionId,
            CompetitionId = competitionId,
            OwnerTypeCode = "INDIVIDUAL",
            Title = "Submission",
            StatusCode = SubmissionStatus.Submitted,
            LastVersionNumber = 1,
            CreatedByUserId = createdByUserId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };

        submission.SubmissionVersions.Add(new SubmissionVersion
        {
            SubmissionVersionId = versionId,
            SubmissionId = submissionId,
            VersionNumber = 1,
            SubmittedByUserId = createdByUserId,
            SubmittedAt = DateTime.UtcNow,
            Title = "Submission v1",
            Summary = "Summary",
            ArtifactPath = "/artifact.zip",
            SourceCodeUrl = "https://example.com/source",
            DemoUrl = "https://example.com/demo",
            IsValid = true,
            IsLate = false,
            CreatedAt = DateTime.UtcNow
        });

        return submission;
    }

    private static ScoringCriterion MakeCriterion(
        Guid criterionId,
        Guid competitionId,
        string code,
        string name,
        decimal maxScore,
        decimal weightPct)
    {
        return new ScoringCriterion
        {
            CriterionId = criterionId,
            CompetitionId = competitionId,
            CriterionCode = code,
            CriterionName = name,
            Description = $"{name} description",
            MaxScore = maxScore,
            WeightPct = weightPct,
            SortOrder = 1,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
    }

    private static CompetitionOrganizerJudge MakeJudgeAssignment(Guid competitionId, Guid judgeId)
    {
        return new CompetitionOrganizerJudge
        {
            CompetitionOrganizerJudgeId = Guid.NewGuid(),
            CompetitionId = competitionId,
            OrganizerUserId = judgeId,
            AssignedByUserId = Guid.NewGuid(),
            AssignedAt = DateTime.UtcNow
        };
    }
}
