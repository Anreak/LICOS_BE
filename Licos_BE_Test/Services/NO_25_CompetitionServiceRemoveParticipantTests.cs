using FluentAssertions;
using licos_be.Constants;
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

namespace Licos_BE_Test;

public class NO_25_CompetitionServiceRemoveParticipantTests
{
    [Fact]
    public async Task RemoveParticipantAsync_InvalidRemovalType_ThrowsBadRequest()
    {
        // Arrange
        var repositoryMock = new Mock<ICompetitionRepository>();
        var notificationServiceMock = new Mock<INotificationService>();
        var participantRepositoryMock = new Mock<IParticipantRepository>();
        var loggerMock = new Mock<ILogger<CompetitionService>>();
        var teamServiceMock = new Mock<ITeamService>();
        var mediaServiceMock = new Mock<IMediaService>();
        var service = new CompetitionService(
            repositoryMock.Object,
            participantRepositoryMock.Object,
            notificationServiceMock.Object,
            loggerMock.Object,
            teamServiceMock.Object,
            mediaServiceMock.Object);

        var request = new CompetitionParticipantRemoveRequest
        {
            RemovalTypeCode = "INVALID",
            Reason = "Valid reason"
        };

        // Act
        Func<Task> act = async () => await service.RemoveParticipantAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            request,
            CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
    }

    [Fact]
    public async Task RemoveParticipantAsync_ReasonIsWhitespace_ThrowsBadRequest()
    {
        // Arrange
        var service = CreateService(out _, out _, out _);

        var request = new CompetitionParticipantRemoveRequest
        {
            RemovalTypeCode = "WITHDRAWN",
            Reason = "   "
        };

        // Act
        Func<Task> act = async () => await service.RemoveParticipantAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            request,
            CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        exception.Which.Message.Should().Be("Lý do là bắt buộc.");
    }

    [Fact]
    public async Task RemoveParticipantAsync_ReasonExceedsMaxLength_ThrowsBadRequest()
    {
        // Arrange
        var service = CreateService(out _, out _, out _);

        var request = new CompetitionParticipantRemoveRequest
        {
            RemovalTypeCode = "WITHDRAWN",
            Reason = new string('a', 1001)
        };

        // Act
        Func<Task> act = async () => await service.RemoveParticipantAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            request,
            CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        exception.Which.Message.Should().Be("Lý do không được vượt quá 1000 ký tự.");
    }

    [Fact]
    public async Task RemoveParticipantAsync_CompetitionNotFound_ThrowsNotFound()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var repositoryMock = new Mock<ICompetitionRepository>();
        var service = CreateService(repositoryMock, out _, out _);

        repositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Competition?)null);

        var request = new CompetitionParticipantRemoveRequest
        {
            RemovalTypeCode = "WITHDRAWN",
            Reason = "Valid reason"
        };

        // Act
        Func<Task> act = async () => await service.RemoveParticipantAsync(
            competitionId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            request,
            CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status404NotFound);
    }

    [Theory]
    [InlineData("CLOSED")]
    [InlineData("CANCELLED")]
    public async Task RemoveParticipantAsync_CompetitionClosedOrCancelled_ThrowsConflict(string competitionStatus)
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var repositoryMock = new Mock<ICompetitionRepository>();
        var service = CreateService(repositoryMock, out _, out _);

        repositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCompetition(statusCode: competitionStatus));

        var request = new CompetitionParticipantRemoveRequest
        {
            RemovalTypeCode = "WITHDRAWN",
            Reason = "Valid reason"
        };

        // Act
        Func<Task> act = async () => await service.RemoveParticipantAsync(
            competitionId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            request,
            CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task RemoveParticipantAsync_ParticipantNotFound_ThrowsNotFound()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var participantId = Guid.NewGuid();
        var repositoryMock = new Mock<ICompetitionRepository>();
        var service = CreateService(repositoryMock, out _, out _);

        repositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCompetition());

        repositoryMock
            .Setup(x => x.GetParticipantByIdAsync(competitionId, participantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompetitionParticipant?)null);

        var request = new CompetitionParticipantRemoveRequest
        {
            RemovalTypeCode = "WITHDRAWN",
            Reason = "Valid reason"
        };

        // Act
        Func<Task> act = async () => await service.RemoveParticipantAsync(
            competitionId,
            participantId,
            Guid.NewGuid(),
            request,
            CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        exception.Which.Message.Should().Be("Không tìm thấy người tham gia.");
    }

    [Fact]
    public async Task RemoveParticipantAsync_ParticipantAlreadyNotRegistered_ThrowsConflict()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var participantId = Guid.NewGuid();
        var user = CreateUser(Guid.NewGuid(), "user@example.com", "User Name");
        var participant = CreateParticipant(participantId, competitionId, user.UserId, "WITHDRAWN", user);

        var repositoryMock = new Mock<ICompetitionRepository>();
        var service = CreateService(repositoryMock, out _, out _);

        repositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCompetition());

        repositoryMock
            .Setup(x => x.GetParticipantByIdAsync(competitionId, participantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(participant);

        var request = new CompetitionParticipantRemoveRequest
        {
            RemovalTypeCode = "DISQUALIFIED",
            Reason = "Valid reason"
        };

        // Act
        Func<Task> act = async () => await service.RemoveParticipantAsync(
            competitionId,
            participantId,
            Guid.NewGuid(),
            request,
            CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        exception.Which.Message.Should().Be("Người tham gia đã rút lui hoặc đã bị loại.");
    }

    [Fact]
    public async Task RemoveParticipantAsync_MultipleActiveMemberships_ThrowsConflictAndRollsBack()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var participantId = Guid.NewGuid();
        var user = CreateUser(Guid.NewGuid(), "user@example.com", "User Name");
        var participant = CreateParticipant(participantId, competitionId, user.UserId, "REGISTERED", user);
        var transactionMock = CreateTransactionMock();

        var repositoryMock = new Mock<ICompetitionRepository>();
        var service = CreateService(repositoryMock, out _, out _);

        repositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCompetition());
        repositoryMock
            .Setup(x => x.GetParticipantByIdAsync(competitionId, participantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(participant);
        repositoryMock
            .Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(transactionMock.Object);
        repositoryMock
            .Setup(x => x.GetActiveTeamMembersByUserAsync(competitionId, user.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TeamMember>
            {
                CreateTeamMember(Guid.NewGuid(), user.UserId, false, "Team A", competitionId),
                CreateTeamMember(Guid.NewGuid(), user.UserId, false, "Team B", competitionId)
            });

        var request = new CompetitionParticipantRemoveRequest
        {
            RemovalTypeCode = "WITHDRAWN",
            Reason = "Valid reason"
        };

        // Act
        Func<Task> act = async () => await service.RemoveParticipantAsync(
            competitionId,
            participantId,
            Guid.NewGuid(),
            request,
            CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        transactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
        transactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RemoveParticipantAsync_ActiveLeaderWithoutReplacement_ThrowsConflictAndRollsBack()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var participantId = Guid.NewGuid();
        var user = CreateUser(Guid.NewGuid(), "leader@example.com", "Team Leader");
        var participant = CreateParticipant(participantId, competitionId, user.UserId, "REGISTERED", user);
        var membership = CreateTeamMember(teamId, user.UserId, true, "Alpha Team", competitionId);
        var transactionMock = CreateTransactionMock();

        var repositoryMock = new Mock<ICompetitionRepository>();
        var service = CreateService(repositoryMock, out _, out _);

        repositoryMock.Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>())).ReturnsAsync(CreateCompetition(statusCode: "REGISTRATION_OPEN", participationModeCode: "TEAM", minTeamMembers: 2));
        repositoryMock.Setup(x => x.GetParticipantByIdAsync(competitionId, participantId, It.IsAny<CancellationToken>())).ReturnsAsync(participant);
        repositoryMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).ReturnsAsync(transactionMock.Object);
        repositoryMock.Setup(x => x.GetActiveTeamMembersByUserAsync(competitionId, user.UserId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<TeamMember> { membership });

        var request = new CompetitionParticipantRemoveRequest
        {
            RemovalTypeCode = "DISQUALIFIED",
            Reason = "Rules violation",
            ReplacementCaptainUserId = null
        };

        // Act
        Func<Task> act = async () => await service.RemoveParticipantAsync(
            competitionId,
            participantId,
            Guid.NewGuid(),
            request,
            CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        transactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RemoveParticipantAsync_ReplacementCaptainIsSameUser_ThrowsBadRequestAndRollsBack()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var participantId = Guid.NewGuid();
        var user = CreateUser(Guid.NewGuid(), "leader@example.com", "Team Leader");
        var participant = CreateParticipant(participantId, competitionId, user.UserId, "REGISTERED", user);
        var membership = CreateTeamMember(teamId, user.UserId, true, "Alpha Team", competitionId);
        var transactionMock = CreateTransactionMock();

        var repositoryMock = new Mock<ICompetitionRepository>();
        var service = CreateService(repositoryMock, out _, out _);

        repositoryMock.Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>())).ReturnsAsync(CreateCompetition(statusCode: "REGISTRATION_OPEN", participationModeCode: "TEAM", minTeamMembers: 2));
        repositoryMock.Setup(x => x.GetParticipantByIdAsync(competitionId, participantId, It.IsAny<CancellationToken>())).ReturnsAsync(participant);
        repositoryMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).ReturnsAsync(transactionMock.Object);
        repositoryMock.Setup(x => x.GetActiveTeamMembersByUserAsync(competitionId, user.UserId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<TeamMember> { membership });

        var request = new CompetitionParticipantRemoveRequest
        {
            RemovalTypeCode = "DISQUALIFIED",
            Reason = "Rules violation",
            ReplacementCaptainUserId = user.UserId
        };

        // Act
        Func<Task> act = async () => await service.RemoveParticipantAsync(
            competitionId,
            participantId,
            Guid.NewGuid(),
            request,
            CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        transactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RemoveParticipantAsync_ReplacementMemberInvalid_ThrowsConflictAndRollsBack()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var participantId = Guid.NewGuid();
        var replacementCaptainUserId = Guid.NewGuid();
        var user = CreateUser(Guid.NewGuid(), "leader@example.com", "Team Leader");
        var participant = CreateParticipant(participantId, competitionId, user.UserId, "REGISTERED", user);
        var membership = CreateTeamMember(teamId, user.UserId, true, "Alpha Team", competitionId);
        var transactionMock = CreateTransactionMock();

        var repositoryMock = new Mock<ICompetitionRepository>();
        var service = CreateService(repositoryMock, out _, out _);

        repositoryMock.Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>())).ReturnsAsync(CreateCompetition(statusCode: "REGISTRATION_OPEN", participationModeCode: "TEAM", minTeamMembers: 2));
        repositoryMock.Setup(x => x.GetParticipantByIdAsync(competitionId, participantId, It.IsAny<CancellationToken>())).ReturnsAsync(participant);
        repositoryMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).ReturnsAsync(transactionMock.Object);
        repositoryMock.Setup(x => x.GetActiveTeamMembersByUserAsync(competitionId, user.UserId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<TeamMember> { membership });
        repositoryMock.Setup(x => x.GetTeamMemberAsync(teamId, replacementCaptainUserId, It.IsAny<CancellationToken>())).ReturnsAsync((TeamMember?)null);

        var request = new CompetitionParticipantRemoveRequest
        {
            RemovalTypeCode = "DISQUALIFIED",
            Reason = "Rules violation",
            ReplacementCaptainUserId = replacementCaptainUserId
        };

        // Act
        Func<Task> act = async () => await service.RemoveParticipantAsync(
            competitionId,
            participantId,
            Guid.NewGuid(),
            request,
            CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        transactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RemoveParticipantAsync_ReplacementParticipantNotRegistered_ThrowsConflictAndRollsBack()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var participantId = Guid.NewGuid();
        var replacementCaptainUserId = Guid.NewGuid();
        var user = CreateUser(Guid.NewGuid(), "leader@example.com", "Team Leader");
        var replacementUser = CreateUser(replacementCaptainUserId, "newcaptain@example.com", "New Captain");
        var participant = CreateParticipant(participantId, competitionId, user.UserId, "REGISTERED", user);
        var replacementMember = CreateTeamMember(teamId, replacementCaptainUserId, false, "Alpha Team", competitionId);
        var membership = CreateTeamMember(teamId, user.UserId, true, "Alpha Team", competitionId);
        var replacementParticipant = CreateParticipant(Guid.NewGuid(), competitionId, replacementCaptainUserId, "WITHDRAWN", replacementUser);
        var transactionMock = CreateTransactionMock();

        var repositoryMock = new Mock<ICompetitionRepository>();
        var service = CreateService(repositoryMock, out _, out _);

        repositoryMock.Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>())).ReturnsAsync(CreateCompetition(statusCode: "REGISTRATION_OPEN", participationModeCode: "TEAM", minTeamMembers: 2));
        repositoryMock.Setup(x => x.GetParticipantByIdAsync(competitionId, participantId, It.IsAny<CancellationToken>())).ReturnsAsync(participant);
        repositoryMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).ReturnsAsync(transactionMock.Object);
        repositoryMock.Setup(x => x.GetActiveTeamMembersByUserAsync(competitionId, user.UserId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<TeamMember> { membership });
        repositoryMock.Setup(x => x.GetTeamMemberAsync(teamId, replacementCaptainUserId, It.IsAny<CancellationToken>())).ReturnsAsync(replacementMember);
        repositoryMock.Setup(x => x.GetParticipantAsync(competitionId, replacementCaptainUserId, It.IsAny<CancellationToken>())).ReturnsAsync(replacementParticipant);

        var request = new CompetitionParticipantRemoveRequest
        {
            RemovalTypeCode = "DISQUALIFIED",
            Reason = "Rules violation",
            ReplacementCaptainUserId = replacementCaptainUserId
        };

        // Act
        Func<Task> act = async () => await service.RemoveParticipantAsync(
            competitionId,
            participantId,
            Guid.NewGuid(),
            request,
            CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        transactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RemoveParticipantAsync_IndividualModeWithdrawnWithSubmission_UpdatesSubmissionAndReturnsResponse()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var participantId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();

        var user = CreateUser(Guid.NewGuid(), "participant@example.com", "   ");
        var participant = CreateParticipant(participantId, competitionId, user.UserId, "REGISTERED", user);
        var competition = CreateCompetition(statusCode: "REGISTRATION_OPEN", participationModeCode: "INDIVIDUAL");
        var participantSubmission = CreateSubmission(competitionId, participantId, null, "IN_REVIEW");

        var transactionMock = CreateTransactionMock();
        var repositoryMock = new Mock<ICompetitionRepository>();
        var notificationServiceMock = new Mock<INotificationService>();
        var loggerMock = new Mock<ILogger<CompetitionService>>();
        var service = CreateService(repositoryMock, notificationServiceMock, loggerMock);

        repositoryMock.Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>())).ReturnsAsync(competition);
        repositoryMock.Setup(x => x.GetParticipantByIdAsync(competitionId, participantId, It.IsAny<CancellationToken>())).ReturnsAsync(participant);
        repositoryMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).ReturnsAsync(transactionMock.Object);
        repositoryMock.Setup(x => x.GetActiveTeamMembersByUserAsync(competitionId, user.UserId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<TeamMember>());
        repositoryMock.Setup(x => x.GetParticipantSubmissionAsync(competitionId, participantId, It.IsAny<CancellationToken>())).ReturnsAsync(participantSubmission);
        repositoryMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        notificationServiceMock
            .Setup(x => x.NotifyAsync(user.UserId, NotificationTypes.ParticipantRemoved, It.IsAny<Dictionary<string, string>>(), true))
            .Returns(Task.CompletedTask);

        var request = new CompetitionParticipantRemoveRequest
        {
            RemovalTypeCode = "withdrawn",
            Reason = "  Participant requested withdrawal  "
        };

        // Act
        var result = await service.RemoveParticipantAsync(
            competitionId,
            participantId,
            currentUserId,
            request,
            CancellationToken.None);

        // Assert
        result.PreviousParticipantStatusCode.Should().Be("REGISTERED");
        result.NewParticipantStatusCode.Should().Be("WITHDRAWN");
        result.TeamMemberDeactivated.Should().BeFalse();
        result.CaptainReassigned.Should().BeFalse();
        result.Participant.DisplayName.Should().Be(user.Email);
        result.Participant.RegistrationStatusCode.Should().Be("WITHDRAWN");

        participant.Notes.Should().Be("Participant requested withdrawal");
        participant.WithdrawnAt.Should().NotBeNull();
        participant.DisqualifiedAt.Should().BeNull();

        participantSubmission.StatusCode.Should().Be("WITHDRAWN");
        participantSubmission.WithdrawnAt.Should().NotBeNull();
        participantSubmission.DisqualifiedReason.Should().BeNull();
        participantSubmission.UpdatedByUserId.Should().Be(currentUserId);

        repositoryMock.Verify(x => x.AddAuditLog(It.IsAny<AuditLog>()), Times.Once);
        repositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        transactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        transactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RemoveParticipantAsync_TeamLeaderWithValidReplacement_DoesNotChangeTeamSubmissionAndReturnsResponse()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var participantId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var replacementCaptainUserId = Guid.NewGuid();

        var leaderUser = CreateUser(Guid.NewGuid(), "leader@example.com", "Leader Name");
        var replacementUser = CreateUser(replacementCaptainUserId, "replacement@example.com", "Replacement Name");

        var participant = CreateParticipant(participantId, competitionId, leaderUser.UserId, "REGISTERED", leaderUser);
        var replacementParticipant = CreateParticipant(Guid.NewGuid(), competitionId, replacementCaptainUserId, "REGISTERED", replacementUser);

        var competition = CreateCompetition(
            statusCode: "REGISTRATION_OPEN",
            participationModeCode: "TEAM",
            minTeamMembers: 2);

        var leaderMembership = CreateTeamMember(teamId, leaderUser.UserId, true, "Alpha Team", competitionId);
        var replacementMembership = CreateTeamMember(teamId, replacementCaptainUserId, false, "Alpha Team", competitionId);
        var teamSubmission = CreateSubmission(competitionId, null, teamId, "SUBMITTED");

        var transactionMock = CreateTransactionMock();
        var repositoryMock = new Mock<ICompetitionRepository>();
        var notificationServiceMock = new Mock<INotificationService>();
        var loggerMock = new Mock<ILogger<CompetitionService>>();
        var service = CreateService(repositoryMock, notificationServiceMock, loggerMock);

        repositoryMock.Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>())).ReturnsAsync(competition);
        repositoryMock.Setup(x => x.GetParticipantByIdAsync(competitionId, participantId, It.IsAny<CancellationToken>())).ReturnsAsync(participant);
        repositoryMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).ReturnsAsync(transactionMock.Object);
        repositoryMock.Setup(x => x.GetActiveTeamMembersByUserAsync(competitionId, leaderUser.UserId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<TeamMember> { leaderMembership });
        repositoryMock.Setup(x => x.GetTeamMemberAsync(teamId, replacementCaptainUserId, It.IsAny<CancellationToken>())).ReturnsAsync(replacementMembership);
        repositoryMock.Setup(x => x.GetParticipantAsync(competitionId, replacementCaptainUserId, It.IsAny<CancellationToken>())).ReturnsAsync(replacementParticipant);
        repositoryMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        notificationServiceMock
            .Setup(x => x.NotifyAsync(leaderUser.UserId, NotificationTypes.ParticipantRemoved, It.IsAny<Dictionary<string, string>>(), true))
            .Returns(Task.CompletedTask);

        var request = new CompetitionParticipantRemoveRequest
        {
            RemovalTypeCode = "disqualified",
            Reason = "Violation of competition rules",
            ReplacementCaptainUserId = replacementCaptainUserId
        };

        // Act
        var result = await service.RemoveParticipantAsync(
            competitionId,
            participantId,
            currentUserId,
            request,
            CancellationToken.None);

        // Assert
        leaderMembership.State.Should().BeFalse();
        leaderMembership.IsLeader.Should().BeFalse();
        replacementMembership.IsLeader.Should().BeTrue();

        participant.RegistrationStatusCode.Should().Be("DISQUALIFIED");
        participant.WithdrawnAt.Should().BeNull();
        participant.DisqualifiedAt.Should().NotBeNull();

        teamSubmission.StatusCode.Should().Be("SUBMITTED");
        teamSubmission.UpdatedByUserId.Should().NotBe(currentUserId);
        teamSubmission.DisqualifiedReason.Should().BeNull();

        result.TeamMemberDeactivated.Should().BeTrue();
        result.CaptainReassigned.Should().BeTrue();
        result.TeamId.Should().Be(teamId);
        result.TeamName.Should().Be("Alpha Team");
        result.Participant.DisplayName.Should().Be("Leader Name");

        transactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        transactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RemoveParticipantAsync_NotificationFails_StillReturnsResponse()
    {
        // Arrange
        var competitionId = Guid.NewGuid();
        var participantId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();

        var user = CreateUser(Guid.NewGuid(), "participant@example.com", "Participant Name");
        var participant = CreateParticipant(participantId, competitionId, user.UserId, "REGISTERED", user);
        var competition = CreateCompetition(statusCode: "REGISTRATION_OPEN", participationModeCode: "INDIVIDUAL");

        var transactionMock = CreateTransactionMock();
        var repositoryMock = new Mock<ICompetitionRepository>();
        var notificationServiceMock = new Mock<INotificationService>();
        var loggerMock = new Mock<ILogger<CompetitionService>>();
        var service = CreateService(repositoryMock, notificationServiceMock, loggerMock);

        repositoryMock.Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>())).ReturnsAsync(competition);
        repositoryMock.Setup(x => x.GetParticipantByIdAsync(competitionId, participantId, It.IsAny<CancellationToken>())).ReturnsAsync(participant);
        repositoryMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).ReturnsAsync(transactionMock.Object);
        repositoryMock.Setup(x => x.GetActiveTeamMembersByUserAsync(competitionId, user.UserId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<TeamMember>());
        repositoryMock.Setup(x => x.GetParticipantSubmissionAsync(competitionId, participantId, It.IsAny<CancellationToken>())).ReturnsAsync((Submission?)null);
        repositoryMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        notificationServiceMock
            .Setup(x => x.NotifyAsync(user.UserId, NotificationTypes.ParticipantRemoved, It.IsAny<Dictionary<string, string>>(), true))
            .ThrowsAsync(new InvalidOperationException("Notification failed"));

        var request = new CompetitionParticipantRemoveRequest
        {
            RemovalTypeCode = "WITHDRAWN",
            Reason = "No longer participating"
        };

        // Act
        var result = await service.RemoveParticipantAsync(
            competitionId,
            participantId,
            currentUserId,
            request,
            CancellationToken.None);

        // Assert
        result.NewParticipantStatusCode.Should().Be("WITHDRAWN");
        loggerMock.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    private static CompetitionService CreateService(
        out Mock<ICompetitionRepository> repositoryMock,
        out Mock<INotificationService> notificationServiceMock,
        out Mock<ILogger<CompetitionService>> loggerMock)
    {
        repositoryMock = new Mock<ICompetitionRepository>();
        notificationServiceMock = new Mock<INotificationService>();
        loggerMock = new Mock<ILogger<CompetitionService>>();
        var participantRepositoryMock = new Mock<IParticipantRepository>();
        var teamServiceMock = new Mock<ITeamService>();
        var mediaServiceMock = new Mock<IMediaService>();

        return new CompetitionService(
            repositoryMock.Object,
            participantRepositoryMock.Object,
            notificationServiceMock.Object,
            loggerMock.Object,
            teamServiceMock.Object,
            mediaServiceMock.Object);
    }

    private static CompetitionService CreateService(
        Mock<ICompetitionRepository> repositoryMock,
        out Mock<INotificationService> notificationServiceMock,
        out Mock<ILogger<CompetitionService>> loggerMock)
    {
        notificationServiceMock = new Mock<INotificationService>();
        loggerMock = new Mock<ILogger<CompetitionService>>();
        var participantRepositoryMock = new Mock<IParticipantRepository>();
        var teamServiceMock = new Mock<ITeamService>();
        var mediaServiceMock = new Mock<IMediaService>();

        return new CompetitionService(
            repositoryMock.Object,
            participantRepositoryMock.Object,
            notificationServiceMock.Object,
            loggerMock.Object,
            teamServiceMock.Object,
            mediaServiceMock.Object);
    }

    private static CompetitionService CreateService(
        Mock<ICompetitionRepository> repositoryMock,
        Mock<INotificationService> notificationServiceMock,
        Mock<ILogger<CompetitionService>> loggerMock)
    {
        var participantRepositoryMock = new Mock<IParticipantRepository>();
        var teamServiceMock = new Mock<ITeamService>();
        var mediaServiceMock = new Mock<IMediaService>();
        return new CompetitionService(
            repositoryMock.Object,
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
        transactionMock.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

        return transactionMock;
    }

    private static Competition CreateCompetition(
        string statusCode = "REGISTRATION_OPEN",
        string participationModeCode = "INDIVIDUAL",
        byte? minTeamMembers = null)
    {
        var now = DateTime.UtcNow;

        return new Competition
        {
            CompetitionId = Guid.NewGuid(),
            CompetitionCode = "COMP-001",
            Title = "My Competition",
            SubmissionDriveUrl = "https://example.com/drive",
            StatusCode = statusCode,
            ParticipationModeCode = participationModeCode,
            EvaluationModeCode = "WEIGHTED",
            FundingSourceCode = "LAB",
            MentorReviewStatusCode = "APPROVED",
            MinTeamMembers = minTeamMembers,
            TotalBudgetVnd = 0,
            OrganizerWeightPct = 0,
            LikeWeightPct = 0,
            RegistrationOpenAt = now,
            RegistrationCloseAt = now.AddDays(1),
            SubmissionOpenAt = now,
            SubmissionCloseAt = now.AddDays(2),
            ExpectedResultsPublishedAt = now.AddDays(3),
            CreatedByUserId = Guid.NewGuid(),
            CreatedAt = now,
            UpdatedAt = now,
            RowVersion = new byte[8]
        };
    }

    private static User CreateUser(Guid userId, string email, string? fullName)
    {
        return new User
        {
            UserId = userId,
            Email = email,
            FullName = fullName,
            Status = "ACTIVE",
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };
    }

    private static CompetitionParticipant CreateParticipant(
        Guid participantId,
        Guid competitionId,
        Guid userId,
        string statusCode,
        User user)
    {
        return new CompetitionParticipant
        {
            ParticipantId = participantId,
            CompetitionId = competitionId,
            UserId = userId,
            RegistrationStatusCode = statusCode,
            RegisteredAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8],
            User = user
        };
    }

    private static TeamMember CreateTeamMember(
        Guid teamId,
        Guid userId,
        bool isLeader,
        string teamName,
        Guid competitionId,
        bool isActive = true,
        byte teamStatus = TeamStatusCode.Participating)
    {
        return new TeamMember
        {
            TeamId = teamId,
            UserId = userId,
            State = isActive,
            IsLeader = isLeader,
            JoinedAt = DateTime.UtcNow,
            Team = new Team
            {
                TeamId = teamId,
                CompetitionId = competitionId,
                TeamName = teamName,
                Status = teamStatus,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                RowVersion = new byte[8]
            },
            User = CreateUser(userId, $"{userId}@example.com", "Team User")
        };
    }

    private static Submission CreateSubmission(
        Guid competitionId,
        Guid? participantId,
        Guid? teamId,
        string statusCode)
    {
        return new Submission
        {
            SubmissionId = Guid.NewGuid(),
            CompetitionId = competitionId,
            ParticipantId = participantId,
            TeamId = teamId,
            OwnerTypeCode = participantId.HasValue ? "PARTICIPANT" : "TEAM",
            Title = "Submission",
            StatusCode = statusCode,
            LastVersionNumber = 1,
            CreatedByUserId = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            RowVersion = new byte[8],
            Competition = CreateCompetition()
        };
    }
}
