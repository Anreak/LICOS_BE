using FluentAssertions;
using licos_be.Constants;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Services;
using Moq;

namespace Licos_BE_Test;

public class NO_23_TeamServiceViewTeamTests
{
    [Fact]
    public async Task GetTeamAsync_TeamDoesNotExist_ReturnsNull()
    {
        // Arrange
        var viewerId = Guid.NewGuid();
        var teamId = Guid.NewGuid();

        var teamRepoMock = new Mock<ITeamRepository>();
        teamRepoMock
            .Setup(repo => repo.GetTeamWithMembersAndCompetitionAsync(teamId))
            .ReturnsAsync((Team?)null);

        var service = CreateService(teamRepoMock.Object, Mock.Of<IParticipantRepository>());

        // Act
        var result = await service.GetTeamAsync(viewerId, teamId);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetTeamAsync_ViewerIsNotMemberAndHasNoPendingInvite_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        var viewerId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var team = CreateTeam(teamId, Guid.NewGuid());

        team.TeamMembers.Add(new TeamMember { UserId = Guid.NewGuid() });
        team.TeamInvites.Add(new TeamInvite { ReceiverId = Guid.NewGuid(), State = 1 });

        var teamRepoMock = new Mock<ITeamRepository>();
        teamRepoMock
            .Setup(repo => repo.GetTeamWithMembersAndCompetitionAsync(teamId))
            .ReturnsAsync(team);

        var participantRepoMock = new Mock<IParticipantRepository>();

        var service = CreateService(teamRepoMock.Object, participantRepoMock.Object);

        // Act
        Func<Task> act = async () => await service.GetTeamAsync(viewerId, teamId);

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("Bạn không có quyền xem thông tin đội này.");

        participantRepoMock.Verify(
            repo => repo.GetParticipantAsync(It.IsAny<Guid>(), It.IsAny<Guid>()),
            Times.Never);
    }

    [Fact]
    public async Task GetTeamAsync_ViewerHasPendingInvite_ReturnsTeamDtoWithPendingInviteFlag()
    {
        // Arrange
        var viewerId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var team = CreateTeam(teamId, competitionId);

        team.TeamName = "Alpha Team";
        team.TeamInvites.Add(new TeamInvite { ReceiverId = viewerId, State = 0 });

        var teamRepoMock = new Mock<ITeamRepository>();
        teamRepoMock
            .Setup(repo => repo.GetTeamWithMembersAndCompetitionAsync(teamId))
            .ReturnsAsync(team);

        var participantRepoMock = new Mock<IParticipantRepository>();
        participantRepoMock
            .Setup(repo => repo.GetParticipantAsync(competitionId, viewerId))
            .ReturnsAsync((CompetitionParticipant?)null);

        var service = CreateService(teamRepoMock.Object, participantRepoMock.Object);

        // Act
        var result = await service.GetTeamAsync(viewerId, teamId);

        // Assert
        result.Should().NotBeNull();
        result!.TeamId.Should().Be(teamId);
        result.CompetitionId.Should().Be(competitionId);
        result.TeamName.Should().Be("Alpha Team");
        result.HasPendingInvite.Should().BeTrue();
    }

    [Fact]
    public async Task GetTeamAsync_ViewerIsDisqualified_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        var viewerId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var team = CreateTeam(teamId, competitionId);

        team.TeamMembers.Add(new TeamMember { UserId = viewerId });

        var teamRepoMock = new Mock<ITeamRepository>();
        teamRepoMock
            .Setup(repo => repo.GetTeamWithMembersAndCompetitionAsync(teamId))
            .ReturnsAsync(team);

        var participantRepoMock = new Mock<IParticipantRepository>();
        participantRepoMock
            .Setup(repo => repo.GetParticipantAsync(competitionId, viewerId))
            .ReturnsAsync(new CompetitionParticipant
            {
                CompetitionId = competitionId,
                UserId = viewerId,
                RegistrationStatusCode = ParticipantRegistrationStatus.Disqualified,
            });

        var service = CreateService(teamRepoMock.Object, participantRepoMock.Object);

        // Act
        Func<Task> act = async () => await service.GetTeamAsync(viewerId, teamId);

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("Bạn đã bị loại khỏi cuộc thi này và không thể truy cập các tính năng của đội.");
    }

    [Fact]
    public async Task GetTeamAsync_ViewerIsMemberAndNotDisqualified_ReturnsTeamDtoWithoutPendingInviteFlag()
    {
        // Arrange
        var viewerId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var team = CreateTeam(teamId, competitionId);

        team.TeamMembers.Add(new TeamMember { UserId = viewerId, IsLeader = true });

        var teamRepoMock = new Mock<ITeamRepository>();
        teamRepoMock
            .Setup(repo => repo.GetTeamWithMembersAndCompetitionAsync(teamId))
            .ReturnsAsync(team);

        var participantRepoMock = new Mock<IParticipantRepository>();
        participantRepoMock
            .Setup(repo => repo.GetParticipantAsync(competitionId, viewerId))
            .ReturnsAsync(new CompetitionParticipant
            {
                CompetitionId = competitionId,
                UserId = viewerId,
                RegistrationStatusCode = ParticipantRegistrationStatus.Registered,
            });

        var service = CreateService(teamRepoMock.Object, participantRepoMock.Object);

        // Act
        var result = await service.GetTeamAsync(viewerId, teamId);

        // Assert
        result.Should().NotBeNull();
        result!.HasPendingInvite.Should().BeFalse();

        participantRepoMock.Verify(
            repo => repo.GetParticipantAsync(competitionId, viewerId),
            Times.Once);
    }

    private static Team CreateTeam(Guid teamId, Guid competitionId)
    {
        return new Team
        {
            TeamId = teamId,
            CompetitionId = competitionId,
            TeamName = "Team Name",
            TeamMembers = new List<TeamMember>(),
            TeamInvites = new List<TeamInvite>(),
        };
    }

    private static TeamService CreateService(
        ITeamRepository teamRepository,
        IParticipantRepository participantRepository)
    {
        return new TeamService(
            teamRepository,
            new Mock<INotificationService>().Object,
            new Mock<IUserRepository>().Object,
            new Mock<IParticipantService>().Object,
            participantRepository,
            new Mock<IChatService>().Object);
    }
}
