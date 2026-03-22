using FluentAssertions;
using licos_be.DTOs;
using licos_be.Constants;
using licos_be.Models;
using licos_be.Repositories;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

using Licos_BE_Test;

namespace Licos_BE_Test.Services
{
    public class TeamServiceUpdateTeamTests
    {
        private DbContextOptions<LicosDbContext> CreateNewContextOptions()
        {
            return new DbContextOptionsBuilder<LicosDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
                .Options;
        }

        [Fact]
        public async Task UpdateTeam_UTC_U01_ValidInput_ReturnsTaskCompleted()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "u1@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId));
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 0);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object);
                var dto = new TeamUpdateDto { TeamName = "Alpha Updated", Description = "New Desc" };

                // Act
                await service.UpdateTeamAsync(leaderId, teamId, dto);

                // Assert
                var team = await context.Teams.FindAsync(teamId);
                team.Should().NotBeNull();
                team.TeamName.Should().Be("Alpha Updated");
                team.TeamDescription.Should().Be("New Desc");
            }
        }

        [Fact]
        public async Task UpdateTeam_UTC_U02_RegMember_ThrowsUnauthorizedAccessException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var memberId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "u2_1@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(memberId, "Member", "u2_2@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId));
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 0);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = memberId, IsLeader = false });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object);
                var dto = new TeamUpdateDto { TeamName = "Alpha Updated" };

                // Act & Assert
                Func<Task> act = async () => await service.UpdateTeamAsync(memberId, teamId, dto);
                await act.Should().ThrowAsync<UnauthorizedAccessException>().WithMessage("*leader*");
            }
        }

        [Fact]
        public async Task UpdateTeam_UTC_U03_EndedCompetition_ThrowsInvalidOperationException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "u3@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId, registrationCloseAt: DateTime.Now.AddDays(-1))); // Ended
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 0);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object);
                var dto = new TeamUpdateDto { TeamName = "Alpha Updated" };

                // Act & Assert
                Func<Task> act = async () => await service.UpdateTeamAsync(leaderId, teamId, dto);
                await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*deadline*");
            }
        }

        [Fact]
        public async Task UpdateTeam_UTC_U04_NullTeamName_ThrowsInvalidOperationException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "u4@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId));
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 0);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object);
                var dto = new TeamUpdateDto { TeamName = null, Description = "Updating Desc Only" };

                // Act & Assert
                Func<Task> act = async () => await service.UpdateTeamAsync(leaderId, teamId, dto);
                await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*TeamName cannot be null or empty*");
            }
        }

        [Fact]
        public async Task UpdateTeam_UTC_U05_TransferLeadership_ValidInput_ReturnsTaskCompleted()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var targetId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "u5_1@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(targetId, "Target", "u5_2@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId));
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 0);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = targetId, IsLeader = false }); // Target is accepted member
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object);
                var dto = new TransferLeadershipDto { NewUserId = targetId };

                // Act
                await service.TransferLeadershipAsync(leaderId, teamId, dto);

                // Assert
                var members = await context.TeamMembers.Where(tm => tm.TeamId == teamId).ToListAsync();
                var oldLeader = members.First(tm => tm.UserId == leaderId);
                var newLeader = members.First(tm => tm.UserId == targetId);

                oldLeader.IsLeader.Should().BeFalse();
                newLeader.IsLeader.Should().BeTrue();
            }
        }

        [Fact]
        public async Task UpdateTeam_UTC_U06_TransferLeadership_RegMember_ThrowsUnauthorizedAccessException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var memberId = Guid.NewGuid();
            var targetId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "u6_1@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(memberId, "Member Executing", "u6_2@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(targetId, "Target", "u6_3@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId));
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 0);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = memberId, IsLeader = false });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = targetId, IsLeader = false });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object);
                var dto = new TransferLeadershipDto { NewUserId = targetId };

                // Act & Assert
                Func<Task> act = async () => await service.TransferLeadershipAsync(memberId, teamId, dto);
                await act.Should().ThrowAsync<UnauthorizedAccessException>().WithMessage("*leader*");
            }
        }

        [Fact]
        public async Task UpdateTeam_UTC_U07_TransferLeadership_TargetNotInTeam_ThrowsKeyNotFoundException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var targetId = Guid.NewGuid(); // Not in team
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "u7_1@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(targetId, "Target", "u7_2@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId));
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 0);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object);
                var dto = new TransferLeadershipDto { NewUserId = targetId };

                // Act & Assert
                Func<Task> act = async () => await service.TransferLeadershipAsync(leaderId, teamId, dto);
                await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("*not found in team*"); // or InvalidOperationException based on implementation
            }
        }

        [Fact]
        public async Task UpdateTeam_UTC_U08_TransferLeadership_TargetPending_ThrowsInvalidOperationException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var targetId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "u8_1@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(targetId, "Target", "u8_2@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId));
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 0);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.TeamInvites.Add(new TeamInvite { TeamId = teamId, ReceiverId = targetId, State = 0 }); // Pending
            }
        }

    }
}





