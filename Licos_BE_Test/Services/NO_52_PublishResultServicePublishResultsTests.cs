using FluentAssertions;
using licos_be.Constants;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Models;
using licos_be.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace Licos_BE_Test.Services;

public class PublishResultServiceTests
{
    [Fact]
    public async Task PublishResultsAsync_CompetitionNotFound_ThrowsException()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();

        var repositoryMock = new Mock<IScoreFinalizationRepository>();
        repositoryMock
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Competition?)null);

        var service = CreateService(context, repositoryMock);

        // Act
        Func<Task> act = () => service.PublishResultsAsync(Guid.NewGuid(), Guid.NewGuid());

        // Assert
        var exception = await act.Should().ThrowAsync<Exception>();
        exception.Which.Message.Should().Be("Không tìm thấy cuộc thi");
        repositoryMock.Verify(x => x.GetByIdAsync(It.IsAny<Guid>()), Times.Once);
    }

    [Fact]
    public async Task PublishResultsAsync_UserIsNotOwner_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();

        var competitionId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var competition = CreateCompetition(competitionId, ownerId, CompetitionStatusCode.Judging);

        var repositoryMock = new Mock<IScoreFinalizationRepository>();
        repositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        var service = CreateService(context, repositoryMock);

        // Act
        Func<Task> act = () => service.PublishResultsAsync(competitionId, otherUserId);

        // Assert
        var exception = await act.Should().ThrowAsync<UnauthorizedAccessException>();
        exception.Which.Message.Should().Be("Không có quyền truy cập");
        repositoryMock.Verify(x => x.GetByIdAsync(competitionId), Times.Once);
    }

    [Fact]
    public async Task PublishResultsAsync_CompetitionIsNotJudging_ThrowsInvalidOperationException()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();

        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateCompetition(competitionId, userId, CompetitionStatusCode.Draft);

        var repositoryMock = new Mock<IScoreFinalizationRepository>();
        repositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        var service = CreateService(context, repositoryMock);

        // Act
        Func<Task> act = () => service.PublishResultsAsync(competitionId, userId);

        // Assert
        var exception = await act.Should().ThrowAsync<InvalidOperationException>();
        exception.Which.Message.Should().Be("Cuộc thi phải ở trạng thái ĐANG CHẤM ĐIỂM");
        repositoryMock.Verify(x => x.GetByIdAsync(competitionId), Times.Once);
    }

    [Fact]
    public async Task PublishResultsAsync_NoOfficialScores_ThrowsException()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();

        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateCompetition(competitionId, userId, CompetitionStatusCode.Judging);

        await InsertCompetitionAsync(connection, competition);

        var repositoryMock = new Mock<IScoreFinalizationRepository>();
        repositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        var service = CreateService(context, repositoryMock);

        // Act
        Func<Task> act = () => service.PublishResultsAsync(competitionId, userId);

        // Assert
        var exception = await act.Should().ThrowAsync<Exception>();
        exception.Which.Message.Should().Be("Không có điểm số");
        repositoryMock.Verify(x => x.GetByIdAsync(competitionId), Times.Once);
    }

    [Fact]
    public async Task PublishResultsAsync_ScoreRankNumberIsNull_ThrowsException()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();

        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateCompetition(competitionId, userId, CompetitionStatusCode.Judging);
        var score = CreateScore(competitionId, rankNumber: null);

        await InsertCompetitionAsync(connection, competition);
        await InsertOfficialScoreAsync(connection, score);

        var repositoryMock = new Mock<IScoreFinalizationRepository>();
        repositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        var service = CreateService(context, repositoryMock);

        // Act
        Func<Task> act = () => service.PublishResultsAsync(competitionId, userId);

        // Assert
        var exception = await act.Should().ThrowAsync<Exception>();
        exception.Which.Message.Should().Be("Xếp hạng chưa sẵn sàng");
        repositoryMock.Verify(x => x.GetByIdAsync(competitionId), Times.Once);
    }

    [Fact]
    public async Task PublishResultsAsync_NoCompetitionRowToUpdate_ThrowsException()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();

        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateCompetition(competitionId, userId, CompetitionStatusCode.Judging);
        var score = CreateScore(competitionId, rankNumber: 1);

        await InsertOfficialScoreAsync(connection, score);

        var repositoryMock = new Mock<IScoreFinalizationRepository>();
        repositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        var service = CreateService(context, repositoryMock);

        // Act
        Func<Task> act = () => service.PublishResultsAsync(competitionId, userId);

        // Assert
        var exception = await act.Should().ThrowAsync<Exception>();
        exception.Which.Message.Should().Be("Cập nhật thất bại");
        repositoryMock.Verify(x => x.GetByIdAsync(competitionId), Times.Once);
    }

    [Fact]
    public async Task PublishResultsAsync_AppealReceptionDaysIsNull_PublishesResultsAndLeavesAppealCloseAtNull()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();

        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var competition = CreateCompetition(competitionId, userId, CompetitionStatusCode.Judging, appealReceptionDays: null);
        var score = CreateScore(competitionId, rankNumber: 1);

        await InsertCompetitionAsync(connection, competition);
        await InsertOfficialScoreAsync(connection, score);

        var repositoryMock = new Mock<IScoreFinalizationRepository>();
        repositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        var service = CreateService(context, repositoryMock);

        var before = DateTime.UtcNow;

        // Act
        await service.PublishResultsAsync(competitionId, userId);

        // Assert
        await using var verifyContext = CreateContext(connection);
        var updatedCompetition = await verifyContext.Competitions.SingleAsync(x => x.CompetitionId == competitionId);
        var updatedScore = await verifyContext.OfficialScores.SingleAsync(x => x.CompetitionId == competitionId);

        updatedCompetition.PreviousStatusCode.Should().Be(CompetitionStatusCode.Judging);
        updatedCompetition.StatusCode.Should().Be(CompetitionStatusCode.StatusResultsPublished);
        updatedCompetition.ResultsPublishedAt.Should().NotBeNull();
        updatedCompetition.ResultsPublishedAt.Should().BeOnOrAfter(before);
        updatedCompetition.AppealCloseAt.Should().BeNull();
        updatedCompetition.UpdatedByUserId.Should().Be(userId);

        updatedScore.IsPublished.Should().BeTrue();
        updatedScore.PublishedAt.Should().NotBeNull();
        updatedScore.PublishedAt.Should().Be(updatedScore.UpdatedAt);
        updatedScore.UpdatedByUserId.Should().Be(userId);

        repositoryMock.Verify(x => x.GetByIdAsync(competitionId), Times.Once);
    }

    [Fact]
    public async Task PublishResultsAsync_AppealReceptionDaysHasValue_PublishesResultsAndCalculatesAppealCloseAt()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();

        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var appealReceptionDays = 3;
        var competition = CreateCompetition(competitionId, userId, CompetitionStatusCode.Judging, appealReceptionDays: appealReceptionDays);
        var score = CreateScore(competitionId, rankNumber: 1);

        await InsertCompetitionAsync(connection, competition);
        await InsertOfficialScoreAsync(connection, score);

        var repositoryMock = new Mock<IScoreFinalizationRepository>();
        repositoryMock
            .Setup(x => x.GetByIdAsync(competitionId))
            .ReturnsAsync(competition);

        var service = CreateService(context, repositoryMock);

        // Act
        await service.PublishResultsAsync(competitionId, userId);

        // Assert
        await using var verifyContext = CreateContext(connection);
        var updatedCompetition = await verifyContext.Competitions.SingleAsync(x => x.CompetitionId == competitionId);
        var updatedScore = await verifyContext.OfficialScores.SingleAsync(x => x.CompetitionId == competitionId);

        updatedCompetition.PreviousStatusCode.Should().Be(CompetitionStatusCode.Judging);
        updatedCompetition.StatusCode.Should().Be(CompetitionStatusCode.StatusResultsPublished);
        updatedCompetition.ResultsPublishedAt.Should().NotBeNull();
        updatedCompetition.AppealCloseAt.Should().NotBeNull();
        updatedCompetition.AppealCloseAt!.Value.Should().BeCloseTo(updatedCompetition.ResultsPublishedAt!.Value.AddDays(appealReceptionDays), TimeSpan.FromSeconds(1));
        updatedCompetition.UpdatedByUserId.Should().Be(userId);

        updatedScore.IsPublished.Should().BeTrue();
        updatedScore.PublishedAt.Should().NotBeNull();
        updatedScore.UpdatedByUserId.Should().Be(userId);
        updatedScore.UpdatedAt.Should().Be(updatedScore.PublishedAt);

        repositoryMock.Verify(x => x.GetByIdAsync(competitionId), Times.Once);
    }

    private static PublishResultService CreateService(
        LicosDbContext context,
        Mock<IScoreFinalizationRepository> repositoryMock)
    {
        var notificationServiceMock = new Mock<INotificationService>();
        return new PublishResultService(
            context,
            repositoryMock.Object,
            notificationServiceMock.Object,
            new Mock<ILogger<PublishResultService>>().Object);
    }

    private static async Task InsertCompetitionAsync(SqliteConnection connection, Competition competition)
    {
        const string sql = @"
INSERT INTO Competitions (
    CompetitionId, CompetitionCode, Title, Summary, Description, RulesText, SubmissionDriveUrl, BannerId,
    StatusCode, PreviousStatusCode, ParticipationModeCode, EvaluationModeCode, FundingSourceCode,
    TotalBudgetVnd, OrganizerWeightPct, LikeWeightPct, MinTeamMembers, MaxTeamMembers, MaxTeams,
    RegistrationOpenAt, RegistrationCloseAt, SubmissionOpenAt, SubmissionCloseAt, ExpectedResultsPublishedAt,
    VotingOpenAt, VotingCloseAt, ResultsPublishedAt, AppealReceptionDays, AppealCloseAt, AwardedAt, ClosedAt,
    ApprovedAt, ApprovedByUserId, MentorReviewStatusCode, MentorReviewRequestedAt, MentorReviewRequestedByUserId,
    MentorReviewedAt, MentorReviewedByUserId, MentorReviewNote, CreatedByUserId, UpdatedByUserId, PausedAt,
    PausedByUserId, PauseReason, CreatedAt, UpdatedAt, RowVersion)
VALUES (
    $CompetitionId, $CompetitionCode, $Title, $Summary, $Description, $RulesText, $SubmissionDriveUrl, $BannerId,
    $StatusCode, $PreviousStatusCode, $ParticipationModeCode, $EvaluationModeCode, $FundingSourceCode,
    $TotalBudgetVnd, $OrganizerWeightPct, $LikeWeightPct, $MinTeamMembers, $MaxTeamMembers, $MaxTeams,
    $RegistrationOpenAt, $RegistrationCloseAt, $SubmissionOpenAt, $SubmissionCloseAt, $ExpectedResultsPublishedAt,
    $VotingOpenAt, $VotingCloseAt, $ResultsPublishedAt, $AppealReceptionDays, $AppealCloseAt, $AwardedAt, $ClosedAt,
    $ApprovedAt, $ApprovedByUserId, $MentorReviewStatusCode, $MentorReviewRequestedAt, $MentorReviewRequestedByUserId,
    $MentorReviewedAt, $MentorReviewedByUserId, $MentorReviewNote, $CreatedByUserId, $UpdatedByUserId, $PausedAt,
    $PausedByUserId, $PauseReason, $CreatedAt, $UpdatedAt, $RowVersion);";

        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        AddCompetitionParameters(command, competition);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task InsertOfficialScoreAsync(SqliteConnection connection, OfficialScore score)
    {
        const string sql = @"
INSERT INTO OfficialScores (
    OfficialScoreId, CompetitionId, SubmissionId, ScoredVersionId, ConsensusSummary, OrganizerRawScore,
    OrganizerNormalizedScore, LikeCount, LikeNormalizedScore, FinalScore, RankNumber, IsPublished, PublishedAt,
    FinalizedAt, FinalizedByUserId, UpdatedByUserId, CreatedAt, UpdatedAt, RowVersion)
VALUES (
    $OfficialScoreId, $CompetitionId, $SubmissionId, $ScoredVersionId, $ConsensusSummary, $OrganizerRawScore,
    $OrganizerNormalizedScore, $LikeCount, $LikeNormalizedScore, $FinalScore, $RankNumber, $IsPublished, $PublishedAt,
    $FinalizedAt, $FinalizedByUserId, $UpdatedByUserId, $CreatedAt, $UpdatedAt, $RowVersion);";

        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        AddOfficialScoreParameters(command, score);
        await command.ExecuteNonQueryAsync();
    }

    private static void AddCompetitionParameters(SqliteCommand command, Competition competition)
    {
        command.Parameters.AddWithValue("$CompetitionId", competition.CompetitionId);
        command.Parameters.AddWithValue("$CompetitionCode", competition.CompetitionCode);
        command.Parameters.AddWithValue("$Title", competition.Title);
        command.Parameters.AddWithValue("$Summary", (object?)competition.Summary ?? DBNull.Value);
        command.Parameters.AddWithValue("$Description", (object?)competition.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("$RulesText", (object?)competition.RulesText ?? DBNull.Value);
        command.Parameters.AddWithValue("$SubmissionDriveUrl", competition.SubmissionDriveUrl);
        command.Parameters.AddWithValue("$BannerId", (object?)competition.BannerId ?? DBNull.Value);
        command.Parameters.AddWithValue("$StatusCode", competition.StatusCode);
        command.Parameters.AddWithValue("$PreviousStatusCode", (object?)competition.PreviousStatusCode ?? DBNull.Value);
        command.Parameters.AddWithValue("$ParticipationModeCode", competition.ParticipationModeCode);
        command.Parameters.AddWithValue("$EvaluationModeCode", competition.EvaluationModeCode);
        command.Parameters.AddWithValue("$FundingSourceCode", competition.FundingSourceCode);
        command.Parameters.AddWithValue("$TotalBudgetVnd", competition.TotalBudgetVnd);
        command.Parameters.AddWithValue("$OrganizerWeightPct", competition.OrganizerWeightPct);
        command.Parameters.AddWithValue("$LikeWeightPct", competition.LikeWeightPct);
        command.Parameters.AddWithValue("$MinTeamMembers", (object?)competition.MinTeamMembers ?? DBNull.Value);
        command.Parameters.AddWithValue("$MaxTeamMembers", (object?)competition.MaxTeamMembers ?? DBNull.Value);
        command.Parameters.AddWithValue("$MaxTeams", (object?)competition.MaxTeams ?? DBNull.Value);
        command.Parameters.AddWithValue("$RegistrationOpenAt", competition.RegistrationOpenAt);
        command.Parameters.AddWithValue("$RegistrationCloseAt", competition.RegistrationCloseAt);
        command.Parameters.AddWithValue("$SubmissionOpenAt", competition.SubmissionOpenAt);
        command.Parameters.AddWithValue("$SubmissionCloseAt", competition.SubmissionCloseAt);
        command.Parameters.AddWithValue("$ExpectedResultsPublishedAt", competition.ExpectedResultsPublishedAt);
        command.Parameters.AddWithValue("$VotingOpenAt", (object?)competition.VotingOpenAt ?? DBNull.Value);
        command.Parameters.AddWithValue("$VotingCloseAt", (object?)competition.VotingCloseAt ?? DBNull.Value);
        command.Parameters.AddWithValue("$ResultsPublishedAt", (object?)competition.ResultsPublishedAt ?? DBNull.Value);
        command.Parameters.AddWithValue("$AppealReceptionDays", (object?)competition.AppealReceptionDays ?? DBNull.Value);
        command.Parameters.AddWithValue("$AppealCloseAt", (object?)competition.AppealCloseAt ?? DBNull.Value);
        command.Parameters.AddWithValue("$AwardedAt", (object?)competition.AwardedAt ?? DBNull.Value);
        command.Parameters.AddWithValue("$ClosedAt", (object?)competition.ClosedAt ?? DBNull.Value);
        command.Parameters.AddWithValue("$ApprovedAt", (object?)competition.ApprovedAt ?? DBNull.Value);
        command.Parameters.AddWithValue("$ApprovedByUserId", (object?)competition.ApprovedByUserId ?? DBNull.Value);
        command.Parameters.AddWithValue("$MentorReviewStatusCode", competition.MentorReviewStatusCode);
        command.Parameters.AddWithValue("$MentorReviewRequestedAt", (object?)competition.MentorReviewRequestedAt ?? DBNull.Value);
        command.Parameters.AddWithValue("$MentorReviewRequestedByUserId", (object?)competition.MentorReviewRequestedByUserId ?? DBNull.Value);
        command.Parameters.AddWithValue("$MentorReviewedAt", (object?)competition.MentorReviewedAt ?? DBNull.Value);
        command.Parameters.AddWithValue("$MentorReviewedByUserId", (object?)competition.MentorReviewedByUserId ?? DBNull.Value);
        command.Parameters.AddWithValue("$MentorReviewNote", (object?)competition.MentorReviewNote ?? DBNull.Value);
        command.Parameters.AddWithValue("$CreatedByUserId", competition.CreatedByUserId);
        command.Parameters.AddWithValue("$UpdatedByUserId", (object?)competition.UpdatedByUserId ?? DBNull.Value);
        command.Parameters.AddWithValue("$PausedAt", (object?)competition.PausedAt ?? DBNull.Value);
        command.Parameters.AddWithValue("$PausedByUserId", (object?)competition.PausedByUserId ?? DBNull.Value);
        command.Parameters.AddWithValue("$PauseReason", (object?)competition.PauseReason ?? DBNull.Value);
        command.Parameters.AddWithValue("$CreatedAt", competition.CreatedAt);
        command.Parameters.AddWithValue("$UpdatedAt", competition.UpdatedAt);
        command.Parameters.AddWithValue("$RowVersion", competition.RowVersion);
    }

    private static void AddOfficialScoreParameters(SqliteCommand command, OfficialScore score)
    {
        command.Parameters.AddWithValue("$OfficialScoreId", score.OfficialScoreId);
        command.Parameters.AddWithValue("$CompetitionId", score.CompetitionId);
        command.Parameters.AddWithValue("$SubmissionId", score.SubmissionId);
        command.Parameters.AddWithValue("$ScoredVersionId", score.ScoredVersionId);
        command.Parameters.AddWithValue("$ConsensusSummary", (object?)score.ConsensusSummary ?? DBNull.Value);
        command.Parameters.AddWithValue("$OrganizerRawScore", score.OrganizerRawScore);
        command.Parameters.AddWithValue("$OrganizerNormalizedScore", score.OrganizerNormalizedScore);
        command.Parameters.AddWithValue("$LikeCount", score.LikeCount);
        command.Parameters.AddWithValue("$LikeNormalizedScore", score.LikeNormalizedScore);
        command.Parameters.AddWithValue("$FinalScore", score.FinalScore);
        command.Parameters.AddWithValue("$RankNumber", (object?)score.RankNumber ?? DBNull.Value);
        command.Parameters.AddWithValue("$IsPublished", score.IsPublished);
        command.Parameters.AddWithValue("$PublishedAt", (object?)score.PublishedAt ?? DBNull.Value);
        command.Parameters.AddWithValue("$FinalizedAt", (object?)score.FinalizedAt ?? DBNull.Value);
        command.Parameters.AddWithValue("$FinalizedByUserId", (object?)score.FinalizedByUserId ?? DBNull.Value);
        command.Parameters.AddWithValue("$UpdatedByUserId", (object?)score.UpdatedByUserId ?? DBNull.Value);
        command.Parameters.AddWithValue("$CreatedAt", score.CreatedAt);
        command.Parameters.AddWithValue("$UpdatedAt", score.UpdatedAt);
        command.Parameters.AddWithValue("$RowVersion", score.RowVersion);
    }

    private static LicosDbContext CreateContext(SqliteConnection connection)
    {
        using (var pragmaCommand = connection.CreateCommand())
        {
            pragmaCommand.CommandText = "PRAGMA foreign_keys = OFF;";
            pragmaCommand.ExecuteNonQuery();
        }

        var options = new DbContextOptionsBuilder<LicosDbContext>()
            .UseSqlite(connection)
            .Options;

        return new LicosDbContext(options);
    }

    private static Competition CreateCompetition(
        Guid competitionId,
        Guid createdByUserId,
        string statusCode,
        int? appealReceptionDays = 2)
    {
        var nowUtc = DateTime.UtcNow;
        var competition = P0TestHelpers.BuildCompetitionEntity(
            competitionId,
            createdByUserId,
            nowUtc,
            statusCode: statusCode,
            maxTeams: 10);

        competition.AppealReceptionDays = appealReceptionDays;
        competition.RowVersion = [1, 2, 3, 4, 5, 6, 7, 8];
        return competition;
    }

    private static OfficialScore CreateScore(Guid competitionId, int? rankNumber)
    {
        var nowUtc = DateTime.UtcNow;

        return new OfficialScore
        {
            OfficialScoreId = Guid.NewGuid(),
            CompetitionId = competitionId,
            SubmissionId = Guid.NewGuid(),
            ScoredVersionId = Guid.NewGuid(),
            ConsensusSummary = null,
            OrganizerRawScore = 50m,
            OrganizerNormalizedScore = 50m,
            LikeCount = 10,
            LikeNormalizedScore = 50m,
            FinalScore = 50m,
            RankNumber = rankNumber,
            IsPublished = false,
            PublishedAt = null,
            FinalizedAt = null,
            FinalizedByUserId = null,
            UpdatedByUserId = null,
            CreatedAt = nowUtc.AddDays(-1),
            UpdatedAt = nowUtc.AddHours(-1),
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
        };
    }
}
