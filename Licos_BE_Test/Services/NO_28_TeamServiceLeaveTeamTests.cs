using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using licos_be.Constants;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Services;
using Moq;
using Xunit;

namespace Licos_BE_Test.Services;

public class NO_28_TeamServiceLeaveTeamTests
{
    [Fact]
    public async Task LeaveTeamAsync_CompetitionIsNotTeamMode_ThrowsInvalidOperationException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var teamId = Guid.NewGuid();

        var team = new Team
        {
            TeamId = teamId,
            CompetitionId = Guid.NewGuid(),
            Status = TeamStatusCode.Draft,
            Competition = new Competition
            {
                CompetitionId = Guid.NewGuid(),
                ParticipationModeCode = ParticipationMode.Any,
                RegistrationCloseAt = DateTime.UtcNow.AddHours(2)
            },
            TeamMembers = new List<TeamMember>
            {
                new() { TeamId = teamId, UserId = userId, IsLeader = false }
            },
            TeamInvites = new List<TeamInvite>()
        };

        var teamRepoMock = new Mock<ITeamRepository>();
        teamRepoMock
            .Setup(x => x.GetTeamWithMembersAndCompetitionAsync(teamId))
            .ReturnsAsync(team);

        var service = CreateService(teamRepoMock, new Mock<IParticipantService>(), new Mock<IParticipantRepository>(), new Mock<INotificationService>());

        // Act
        Func<Task> act = async () => await service.LeaveTeamAsync(userId, teamId);

        // Assert
        await act.Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("Không thể rời đội trong cuộc thi cá nhân.");
    }

    [Fact]
    public async Task LeaveTeamAsync_RegistrationClosed_ThrowsInvalidOperationException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var teamId = Guid.NewGuid();

        var team = new Team
        {
            TeamId = teamId,
            CompetitionId = Guid.NewGuid(),
            Status = TeamStatusCode.Draft,
            Competition = new Competition
            {
                CompetitionId = Guid.NewGuid(),
                ParticipationModeCode = ParticipationMode.Team,
                RegistrationCloseAt = DateTime.UtcNow.AddMinutes(-1)
            },
            TeamMembers = new List<TeamMember>
            {
                new() { TeamId = teamId, UserId = userId, IsLeader = false }
            },
            TeamInvites = new List<TeamInvite>()
        };

        var teamRepoMock = new Mock<ITeamRepository>();
        teamRepoMock
            .Setup(x => x.GetTeamWithMembersAndCompetitionAsync(teamId))
            .ReturnsAsync(team);

        var service = CreateService(teamRepoMock, new Mock<IParticipantService>(), new Mock<IParticipantRepository>(), new Mock<INotificationService>());

        // Act
        Func<Task> act = async () => await service.LeaveTeamAsync(userId, teamId);

        // Assert
        await act.Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("Không thể rời đội sau khi hết hạn đăng ký.");
    }

    [Fact]
    public async Task LeaveTeamAsync_PendingInviteExists_VoidsInviteAndUpdatesRepository()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();

        var invite = new TeamInvite
        {
            TeamId = teamId,
            ReceiverId = userId,
            State = 0
        };

        var team = new Team
        {
            TeamId = teamId,
            CompetitionId = competitionId,
            Status = TeamStatusCode.Draft,
            Competition = new Competition
            {
                CompetitionId = competitionId,
                ParticipationModeCode = ParticipationMode.Team,
                RegistrationCloseAt = DateTime.UtcNow.AddHours(2),
                MinTeamMembers = 1
            },
            TeamMembers = new List<TeamMember>
            {
                new() { TeamId = teamId, UserId = userId, IsLeader = false },
                new() { TeamId = teamId, UserId = otherUserId, IsLeader = true }
            },
            TeamInvites = new List<TeamInvite> { invite }
        };

        var teamRepoMock = new Mock<ITeamRepository>();
        teamRepoMock
            .Setup(x => x.GetTeamWithMembersAndCompetitionAsync(teamId))
            .ReturnsAsync(team);
        teamRepoMock
            .Setup(x => x.UpdateTeamInviteAsync(It.IsAny<TeamInvite>()))
            .Returns(Task.CompletedTask);
        teamRepoMock
            .Setup(x => x.RemoveTeamMemberAsync(It.IsAny<TeamMember>()))
            .Returns(Task.CompletedTask);
        teamRepoMock
            .Setup(x => x.SaveChangesAsync())
            .Returns(Task.CompletedTask);

        var participantServiceMock = new Mock<IParticipantService>();
        participantServiceMock
            .Setup(x => x.UnenrollTeamMemberAsync(competitionId, userId))
            .Returns(Task.CompletedTask);

        var notificationServiceMock = new Mock<INotificationService>();
        notificationServiceMock
            .Setup(x => x.SendToUser(It.IsAny<Guid>(), It.IsAny<object>()))
            .Returns(Task.CompletedTask);

        var service = CreateService(teamRepoMock, participantServiceMock, new Mock<IParticipantRepository>(), notificationServiceMock);

        // Act
        await service.LeaveTeamAsync(userId, teamId);

        // Assert
        invite.State.Should().Be(3);
        teamRepoMock.Verify(x => x.UpdateTeamInviteAsync(invite), Times.Once);
    }

    [Fact]
    public async Task LeaveTeamAsync_DemotionWithExistingParticipants_UpdatesParticipantToRegistered()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var teammateId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();

        var participant = new CompetitionParticipant
        {
            CompetitionId = competitionId,
            UserId = teammateId,
            RegistrationStatusCode = ParticipantRegistrationStatus.Approved
        };

        var team = new Team
        {
            TeamId = teamId,
            CompetitionId = competitionId,
            Status = TeamStatusCode.Participating,
            QualifiedAt = DateTime.UtcNow,
            Competition = new Competition
            {
                CompetitionId = competitionId,
                ParticipationModeCode = ParticipationMode.Team,
                RegistrationCloseAt = DateTime.UtcNow.AddHours(2),
                MinTeamMembers = 2
            },
            TeamMembers = new List<TeamMember>
            {
                new() { TeamId = teamId, UserId = userId, IsLeader = false },
                new() { TeamId = teamId, UserId = teammateId, IsLeader = true }
            },
            TeamInvites = new List<TeamInvite>()
        };

        var teamRepoMock = new Mock<ITeamRepository>();
        teamRepoMock
            .Setup(x => x.GetTeamWithMembersAndCompetitionAsync(teamId))
            .ReturnsAsync(team);
        teamRepoMock
            .Setup(x => x.RemoveTeamMemberAsync(It.IsAny<TeamMember>()))
            .Returns(Task.CompletedTask);
        teamRepoMock
            .Setup(x => x.SaveChangesAsync())
            .Returns(Task.CompletedTask);
        teamRepoMock
            .Setup(x => x.GetCompetitionByIdAsync(competitionId))
            .ReturnsAsync((Competition?)null);

        var participantServiceMock = new Mock<IParticipantService>();
        participantServiceMock
            .Setup(x => x.UnenrollTeamMemberAsync(competitionId, userId))
            .Returns(Task.CompletedTask);

        var participantRepoMock = new Mock<IParticipantRepository>();
        participantRepoMock
            .Setup(x => x.GetParticipantAsync(competitionId, teammateId))
            .ReturnsAsync(participant);
        participantRepoMock
            .Setup(x => x.UpdateParticipantAsync(participant))
            .Returns(Task.CompletedTask);

        var notificationServiceMock = new Mock<INotificationService>();
        notificationServiceMock
            .Setup(x => x.SendToUser(It.IsAny<Guid>(), It.IsAny<object>()))
            .Returns(Task.CompletedTask);

        var service = CreateService(teamRepoMock, participantServiceMock, participantRepoMock, notificationServiceMock);

        // Act
        await service.LeaveTeamAsync(userId, teamId);

        // Assert
        participant.RegistrationStatusCode.Should().Be(ParticipantRegistrationStatus.Registered);
        participantRepoMock.Verify(x => x.UpdateParticipantAsync(participant), Times.Once);
    }

    private static TeamService CreateService(
        Mock<ITeamRepository> teamRepoMock,
        Mock<IParticipantService> participantServiceMock,
        Mock<IParticipantRepository> participantRepoMock,
        Mock<INotificationService> notificationServiceMock)
    {
        return new TeamService(
            teamRepoMock.Object,
            notificationServiceMock.Object,
            new Mock<IUserRepository>().Object,
            participantServiceMock.Object,
            participantRepoMock.Object,
            new Mock<IChatService>().Object);
    }
}
