using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using licos_be.DTOs;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Licos_BE_Test.Services;

public class NO_35_CompetitionServiceUpdateCompetitionSettingsTests
{
    private static readonly DateTime BaseUtcTime = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task UpdateCompetitionSettingsAsync_InvalidCompetitionCode_ThrowsBadRequest()
    {
        // Arrange
        var service = CreateService(out var competitionRepositoryMock, out _, out _);
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var request = CreateRequest(competitionCode: "   ");

        // Act
        Func<Task> act = async () => await service.UpdateCompetitionSettingsAsync(
            competitionId,
            currentUserId,
            request,
            CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        exception.Which.Message.Should().Be("Mã cuộc thi là bắt buộc.");
        competitionRepositoryMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateCompetitionSettingsAsync_CompetitionNotFound_ThrowsNotFound()
    {
        // Arrange
        var service = CreateService(out var competitionRepositoryMock, out _, out _);
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var request = CreateRequest();

        competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Competition?)null);

        // Act
        Func<Task> act = async () => await service.UpdateCompetitionSettingsAsync(
            competitionId,
            currentUserId,
            request,
            CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        competitionRepositoryMock.Verify(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateCompetitionSettingsAsync_TerminalCompetition_ThrowsBadRequest()
    {
        // Arrange
        var service = CreateService(out var competitionRepositoryMock, out _, out _);
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var request = CreateRequest();
        var competition = CreateCompetition(statusCode: "CLOSED");

        competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);

        // Act
        Func<Task> act = async () => await service.UpdateCompetitionSettingsAsync(
            competitionId,
            currentUserId,
            request,
            CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        exception.Which.Message.Should().Be("Cấu hình cuộc thi bị khóa khi trạng thái là ĐÓNG hoặc HỦY.");
        competitionRepositoryMock.Verify(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateCompetitionSettingsAsync_BannerDoesNotExist_ThrowsConflict()
    {
        // Arrange
        var service = CreateService(out var competitionRepositoryMock, out _, out _);
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var bannerId = Guid.NewGuid();
        var request = CreateRequest(
            bannerId: bannerId,
            evaluationModeCode: "like_only",
            votingOpenAt: BaseUtcTime.AddDays(4),
            votingCloseAt: BaseUtcTime.AddDays(5),
            expectedResultsPublishedAt: BaseUtcTime.AddDays(6));
        var competition = CreateCompetition(statusCode: "DRAFT");

        competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);
        competitionRepositoryMock
            .Setup(x => x.GetMediaByIdAsync(bannerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Media?)null);

        // Act
        Func<Task> act = async () => await service.UpdateCompetitionSettingsAsync(
            competitionId,
            currentUserId,
            request,
            CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        exception.Which.Message.Should().Contain("BANNER_POLICY_VIOLATION");
        competitionRepositoryMock.Verify(x => x.GetMediaByIdAsync(bannerId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateCompetitionSettingsAsync_OrganizerJudgeAssignmentRequired_ThrowsBadRequest()
    {
        // Arrange
        var service = CreateService(out var competitionRepositoryMock, out _, out _);
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var request = CreateRequest(evaluationModeCode: "organizer_only");
        var competition = CreateCompetition(statusCode: "DRAFT");

        competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);

        // Act
        Func<Task> act = async () => await service.UpdateCompetitionSettingsAsync(
            competitionId,
            currentUserId,
            request,
            CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        exception.Which.Message.Should().Contain("ORGANIZER_JUDGES_REQUIRED_FOR_SCORING");
        competitionRepositoryMock.Verify(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateCompetitionSettingsAsync_TeamSizeRulesLocked_ThrowsConflict()
    {
        // Arrange
        var service = CreateService(out var competitionRepositoryMock, out _, out _);
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var request = CreateRequest(
            participationModeCode: "team",
            evaluationModeCode: "like_only",
            minTeamMembers: 2,
            maxTeamMembers: 5,
            maxTeams: 10,
            votingOpenAt: BaseUtcTime.AddDays(4),
            votingCloseAt: BaseUtcTime.AddDays(5),
            expectedResultsPublishedAt: BaseUtcTime.AddDays(6));
        var competition = CreateCompetition(
            statusCode: "SUBMISSION_OPEN",
            minTeamMembers: 1,
            maxTeamMembers: 5,
            maxTeams: 10);

        competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);

        // Act
        Func<Task> act = async () => await service.UpdateCompetitionSettingsAsync(
            competitionId,
            currentUserId,
            request,
            CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        exception.Which.Message.Should().Contain("TEAM_SIZE_RULE_LOCKED_AFTER_SUBMISSION_OPEN");
        competitionRepositoryMock.Verify(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateCompetitionSettingsAsync_BudgetBelowCommittedPrizeTotal_ThrowsBadRequest()
    {
        // Arrange
        var service = CreateService(out var competitionRepositoryMock, out _, out _);
        var competitionId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var request = CreateRequest(totalBudgetVnd: 100m, evaluationModeCode: "like_only");
        var competition = CreateCompetition(statusCode: "DRAFT", totalBudgetVnd: 1000m);

        competitionRepositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(competition);
        competitionRepositoryMock
            .Setup(x => x.GetCommittedPrizeMonetaryTotalAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(200m);

        // Act
        Func<Task> act = async () => await service.UpdateCompetitionSettingsAsync(
            competitionId,
            currentUserId,
            request,
            CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        exception.Which.Message.Should().Contain("Tổng ngân sách không thể giảm xuống dưới tổng giá trị giải thưởng đã cam kết.");
        competitionRepositoryMock.Verify(x => x.GetCommittedPrizeMonetaryTotalAsync(competitionId, It.IsAny<CancellationToken>()), Times.Once);
    }


    private static CompetitionService CreateService(
        out Mock<ICompetitionRepository> competitionRepositoryMock,
        out Mock<INotificationService> notificationServiceMock,
        out Mock<ILogger<CompetitionService>> loggerMock)
    {
        competitionRepositoryMock = new Mock<ICompetitionRepository>();
        notificationServiceMock = new Mock<INotificationService>();
        loggerMock = new Mock<ILogger<CompetitionService>>();
        var participantRepositoryMock = new Mock<IParticipantRepository>();
        var teamServiceMock = new Mock<ITeamService>();
        var mediaServiceMock = new Mock<IMediaService>();

        return new CompetitionService(
            competitionRepositoryMock.Object,
            participantRepositoryMock.Object,
            notificationServiceMock.Object,
            loggerMock.Object,
            teamServiceMock.Object,
            mediaServiceMock.Object);
    }

    private static Competition CreateCompetition(
        string statusCode = "DRAFT",
        decimal totalBudgetVnd = 1000m,
        byte? minTeamMembers = null,
        byte? maxTeamMembers = null,
        int? maxTeams = null,
        string evaluationModeCode = "ORGANIZER_ONLY",
        IEnumerable<CompetitionOrganizerJudge>? organizerJudges = null)
    {
        return new Competition
        {
            CompetitionId = Guid.NewGuid(),
            CompetitionCode = "COMP-001",
            Title = "Original title",
            Summary = "Original summary",
            Description = "Original description",
            RulesText = "Original rules",
            SubmissionDriveUrl = "https://example.com/submission",
            BannerId = null,
            StatusCode = statusCode,
            PreviousStatusCode = null,
            ParticipationModeCode = "INDIVIDUAL",
            EvaluationModeCode = evaluationModeCode,
            FundingSourceCode = "LAB",
            TotalBudgetVnd = totalBudgetVnd,
            OrganizerWeightPct = 100m,
            LikeWeightPct = 0m,
            MinTeamMembers = minTeamMembers,
            MaxTeamMembers = maxTeamMembers,
            MaxTeams = maxTeams,
            RegistrationOpenAt = BaseUtcTime,
            RegistrationCloseAt = BaseUtcTime.AddDays(1),
            SubmissionOpenAt = BaseUtcTime.AddDays(1),
            SubmissionCloseAt = BaseUtcTime.AddDays(2),
            ExpectedResultsPublishedAt = BaseUtcTime.AddDays(6),
            AppealReceptionDays = 7,
            VotingOpenAt = null,
            VotingCloseAt = null,
            MentorReviewStatusCode = "NOT_REQUESTED",
            CreatedByUserId = Guid.NewGuid(),
            CreatedAt = BaseUtcTime.AddDays(-1),
            UpdatedAt = BaseUtcTime.AddDays(-1),
            RowVersion = [1, 2, 3],
            CompetitionOrganizerJudges = organizerJudges?.ToList() ?? [],
        };
    }

    private static CompetitionUpsertRequest CreateRequest(
        string competitionCode = "comp-002",
        string title = "Updated title",
        string? summary = "Updated summary",
        string? description = "Updated description",
        string? rulesText = "Updated rules",
        string submissionDriveUrl = "https://example.com/updated-submission",
        Guid? bannerId = null,
        IReadOnlyCollection<Guid>? organizerJudgeUserIds = null,
        string participationModeCode = "individual",
        string evaluationModeCode = "like_only",
        string fundingSourceCode = "lab",
        decimal totalBudgetVnd = 1000m,
        decimal organizerWeightPct = 0m,
        decimal likeWeightPct = 100m,
        byte? minTeamMembers = null,
        byte? maxTeamMembers = null,
        int? maxTeams = null,
        DateTime? registrationOpenAt = null,
        DateTime? registrationCloseAt = null,
        DateTime? submissionOpenAt = null,
        DateTime? submissionCloseAt = null,
        DateTime? votingOpenAt = null,
        DateTime? votingCloseAt = null,
        DateTime? expectedResultsPublishedAt = null,
        int? appealReceptionDays = 7)
    {
        var isOrganizerOnly = string.Equals(evaluationModeCode, "organizer_only", StringComparison.OrdinalIgnoreCase);

        return new CompetitionUpsertRequest
        {
            CompetitionCode = competitionCode,
            Title = title,
            Summary = summary,
            Description = description,
            RulesText = rulesText,
            SubmissionDriveUrl = submissionDriveUrl,
            BannerId = bannerId,
            OrganizerJudgeUserIds = organizerJudgeUserIds ?? Array.Empty<Guid>(),
            ParticipationModeCode = participationModeCode,
            EvaluationModeCode = evaluationModeCode,
            FundingSourceCode = fundingSourceCode,
            TotalBudgetVnd = totalBudgetVnd,
            OrganizerWeightPct = organizerWeightPct,
            LikeWeightPct = likeWeightPct,
            MinTeamMembers = minTeamMembers,
            MaxTeamMembers = maxTeamMembers,
            MaxTeams = maxTeams,
            RegistrationOpenAt = registrationOpenAt ?? BaseUtcTime,
            RegistrationCloseAt = registrationCloseAt ?? BaseUtcTime.AddDays(1),
            SubmissionOpenAt = submissionOpenAt ?? BaseUtcTime.AddDays(1),
            SubmissionCloseAt = submissionCloseAt ?? BaseUtcTime.AddDays(2),
            VotingOpenAt = votingOpenAt ?? (isOrganizerOnly ? null : BaseUtcTime.AddDays(4)),
            VotingCloseAt = votingCloseAt ?? (isOrganizerOnly ? null : BaseUtcTime.AddDays(5)),
            ExpectedResultsPublishedAt = expectedResultsPublishedAt ?? BaseUtcTime.AddDays(6),
            AppealReceptionDays = appealReceptionDays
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
            AssignedAt = BaseUtcTime
        };
    }
}
