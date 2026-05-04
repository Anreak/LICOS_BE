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

public class NO_54_CompetitionServiceTeamActionTests
{
    private const string ActionSuspend = "SUSPEND_TEAM";
    private const string ActionRemove = "REMOVE_TEAM";

    [Theory]
    [InlineData(ActionSuspend)]
    [InlineData(ActionRemove)]
    public async Task TeamActionAsync_MissingReason_ThrowsBadRequest(string action)
    {
        var service = CreateService(out _, out _, out _);

        Func<Task> act = async () => await InvokeActionAsync(
            service,
            action,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            new CompetitionTeamActionRequest { Reason = "   " });

        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();

        exception.Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
    }

    [Theory]
    [InlineData(ActionSuspend)]
    [InlineData(ActionRemove)]
    public async Task TeamActionAsync_CompetitionNotFound_ThrowsNotFound(string action)
    {
        var competitionId = Guid.NewGuid();
        var repositoryMock = new Mock<ICompetitionRepository>();
        var service = CreateService(repositoryMock, out _, out _);

        repositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Competition?)null);

        Func<Task> act = async () => await InvokeActionAsync(
            service,
            action,
            competitionId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            new CompetitionTeamActionRequest { Reason = "Valid reason" });

        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();

        exception.Which.StatusCode.Should().Be(StatusCodes.Status404NotFound);
    }

    [Theory]
    [InlineData(ActionSuspend)]
    [InlineData(ActionRemove)]
    public async Task TeamActionAsync_CompetitionTerminal_ThrowsConflict(string action)
    {
        var competitionId = Guid.NewGuid();
        var repositoryMock = new Mock<ICompetitionRepository>();
        var service = CreateService(repositoryMock, out _, out _);

        repositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCompetition(statusCode: "CANCELLED", participationModeCode: "TEAM"));

        Func<Task> act = async () => await InvokeActionAsync(
            service,
            action,
            competitionId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            new CompetitionTeamActionRequest { Reason = "Valid reason" });

        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();

        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
    }

    [Theory]
    [InlineData(ActionSuspend)]
    [InlineData(ActionRemove)]
    public async Task TeamActionAsync_NonTeamCompetition_ThrowsConflict(string action)
    {
        var competitionId = Guid.NewGuid();
        var repositoryMock = new Mock<ICompetitionRepository>();
        var service = CreateService(repositoryMock, out _, out _);

        repositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCompetition(statusCode: "REGISTRATION_OPEN", participationModeCode: "INDIVIDUAL"));

        Func<Task> act = async () => await InvokeActionAsync(
            service,
            action,
            competitionId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            new CompetitionTeamActionRequest { Reason = "Valid reason" });

        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();

        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
    }

    [Theory]
    [InlineData(ActionSuspend)]
    [InlineData(ActionRemove)]
    public async Task TeamActionAsync_TeamNotFound_ThrowsNotFound(string action)
    {
        var competitionId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var repositoryMock = new Mock<ICompetitionRepository>();
        var service = CreateService(repositoryMock, out _, out _);

        repositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCompetition(statusCode: "REGISTRATION_OPEN", participationModeCode: "TEAM"));
        repositoryMock
            .Setup(x => x.GetTeamByIdAsync(competitionId, teamId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Team?)null);

        Func<Task> act = async () => await InvokeActionAsync(
            service,
            action,
            competitionId,
            teamId,
            Guid.NewGuid(),
            new CompetitionTeamActionRequest { Reason = "Valid reason" });

        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();

        exception.Which.StatusCode.Should().Be(StatusCodes.Status404NotFound);
    }

    [Theory]
    [InlineData(ActionSuspend)]
    [InlineData(ActionRemove)]
    public async Task TeamActionAsync_TeamDeleted_ThrowsConflict(string action)
    {
        var competitionId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var repositoryMock = new Mock<ICompetitionRepository>();
        var service = CreateService(repositoryMock, out _, out _);

        repositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCompetition(statusCode: "REGISTRATION_OPEN", participationModeCode: "TEAM"));
        repositoryMock
            .Setup(x => x.GetTeamByIdAsync(competitionId, teamId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateTeam(competitionId, teamId, TeamStatusCode.Deleted));

        Func<Task> act = async () => await InvokeActionAsync(
            service,
            action,
            competitionId,
            teamId,
            Guid.NewGuid(),
            new CompetitionTeamActionRequest { Reason = "Valid reason" });

        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();

        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
    }

    [Theory]
    [InlineData(ActionSuspend)]
    [InlineData(ActionRemove)]
    public async Task TeamActionAsync_NoActiveMembers_ThrowsConflict(string action)
    {
        var competitionId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var repositoryMock = new Mock<ICompetitionRepository>();
        var service = CreateService(repositoryMock, out _, out _);

        repositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCompetition(statusCode: "REGISTRATION_OPEN", participationModeCode: "TEAM"));
        repositoryMock
            .Setup(x => x.GetTeamByIdAsync(competitionId, teamId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateTeam(competitionId, teamId, TeamStatusCode.Participating));
        repositoryMock
            .Setup(x => x.GetActiveTeamMembersAsync(teamId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TeamMember>());

        Func<Task> act = async () => await InvokeActionAsync(
            service,
            action,
            competitionId,
            teamId,
            Guid.NewGuid(),
            new CompetitionTeamActionRequest { Reason = "Valid reason" });

        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();

        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
    }

    [Theory]
    [InlineData(ActionSuspend)]
    [InlineData(ActionRemove)]
    public async Task TeamActionAsync_NoActiveParticipants_ThrowsConflict(string action)
    {
        var competitionId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var repositoryMock = new Mock<ICompetitionRepository>();
        var service = CreateService(repositoryMock, out _, out _);

        repositoryMock
            .Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCompetition(statusCode: "REGISTRATION_OPEN", participationModeCode: "TEAM"));
        repositoryMock
            .Setup(x => x.GetTeamByIdAsync(competitionId, teamId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateTeam(competitionId, teamId, TeamStatusCode.Participating));
        repositoryMock
            .Setup(x => x.GetActiveTeamMembersAsync(teamId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TeamMember> { CreateTeamMember(teamId, userId, true) });
        repositoryMock
            .Setup(x => x.GetParticipantsByUserIdsAsync(competitionId, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CompetitionParticipant>
            {
                CreateParticipant(competitionId, userId, "WITHDRAWN")
            });

        Func<Task> act = async () => await InvokeActionAsync(
            service,
            action,
            competitionId,
            teamId,
            Guid.NewGuid(),
            new CompetitionTeamActionRequest { Reason = "Valid reason" });

        var exception = await act.Should().ThrowAsync<CompetitionServiceException>();

        exception.Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task SuspendTeamAsync_ValidRequest_UpdatesEntitiesAndReturnsResponse()
    {
        var competitionId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var actorUserId = Guid.NewGuid();

        var competition = CreateCompetition(statusCode: "JUDGING", participationModeCode: "TEAM");
        var team = CreateTeam(competitionId, teamId, TeamStatusCode.Participating);
        var activeMembers = new List<TeamMember>
        {
            CreateTeamMember(teamId, Guid.NewGuid(), true),
            CreateTeamMember(teamId, Guid.NewGuid(), false)
        };
        var activeParticipants = activeMembers
            .Select(x => CreateParticipant(competitionId, x.UserId, "REGISTERED"))
            .ToList();
        var teamSubmission = CreateTeamSubmission(competitionId, teamId, "SUBMITTED");

        var transactionMock = CreateTransactionMock();
        var repositoryMock = new Mock<ICompetitionRepository>();
        var notificationServiceMock = new Mock<INotificationService>();
        var loggerMock = new Mock<ILogger<CompetitionService>>();
        var service = CreateService(repositoryMock, notificationServiceMock, loggerMock);

        repositoryMock.Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>())).ReturnsAsync(competition);
        repositoryMock.Setup(x => x.GetTeamByIdAsync(competitionId, teamId, It.IsAny<CancellationToken>())).ReturnsAsync(team);
        repositoryMock.Setup(x => x.GetActiveTeamMembersAsync(teamId, It.IsAny<CancellationToken>())).ReturnsAsync(activeMembers);
        repositoryMock.Setup(x => x.GetParticipantsByUserIdsAsync(competitionId, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(activeParticipants);
        repositoryMock.Setup(x => x.GetTeamSubmissionAsync(competitionId, teamId, It.IsAny<CancellationToken>())).ReturnsAsync(teamSubmission);
        repositoryMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).ReturnsAsync(transactionMock.Object);
        repositoryMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        notificationServiceMock
            .Setup(x => x.NotifyBulkAsync(It.IsAny<List<(Guid userId, Dictionary<string, string> data)>>(), NotificationTypes.ParticipantRemoved, true))
            .Returns(Task.CompletedTask);

        var request = new CompetitionTeamActionRequest { Reason = "Fraud indicators" };

        var result = await service.SuspendTeamAsync(
            competitionId,
            teamId,
            actorUserId,
            request,
            CancellationToken.None);

        activeParticipants.Should().OnlyContain(x => x.RegistrationStatusCode == "DISQUALIFIED");
        activeParticipants.Should().OnlyContain(x => x.Notes == "Fraud indicators");
        activeParticipants.Should().OnlyContain(x => x.DisqualifiedAt.HasValue);

        activeMembers.Should().OnlyContain(x => x.State == false);
        activeMembers.Should().OnlyContain(x => x.IsLeader == false);

        team.Status.Should().Be(TeamStatusCode.Draft);
        teamSubmission.StatusCode.Should().Be("DISQUALIFIED");
        teamSubmission.DisqualifiedReason.Should().Be("Fraud indicators");
        teamSubmission.UpdatedByUserId.Should().Be(actorUserId);

        result.ActionCode.Should().Be("SUSPEND_TEAM");
        result.ParticipantStatusApplied.Should().Be("DISQUALIFIED");
        result.TeamStatusCode.Should().Be(TeamStatusCode.Draft);
        result.TeamSubmissionStatusCode.Should().Be("DISQUALIFIED");
        result.AffectedParticipantCount.Should().Be(2);

        repositoryMock.Verify(x => x.AddAuditLog(It.IsAny<AuditLog>()), Times.Once);
        repositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        transactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        transactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RemoveTeamAsync_ValidRequest_UpdatesEntitiesAndReturnsResponse()
    {
        var competitionId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var actorUserId = Guid.NewGuid();

        var competition = CreateCompetition(statusCode: "JUDGING", participationModeCode: "TEAM");
        var team = CreateTeam(competitionId, teamId, TeamStatusCode.Participating);
        var activeMembers = new List<TeamMember>
        {
            CreateTeamMember(teamId, Guid.NewGuid(), true),
            CreateTeamMember(teamId, Guid.NewGuid(), false)
        };
        var activeParticipants = activeMembers
            .Select(x => CreateParticipant(competitionId, x.UserId, "REGISTERED"))
            .ToList();
        var teamSubmission = CreateTeamSubmission(competitionId, teamId, "SUBMITTED");

        var transactionMock = CreateTransactionMock();
        var repositoryMock = new Mock<ICompetitionRepository>();
        var notificationServiceMock = new Mock<INotificationService>();
        var loggerMock = new Mock<ILogger<CompetitionService>>();
        var service = CreateService(repositoryMock, notificationServiceMock, loggerMock);

        repositoryMock.Setup(x => x.GetCompetitionAsync(competitionId, It.IsAny<CancellationToken>())).ReturnsAsync(competition);
        repositoryMock.Setup(x => x.GetTeamByIdAsync(competitionId, teamId, It.IsAny<CancellationToken>())).ReturnsAsync(team);
        repositoryMock.Setup(x => x.GetActiveTeamMembersAsync(teamId, It.IsAny<CancellationToken>())).ReturnsAsync(activeMembers);
        repositoryMock.Setup(x => x.GetParticipantsByUserIdsAsync(competitionId, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(activeParticipants);
        repositoryMock.Setup(x => x.GetTeamSubmissionAsync(competitionId, teamId, It.IsAny<CancellationToken>())).ReturnsAsync(teamSubmission);
        repositoryMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).ReturnsAsync(transactionMock.Object);
        repositoryMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        notificationServiceMock
            .Setup(x => x.NotifyBulkAsync(It.IsAny<List<(Guid userId, Dictionary<string, string> data)>>(), NotificationTypes.ParticipantRemoved, true))
            .Returns(Task.CompletedTask);

        var request = new CompetitionTeamActionRequest { Reason = "Team requested withdrawal" };

        var result = await service.RemoveTeamAsync(
            competitionId,
            teamId,
            actorUserId,
            request,
            CancellationToken.None);

        activeParticipants.Should().OnlyContain(x => x.RegistrationStatusCode == "WITHDRAWN");
        activeParticipants.Should().OnlyContain(x => x.Notes == "Team requested withdrawal");
        activeParticipants.Should().OnlyContain(x => x.WithdrawnAt.HasValue);

        activeMembers.Should().OnlyContain(x => x.State == false);
        activeMembers.Should().OnlyContain(x => x.IsLeader == false);

        team.Status.Should().Be(TeamStatusCode.Deleted);
        teamSubmission.StatusCode.Should().Be("WITHDRAWN");
        teamSubmission.WithdrawnAt.Should().NotBeNull();
        teamSubmission.DisqualifiedReason.Should().BeNull();
        teamSubmission.UpdatedByUserId.Should().Be(actorUserId);

        result.ActionCode.Should().Be("REMOVE_TEAM");
        result.ParticipantStatusApplied.Should().Be("WITHDRAWN");
        result.TeamStatusCode.Should().Be(TeamStatusCode.Deleted);
        result.TeamSubmissionStatusCode.Should().Be("WITHDRAWN");
        result.AffectedParticipantCount.Should().Be(2);

        repositoryMock.Verify(x => x.AddAuditLog(It.IsAny<AuditLog>()), Times.Once);
        repositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        transactionMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        transactionMock.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private static Task<CompetitionTeamActionResponse> InvokeActionAsync(
        CompetitionService service,
        string action,
        Guid competitionId,
        Guid teamId,
        Guid actorUserId,
        CompetitionTeamActionRequest request)
    {
        return string.Equals(action, ActionSuspend, StringComparison.OrdinalIgnoreCase)
            ? service.SuspendTeamAsync(competitionId, teamId, actorUserId, request, CancellationToken.None)
            : service.RemoveTeamAsync(competitionId, teamId, actorUserId, request, CancellationToken.None);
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

    private static Competition CreateCompetition(string statusCode, string participationModeCode)
    {
        var now = DateTime.UtcNow;

        return new Competition
        {
            CompetitionId = Guid.NewGuid(),
            CompetitionCode = "COMP-TEAM-01",
            Title = "Team Competition",
            SubmissionDriveUrl = "https://example.com/drive",
            StatusCode = statusCode,
            ParticipationModeCode = participationModeCode,
            EvaluationModeCode = "WEIGHTED",
            FundingSourceCode = "LAB",
            MentorReviewStatusCode = "APPROVED",
            TotalBudgetVnd = 0,
            OrganizerWeightPct = 50,
            LikeWeightPct = 50,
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

    private static Team CreateTeam(Guid competitionId, Guid teamId, byte status)
    {
        return new Team
        {
            TeamId = teamId,
            CompetitionId = competitionId,
            TeamName = "Alpha Team",
            Status = status,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };
    }

    private static TeamMember CreateTeamMember(Guid teamId, Guid userId, bool isLeader)
    {
        return new TeamMember
        {
            TeamId = teamId,
            UserId = userId,
            State = true,
            IsLeader = isLeader,
            JoinedAt = DateTime.UtcNow
        };
    }

    private static CompetitionParticipant CreateParticipant(Guid competitionId, Guid userId, string statusCode)
    {
        return new CompetitionParticipant
        {
            ParticipantId = Guid.NewGuid(),
            CompetitionId = competitionId,
            UserId = userId,
            RegistrationStatusCode = statusCode,
            RegisteredAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8],
            User = new User
            {
                UserId = userId,
                Email = $"{userId}@example.com",
                FullName = "Participant",
                Status = "ACTIVE",
                CreatedAt = DateTime.UtcNow,
                RowVersion = new byte[8]
            }
        };
    }

    private static Submission CreateTeamSubmission(Guid competitionId, Guid teamId, string statusCode)
    {
        return new Submission
        {
            SubmissionId = Guid.NewGuid(),
            CompetitionId = competitionId,
            TeamId = teamId,
            OwnerTypeCode = "TEAM",
            Title = "Submission",
            StatusCode = statusCode,
            LastVersionNumber = 1,
            CreatedByUserId = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            RowVersion = new byte[8],
            Competition = CreateCompetition("REGISTRATION_OPEN", "TEAM")
        };
    }
}
