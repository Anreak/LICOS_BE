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
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Licos_BE_Test.Services;

public class NO_46_CompetitionServiceCreateDraftTests
{
    private static readonly DateTime BaseUtcTime = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task CreateDraftAsync_InvalidRequest_ThrowsBadRequest()
    {
        // Arrange
        var service = CreateService(out var competitionRepositoryMock, out _, out _);
        var currentUserId = Guid.NewGuid();
        var request = CreateRequest(competitionCode: "   ");

        // Act
        Func<Task> act = async () => await service.CreateDraftAsync(currentUserId, request, CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        exception.Which.Message.Should().Be("Mã cuộc thi là bắt buộc.");
        competitionRepositoryMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateDraftAsync_BannerDoesNotExist_ThrowsConflict()
    {
        // Arrange
        var service = CreateService(out var competitionRepositoryMock, out _, out _);
        var currentUserId = Guid.NewGuid();
        var bannerId = Guid.NewGuid();
        var request = CreateRequest(
            bannerId: bannerId,
            evaluationModeCode: "like_only",
            votingOpenAt: BaseUtcTime.AddDays(4),
            votingCloseAt: BaseUtcTime.AddDays(5),
            expectedResultsPublishedAt: BaseUtcTime.AddDays(6));

        competitionRepositoryMock
            .Setup(x => x.GetMediaByIdAsync(bannerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Media?)null);

        // Act
        Func<Task> act = async () => await service.CreateDraftAsync(currentUserId, request, CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        exception.Which.Message.Should().Contain("BANNER_POLICY_VIOLATION");
        competitionRepositoryMock.Verify(x => x.GetMediaByIdAsync(bannerId, It.IsAny<CancellationToken>()), Times.Once);
        competitionRepositoryMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateDraftAsync_OrganizerOnlyCurrentUserInactive_ThrowsBadRequest()
    {
        // Arrange
        var service = CreateService(out var competitionRepositoryMock, out _, out _);
        var currentUserId = Guid.NewGuid();
        var request = CreateRequest(evaluationModeCode: "organizer_only");
        var activeOrganizerIds = new[] { Guid.NewGuid(), Guid.NewGuid() };

        competitionRepositoryMock
            .Setup(x => x.GetActiveOrganizerUserIdsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(activeOrganizerIds);

        // Act
        Func<Task> act = async () => await service.CreateDraftAsync(currentUserId, request, CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        exception.Which.Message.Should().Be("Người tạo cuộc thi phải là người dùng đang hoạt động với vai trò TỔ CHỨC.");
        competitionRepositoryMock.Verify(x => x.GetActiveOrganizerUserIdsAsync(It.IsAny<CancellationToken>()), Times.Once);
        competitionRepositoryMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateDraftAsync_LikeOnlyCreatesDraft_MapsCompetitionAndSkipsOrganizerAssignment()
    {
        // Arrange
        var service = CreateService(out var competitionRepositoryMock, out _, out _);
        var currentUserId = Guid.NewGuid();
        var transactionMock = CreateTransactionMock();
        var request = CreateRequest(
            evaluationModeCode: "like_only",
            votingOpenAt: BaseUtcTime.AddDays(4),
            votingCloseAt: BaseUtcTime.AddDays(5),
            expectedResultsPublishedAt: BaseUtcTime.AddDays(6));
        var refreshAssignments = Array.Empty<CompetitionOrganizerJudge>();

        competitionRepositoryMock
            .Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(transactionMock.Object);
        competitionRepositoryMock
            .Setup(x => x.GetOrganizerJudgeAssignmentsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(refreshAssignments);
        competitionRepositoryMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Competition? addedCompetition = null;
        AuditLog? addedAuditLog = null;

        competitionRepositoryMock
            .Setup(x => x.AddCompetition(It.IsAny<Competition>()))
            .Callback<Competition>(competition =>
            {
                competition.RowVersion = [1];
                addedCompetition = competition;
            });
        competitionRepositoryMock
            .Setup(x => x.AddAuditLog(It.IsAny<AuditLog>()))
            .Callback<AuditLog>(auditLog => addedAuditLog = auditLog);

        // Act
        var result = await service.CreateDraftAsync(currentUserId, request, CancellationToken.None);

        // Assert
        result.CompetitionId.Should().NotBe(Guid.Empty);
        result.CompetitionCode.Should().Be("COMP-002");
        result.Title.Should().Be("Updated title");
        result.StatusCode.Should().Be("DRAFT");
        result.EvaluationModeCode.Should().Be("LIKE_ONLY");
        result.OrganizerJudgeUserIds.Should().BeEmpty();
        result.CreatedByUserId.Should().Be(currentUserId);
        result.UpdatedByUserId.Should().Be(currentUserId);
        result.OrganizerWeightPct.Should().Be(0m);
        result.LikeWeightPct.Should().Be(100m);
        result.VotingOpenAt.Should().Be(BaseUtcTime.AddDays(4));
        result.VotingCloseAt.Should().Be(BaseUtcTime.AddDays(5));

        addedCompetition.Should().NotBeNull();
        addedCompetition!.CompetitionCode.Should().Be("COMP-002");
        addedCompetition.StatusCode.Should().Be("DRAFT");
        addedCompetition.CreatedByUserId.Should().Be(currentUserId);
        addedCompetition.UpdatedByUserId.Should().Be(currentUserId);
        addedAuditLog.Should().NotBeNull();
        addedAuditLog!.ActionCode.Should().Be("COMPETITION_DRAFT_CREATED");
        addedAuditLog.CompetitionId.Should().Be(addedCompetition.CompetitionId);

        competitionRepositoryMock.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        competitionRepositoryMock.Verify(x => x.AddCompetition(It.IsAny<Competition>()), Times.Once);
        competitionRepositoryMock.Verify(x => x.AddAuditLog(It.IsAny<AuditLog>()), Times.Once);
        competitionRepositoryMock.Verify(x => x.GetOrganizerJudgeAssignmentsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        competitionRepositoryMock.Verify(x => x.AddOrganizerJudgeAssignments(It.IsAny<IEnumerable<CompetitionOrganizerJudge>>()), Times.Never);
        competitionRepositoryMock.Verify(x => x.GetActiveOrganizerUserIdsAsync(It.IsAny<CancellationToken>()), Times.Never);
        transactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        transactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateDraftAsync_WeightedCreatesDraft_AddsOrganizerAssignmentAndReturnsMappedResponse()
    {
        // Arrange
        var service = CreateService(out var competitionRepositoryMock, out _, out _);
        var currentUserId = Guid.NewGuid();
        var transactionMock = CreateTransactionMock();
        var request = CreateRequest(
            evaluationModeCode: "weighted",
            organizerWeightPct: 50m,
            likeWeightPct: 50m,
            votingOpenAt: BaseUtcTime.AddDays(4),
            votingCloseAt: BaseUtcTime.AddDays(5),
            expectedResultsPublishedAt: BaseUtcTime.AddDays(6));
        var firstAssignments = Array.Empty<CompetitionOrganizerJudge>();
        var refreshedAssignments = new[]
        {
            new CompetitionOrganizerJudge
            {
                CompetitionOrganizerJudgeId = Guid.NewGuid(),
                CompetitionId = Guid.NewGuid(),
                OrganizerUserId = currentUserId,
                AssignedByUserId = currentUserId,
                AssignedAt = BaseUtcTime
            }
        };
        var activeOrganizerIds = new[] { currentUserId };

        competitionRepositoryMock
            .Setup(x => x.GetActiveOrganizerUserIdsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(activeOrganizerIds);
        competitionRepositoryMock
            .Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(transactionMock.Object);
        competitionRepositoryMock
            .SetupSequence(x => x.GetOrganizerJudgeAssignmentsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(firstAssignments)
            .ReturnsAsync(refreshedAssignments);
        competitionRepositoryMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        CompetitionOrganizerJudge[]? addedAssignments = null;
        Competition? addedCompetition = null;

        competitionRepositoryMock
            .Setup(x => x.AddCompetition(It.IsAny<Competition>()))
            .Callback<Competition>(competition =>
            {
                competition.RowVersion = [1];
                addedCompetition = competition;
            });
        competitionRepositoryMock
            .Setup(x => x.AddOrganizerJudgeAssignments(It.IsAny<IEnumerable<CompetitionOrganizerJudge>>()))
            .Callback<IEnumerable<CompetitionOrganizerJudge>>(assignments => addedAssignments = assignments.ToArray());
        competitionRepositoryMock
            .Setup(x => x.AddAuditLog(It.IsAny<AuditLog>()));

        // Act
        var result = await service.CreateDraftAsync(currentUserId, request, CancellationToken.None);

        // Assert
        result.CompetitionId.Should().Be(addedCompetition!.CompetitionId);
        result.OrganizerJudgeUserIds.Should().Equal(currentUserId);
        result.EvaluationModeCode.Should().Be("WEIGHTED");
        result.StatusCode.Should().Be("DRAFT");

        addedCompetition!.CompetitionOrganizerJudges.Should().ContainSingle();
        addedCompetition.CompetitionOrganizerJudges.Single().OrganizerUserId.Should().Be(currentUserId);
        addedAssignments.Should().NotBeNull();
        addedAssignments!.Should().ContainSingle();
        addedAssignments[0].CompetitionId.Should().Be(addedCompetition.CompetitionId);
        addedAssignments[0].OrganizerUserId.Should().Be(currentUserId);
        addedAssignments[0].AssignedByUserId.Should().Be(currentUserId);

        competitionRepositoryMock.Verify(x => x.GetActiveOrganizerUserIdsAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
        competitionRepositoryMock.Verify(x => x.AddOrganizerJudgeAssignments(It.IsAny<IEnumerable<CompetitionOrganizerJudge>>()), Times.Once);
        competitionRepositoryMock.Verify(x => x.GetOrganizerJudgeAssignmentsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        transactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        transactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateDraftAsync_SaveChangesThrows_RollsBackTransactionAndRethrows()
    {
        // Arrange
        var service = CreateService(out var competitionRepositoryMock, out _, out _);
        var currentUserId = Guid.NewGuid();
        var transactionMock = CreateTransactionMock();
        var request = CreateRequest(
            evaluationModeCode: "like_only",
            votingOpenAt: BaseUtcTime.AddDays(4),
            votingCloseAt: BaseUtcTime.AddDays(5),
            expectedResultsPublishedAt: BaseUtcTime.AddDays(6));

        competitionRepositoryMock
            .Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(transactionMock.Object);
        competitionRepositoryMock
            .Setup(x => x.GetOrganizerJudgeAssignmentsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CompetitionOrganizerJudge>());
        competitionRepositoryMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("save failed"));
        competitionRepositoryMock
            .Setup(x => x.AddCompetition(It.IsAny<Competition>()))
            .Callback<Competition>(competition => competition.RowVersion = [1]);
        competitionRepositoryMock
            .Setup(x => x.AddAuditLog(It.IsAny<AuditLog>()));

        // Act
        Func<Task> act = async () => await service.CreateDraftAsync(currentUserId, request, CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<InvalidOperationException>();
        exception.Which.Message.Should().Be("save failed");
        transactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        transactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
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

    private static Mock<IDbContextTransaction> CreateTransactionMock()
    {
        var transactionMock = new Mock<IDbContextTransaction>();
        transactionMock.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        transactionMock.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        return transactionMock;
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
        return new CompetitionUpsertRequest
        {
            CompetitionCode = competitionCode,
            Title = title,
            Summary = summary,
            Description = description,
            RulesText = rulesText,
            SubmissionDriveUrl = submissionDriveUrl,
            BannerId = bannerId,
            OrganizerJudgeUserIds = organizerJudgeUserIds ?? [],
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
            VotingOpenAt = votingOpenAt,
            VotingCloseAt = votingCloseAt,
            ExpectedResultsPublishedAt = expectedResultsPublishedAt ?? BaseUtcTime.AddDays(6),
            AppealReceptionDays = appealReceptionDays,
        };
    }
}
