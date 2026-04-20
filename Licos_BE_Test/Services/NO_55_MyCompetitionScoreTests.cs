using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;
using licos_be.Models;
using licos_be.Repositories;
using licos_be.Interfaces.IRepositories;
using licos_be.Services;
using licos_be.DTOs.Score;

namespace Licos_BE_Test.Services
{
    public class NO_55_MyCompetitionScoreTests
    {

        // =====================================================
        // CONTEXT
        // =====================================================
        private LicosDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<LicosDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new LicosDbContext(options);
        }

        private ScoreRepository CreateRepository(LicosDbContext context)
        {
            return new ScoreRepository(context);
        }

        // =====================================================
        // HELPERS (FULL REQUIRED FIELDS FIXED)
        // =====================================================
        private Competition CreateCompetition(Guid id)
        {
            return new Competition
            {
                CompetitionId = id,
                CompetitionCode = "COMP001",
                Title = "Test Competition",
                StatusCode = "ACTIVE",
                ParticipationModeCode = "INDIVIDUAL",
                EvaluationModeCode = "AUTO",
                FundingSourceCode = "BUDGET",
                SubmissionDriveUrl = "http://drive.com",
                MentorReviewStatusCode = "NONE",

                OrganizerWeightPct = 50,
                LikeWeightPct = 50,
                TotalBudgetVnd = 1000000,

                RegistrationOpenAt = DateTime.UtcNow.AddDays(-10),
                RegistrationCloseAt = DateTime.UtcNow.AddDays(10),
                SubmissionOpenAt = DateTime.UtcNow.AddDays(-5),
                SubmissionCloseAt = DateTime.UtcNow.AddDays(5),
                ExpectedResultsPublishedAt = DateTime.UtcNow.AddDays(10),

                CreatedByUserId = Guid.NewGuid(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                RowVersion = new byte[] { 1 }
            };
        }

        private Submission CreateSubmission(Guid compId, Guid userId, Guid submissionId, Competition comp)
        {
            return new Submission
            {
                SubmissionId = submissionId,
                CompetitionId = compId,
                Title = "Test Submission",
                OwnerTypeCode = "USER",
                StatusCode = "ACTIVE",

                CreatedByUserId = userId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                RowVersion = new byte[] { 1 },

                Competition = comp
            };
        }

        private ScoringCriterion CreateCriterion(Guid id, string code, string name)
        {
            return new ScoringCriterion
            {
                CriterionId = id,
                CriterionCode = code,
                CriterionName = name
            };
        }

        // =====================================================
        // ⭐ SERVICE TEST
        // =====================================================
        [Fact]
        public async Task GetMyCompetitionScore_Should_ReturnRepositoryResult()
        {
            var repoMock = new Mock<IScoreRepository>();

            var service = new ScoreService(
                context: null!,
                scoreRepository: repoMock.Object,
                submissionRepository: null!,
                notificationService: null!,
                userRepository: null!
            );

            var compId = Guid.NewGuid();
            var userId = Guid.NewGuid();

            var expected = new MyCompetitionScoreDto
            {
                SubmissionId = Guid.NewGuid(),
                Title = "Test"
            };

            repoMock.Setup(x => x.GetMyCompetitionScore(compId, userId))
                .ReturnsAsync(expected);

            var result = await service.GetMyCompetitionScore(compId, userId);

            result.Should().NotBeNull();
            result!.Title.Should().Be("Test");

            repoMock.Verify(x => x.GetMyCompetitionScore(compId, userId), Times.Once);
        }

        // =====================================================
        // ⭐ TEST: NULL SUBMISSION
        // =====================================================
        [Fact]
        public async Task GetMyCompetitionScore_Should_ReturnNull_WhenSubmissionNotFound()
        {
            var context = CreateContext();
            var repo = CreateRepository(context);

            var result = await repo.GetMyCompetitionScore(Guid.NewGuid(), Guid.NewGuid());

            result.Should().BeNull();
        }

        // =====================================================
        // ⭐ TEST: MAP SUBMISSION
        // =====================================================
        [Fact]
        public async Task GetMyCompetitionScore_Should_MapSubmissionCorrectly()
        {
            var context = CreateContext();
            var repo = CreateRepository(context);

            var compId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var submissionId = Guid.NewGuid();

            var comp = CreateCompetition(compId);
            var sub = CreateSubmission(compId, userId, submissionId, comp);

            context.Competitions.Add(comp);
            context.Submissions.Add(sub);
            await context.SaveChangesAsync();

            var result = await repo.GetMyCompetitionScore(compId, userId);

            result.Should().NotBeNull();
            result!.SubmissionId.Should().Be(submissionId);
            result.Title.Should().Be("Test Submission");
        }

        // =====================================================
        // ⭐ TEST: DEFAULT OFFICIAL SCORE
        // =====================================================
        [Fact]
        public async Task GetMyCompetitionScore_Should_ReturnDefault_WhenOfficialScoreMissing()
        {
            var context = CreateContext();
            var repo = CreateRepository(context);

            var compId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var submissionId = Guid.NewGuid();

            var comp = CreateCompetition(compId);
            var sub = CreateSubmission(compId, userId, submissionId, comp);

            context.Competitions.Add(comp);
            context.Submissions.Add(sub);
            await context.SaveChangesAsync();

            var result = await repo.GetMyCompetitionScore(compId, userId);

            result.Should().NotBeNull();
            result!.OrganizerRawScore.Should().Be(0);
            result.OrganizerNormalizedScore.Should().Be(0);
            result.LikeCount.Should().Be(0);
            result.FinalScore.Should().Be(0);
            result.RankNumber.Should().BeNull();
        }

        // =====================================================
        // ⭐ TEST: AVERAGE CRITERIA
        // =====================================================
        [Fact]
        public async Task GetMyCompetitionScore_Should_CalculateAverageCriteriaScore()
        {
            var context = CreateContext();
            var repo = CreateRepository(context);

            var compId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var submissionId = Guid.NewGuid();

            var comp = CreateCompetition(compId);
            var sub = CreateSubmission(compId, userId, submissionId, comp);

            var c1 = CreateCriterion(Guid.NewGuid(), "A", "Design");

            var sheet = new JudgeScoreSheet
            {
                JudgeScoreSheetId = Guid.NewGuid(),
                SubmissionId = submissionId,
                CompetitionId = compId,
                JudgeUserId = Guid.NewGuid(),
                ScoredVersionId = Guid.NewGuid(),
                RawTotalScore = 18,
                NormalizedScore = 90,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                RowVersion = new byte[] { 1 }
            };

            context.Competitions.Add(comp);
            context.Submissions.Add(sub);
            context.ScoringCriteria.Add(c1);
            context.JudgeScoreSheets.Add(sheet);

            context.JudgeScoreItems.AddRange(
                new JudgeScoreItem
                {
                    JudgeScoreItemId = Guid.NewGuid(),
                    CriterionId = c1.CriterionId,
                    Criterion = c1,
                    JudgeScoreSheet = sheet,
                    RawScore = 8
                },
                new JudgeScoreItem
                {
                    JudgeScoreItemId = Guid.NewGuid(),
                    CriterionId = c1.CriterionId,
                    Criterion = c1,
                    JudgeScoreSheet = sheet,
                    RawScore = 10
                }
            );

            await context.SaveChangesAsync();

            var result = await repo.GetMyCompetitionScore(compId, userId);

            result.Should().NotBeNull();
            result!.CriteriaScores.Should().HaveCount(1);
            result.CriteriaScores.First().RawScore.Should().Be(9);
        }

        // =====================================================
        // ⭐ TEST: MULTIPLE CRITERIA
        // =====================================================
        [Fact]
        public async Task GetMyCompetitionScore_Should_HandleMultipleCriteria()
        {
            var context = CreateContext();
            var repo = CreateRepository(context);

            var compId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var submissionId = Guid.NewGuid();

            var comp = CreateCompetition(compId);
            var sub = CreateSubmission(compId, userId, submissionId, comp);

            var c1 = CreateCriterion(Guid.NewGuid(), "A", "A");
            var c2 = CreateCriterion(Guid.NewGuid(), "B", "B");

            var sheet = new JudgeScoreSheet
            {
                JudgeScoreSheetId = Guid.NewGuid(),
                SubmissionId = submissionId,
                CompetitionId = compId,
                JudgeUserId = Guid.NewGuid(),
                ScoredVersionId = Guid.NewGuid(),
                RawTotalScore = 14,
                NormalizedScore = 70,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                RowVersion = new byte[] { 1 }
            };

            context.Competitions.Add(comp);
            context.Submissions.Add(sub);
            context.ScoringCriteria.AddRange(c1, c2);
            context.JudgeScoreSheets.Add(sheet);

            context.JudgeScoreItems.AddRange(
                new JudgeScoreItem
                {
                    JudgeScoreItemId = Guid.NewGuid(),
                    CriterionId = c1.CriterionId,
                    Criterion = c1,
                    JudgeScoreSheet = sheet,
                    RawScore = 8
                },
                new JudgeScoreItem
                {
                    JudgeScoreItemId = Guid.NewGuid(),
                    CriterionId = c2.CriterionId,
                    Criterion = c2,
                    JudgeScoreSheet = sheet,
                    RawScore = 6
                }
            );

            await context.SaveChangesAsync();

            var result = await repo.GetMyCompetitionScore(compId, userId);

            result.Should().NotBeNull();
            result!.CriteriaScores.Should().HaveCount(2);
        }
    }
}