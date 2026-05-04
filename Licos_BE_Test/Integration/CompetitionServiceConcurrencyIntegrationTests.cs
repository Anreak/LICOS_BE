using FluentAssertions;
using licos_be.DTOs;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Repositories;
using licos_be.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Moq;

namespace Licos_BE_Test.Integration;

[Collection(SqlServerConcurrencyCollection.Name)]
public sealed class CompetitionServiceConcurrencyIntegrationTests(SqlServerConcurrencyFixture fixture)
{
    private readonly SqlServerConcurrencyFixture _fixture = fixture;

    [Fact]
    public async Task UpdateCompetitionConfigurationAsync_SuccessfulUpdate_ChangesVersionToken()
    {
        var seeded = await SeedDraftLikeOnlyCompetitionAsync();

        await using var db = _fixture.CreateDbContext();
        var service = CreateService(db);

        var current = await service.GetByIdAsync(seeded.CompetitionId, CancellationToken.None);
        current.VersionToken.Should().NotBeNullOrWhiteSpace();

        var request = BuildConfigurationUpdateRequest(current, current.VersionToken!, "Updated summary from integration test");
        var updated = await service.UpdateCompetitionConfigurationAsync(
            seeded.CompetitionId,
            seeded.ActorUserId,
            request,
            CancellationToken.None);

        updated.VersionToken.Should().NotBeNullOrWhiteSpace();
        updated.VersionToken.Should().NotBe(current.VersionToken);
    }

    [Fact]
    public async Task UpdateCompetitionConfigurationAsync_StaleVersionToken_ThrowsCompetitionConcurrencyException_WithLatestSnapshot()
    {
        var seeded = await SeedDraftLikeOnlyCompetitionAsync();

        string staleToken;
        await using (var initialDb = _fixture.CreateDbContext())
        {
            var service = CreateService(initialDb);
            var current = await service.GetByIdAsync(seeded.CompetitionId, CancellationToken.None);
            staleToken = current.VersionToken!;
        }

        await using (var competingDb = _fixture.CreateDbContext())
        {
            var competition = await competingDb.Competitions
                .SingleAsync(x => x.CompetitionId == seeded.CompetitionId);
            competition.Summary = "Competing writer update";
            competition.UpdatedAt = DateTime.UtcNow;
            competition.UpdatedByUserId = seeded.ActorUserId;
            await competingDb.SaveChangesAsync();
        }

        await using var verifyDb = _fixture.CreateDbContext();
        var serviceAfterCompetingWrite = CreateService(verifyDb);

        var latest = await serviceAfterCompetingWrite.GetByIdAsync(seeded.CompetitionId, CancellationToken.None);
        latest.VersionToken.Should().NotBe(staleToken);

        var request = BuildConfigurationUpdateRequest(latest, staleToken, "This update must conflict");

        var act = async () => await serviceAfterCompetingWrite.UpdateCompetitionConfigurationAsync(
            seeded.CompetitionId,
            seeded.ActorUserId,
            request,
            CancellationToken.None);

        var ex = await act.Should().ThrowAsync<CompetitionConcurrencyException>();
        ex.Which.CurrentVersionToken.Should().Be(latest.VersionToken);
        ex.Which.CurrentUpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task UpdateCompetitionConfigurationAsync_SaveChangesRace_MapsToCompetitionConcurrencyException()
    {
        var seeded = await SeedDraftLikeOnlyCompetitionAsync();

        await using var readDb = _fixture.CreateDbContext();
        var readService = CreateService(readDb);
        var current = await readService.GetByIdAsync(seeded.CompetitionId, CancellationToken.None);
        current.VersionToken.Should().NotBeNullOrWhiteSpace();

        var interceptor = new SingleShotConcurrentCompetitionUpdateInterceptor(
            _fixture.ConnectionString,
            seeded.CompetitionId,
            seeded.ActorUserId);

        await using var raceDb = _fixture.CreateDbContext(interceptor);
        var raceService = CreateService(raceDb);

        var request = BuildConfigurationUpdateRequest(
            current,
            current.VersionToken!,
            "Main writer update that should hit concurrency race");

        var act = async () => await raceService.UpdateCompetitionConfigurationAsync(
            seeded.CompetitionId,
            seeded.ActorUserId,
            request,
            CancellationToken.None);

        var ex = await act.Should().ThrowAsync<CompetitionConcurrencyException>();
        ex.Which.CurrentVersionToken.Should().NotBeNullOrWhiteSpace();
        ex.Which.CurrentVersionToken.Should().NotBe(current.VersionToken);
        ex.Which.CurrentUpdatedAt.Should().NotBeNull();
    }

    private CompetitionService CreateService(LicosDbContext db)
    {
        var notification = new Mock<INotificationService>();
        notification
            .Setup(x => x.NotifyAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, string>>(),
                It.IsAny<bool>()))
            .Returns(Task.CompletedTask);
        notification
            .Setup(x => x.NotifyBulkAsync(
                It.IsAny<List<(Guid userId, Dictionary<string, string> data)>>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .Returns(Task.CompletedTask);

        var logger = new Mock<ILogger<CompetitionService>>();
        var teamService = new Mock<ITeamService>();
        var mediaService = new Mock<IMediaService>();
        return new CompetitionService(
            new CompetitionRepository(db),
            new ParticipantRepository(db),
            notification.Object,
            logger.Object,
            teamService.Object,
            mediaService.Object);
    }

    private async Task<(Guid CompetitionId, Guid ActorUserId)> SeedDraftLikeOnlyCompetitionAsync()
    {
        var now = DateTime.UtcNow;
        var actorUserId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();

        await using var db = _fixture.CreateDbContext();

        db.Users.Add(new User
        {
            UserId = actorUserId,
            Email = $"organizer-{actorUserId:N}@licos.test",
            FullName = "Organizer Integration",
            Status = "ACTIVE",
            CreatedAt = now
        });

        db.Competitions.Add(new Competition
        {
            CompetitionId = competitionId,
            CompetitionCode = $"INT-{Guid.NewGuid():N}"[..20].ToUpperInvariant(),
            Title = "Competition Integration",
            Summary = "Initial summary",
            Description = "Initial description",
            RulesText = "Initial rules",
            SubmissionDriveUrl = "https://drive.example.com/integration",
            BannerId = null,
            StatusCode = "DRAFT",
            PreviousStatusCode = null,
            ParticipationModeCode = "INDIVIDUAL",
            EvaluationModeCode = "LIKE_ONLY",
            FundingSourceCode = "SELF_RAISED",
            TotalBudgetVnd = 5000000m,
            OrganizerWeightPct = 0,
            LikeWeightPct = 100,
            MinTeamMembers = null,
            MaxTeamMembers = null,
            MaxTeams = null,
            RegistrationOpenAt = now.AddDays(1),
            RegistrationCloseAt = now.AddDays(2),
            SubmissionOpenAt = now.AddDays(3),
            SubmissionCloseAt = now.AddDays(5),
            ExpectedResultsPublishedAt = now.AddDays(6),
            AppealReceptionDays = 3,
            VotingOpenAt = now.AddDays(5),
            VotingCloseAt = now.AddDays(6),
            ResultsPublishedAt = null,
            AppealCloseAt = null,
            ApprovedAt = null,
            ApprovedByUserId = null,
            MentorReviewStatusCode = "NOT_REQUESTED",
            MentorReviewRequestedAt = null,
            MentorReviewRequestedByUserId = null,
            MentorReviewedAt = null,
            MentorReviewedByUserId = null,
            MentorReviewNote = null,
            CreatedByUserId = actorUserId,
            UpdatedByUserId = actorUserId,
            PausedAt = null,
            PausedByUserId = null,
            PauseReason = null,
            CreatedAt = now,
            UpdatedAt = now
        });

        await db.SaveChangesAsync();

        return (competitionId, actorUserId);
    }

    private static CompetitionConfigurationUpdateRequest BuildConfigurationUpdateRequest(
        CompetitionResponse current,
        string expectedVersionToken,
        string summary)
    {
        return new CompetitionConfigurationUpdateRequest
        {
            Settings = new CompetitionUpsertRequest
            {
                CompetitionCode = current.CompetitionCode,
                Title = current.Title,
                Summary = summary,
                Description = current.Description,
                RulesText = current.RulesText,
                SubmissionDriveUrl = current.SubmissionDriveUrl,
                BannerId = current.BannerId,
                OrganizerJudgeUserIds = current.OrganizerJudgeUserIds,
                ParticipationModeCode = current.ParticipationModeCode,
                EvaluationModeCode = current.EvaluationModeCode,
                FundingSourceCode = current.FundingSourceCode,
                TotalBudgetVnd = current.TotalBudgetVnd,
                OrganizerWeightPct = current.OrganizerWeightPct,
                LikeWeightPct = current.LikeWeightPct,
                MinTeamMembers = current.MinTeamMembers,
                MaxTeamMembers = current.MaxTeamMembers,
                MaxTeams = current.MaxTeams,
                RegistrationOpenAt = current.RegistrationOpenAt,
                RegistrationCloseAt = current.RegistrationCloseAt,
                SubmissionOpenAt = current.SubmissionOpenAt,
                SubmissionCloseAt = current.SubmissionCloseAt,
                VotingOpenAt = current.VotingOpenAt,
                VotingCloseAt = current.VotingCloseAt,
                ExpectedResultsPublishedAt = current.ExpectedResultsPublishedAt,
                AppealReceptionDays = current.AppealReceptionDays
            },
            Criteria = [],
            ExpectedVersionToken = expectedVersionToken
        };
    }

    private sealed class SingleShotConcurrentCompetitionUpdateInterceptor(
        string connectionString,
        Guid competitionId,
        Guid updatedByUserId) : SaveChangesInterceptor
    {
        private readonly string _connectionString = connectionString;
        private readonly Guid _competitionId = competitionId;
        private readonly Guid _updatedByUserId = updatedByUserId;
        private int _executed;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (Interlocked.Exchange(ref _executed, 1) == 0)
            {
                await using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync(cancellationToken);

                await using var command = connection.CreateCommand();
                command.CommandText = @"
UPDATE competition.Competitions
SET Summary = @summary,
    UpdatedAt = SYSUTCDATETIME(),
    UpdatedByUserId = @updatedByUserId
WHERE CompetitionId = @competitionId;";

                command.Parameters.Add(new SqlParameter("@summary", "Concurrent writer update before SaveChanges"));
                command.Parameters.Add(new SqlParameter("@updatedByUserId", _updatedByUserId));
                command.Parameters.Add(new SqlParameter("@competitionId", _competitionId));

                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            return await base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }
}
