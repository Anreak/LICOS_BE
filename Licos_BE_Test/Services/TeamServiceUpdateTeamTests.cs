using FluentAssertions;
using licos_be.DTOs;
using licos_be.Models;
using licos_be.Repositories;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace Licos_BE_Test.Services
{
    public class TeamServiceUpdateTeamTests
    {
        private DbContextOptions<LicosDbContext> CreateNewContextOptions()
        {
            return new DbContextOptionsBuilder<LicosDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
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
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "u1@t.com" });
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp 1", RegistrationDeadline = DateTime.Now.AddDays(10) });
                
                var team = new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Alpha", Status = 0 };
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true, State = 1 });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));
                var dto = new TeamUpdateDto { TeamName = "Alpha Updated", Description = "New Desc" };

                // Act
                await service.UpdateTeamAsync(leaderId, teamId, dto);

                // Assert
                var team = await context.Teams.FindAsync(teamId);
                team.Should().NotBeNull();
                team.TeamName.Should().Be("Alpha Updated");
                team.Description.Should().Be("New Desc");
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
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "u2_1@t.com" });
                context.Users.Add(new User { UserId = memberId, FullName = "Member", Email = "u2_2@t.com" });
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp 1", RegistrationDeadline = DateTime.Now.AddDays(10) });
                
                var team = new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Alpha", Status = 0 };
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true, State = 1 });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = memberId, IsLeader = false, State = 1 });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));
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
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "u3@t.com" });
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp 1", RegistrationDeadline = DateTime.Now.AddDays(-1) }); // Ended
                
                var team = new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Alpha", Status = 0 };
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true, State = 1 });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));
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
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "u4@t.com" });
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp 1", RegistrationDeadline = DateTime.Now.AddDays(10) });
                
                var team = new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Alpha", Status = 0 };
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true, State = 1 });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));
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
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "u5_1@t.com" });
                context.Users.Add(new User { UserId = targetId, FullName = "Target", Email = "u5_2@t.com" });
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp 1", RegistrationDeadline = DateTime.Now.AddDays(10) });
                
                var team = new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Alpha", Status = 0 };
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true, State = 1 });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = targetId, IsLeader = false, State = 1 }); // Target is accepted member
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));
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
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "u6_1@t.com" });
                context.Users.Add(new User { UserId = memberId, FullName = "Member Executing", Email = "u6_2@t.com" });
                context.Users.Add(new User { UserId = targetId, FullName = "Target", Email = "u6_3@t.com" });
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp 1", RegistrationDeadline = DateTime.Now.AddDays(10) });
                
                var team = new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Alpha", Status = 0 };
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true, State = 1 });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = memberId, IsLeader = false, State = 1 });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = targetId, IsLeader = false, State = 1 });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));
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
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "u7_1@t.com" });
                context.Users.Add(new User { UserId = targetId, FullName = "Target", Email = "u7_2@t.com" });
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp 1", RegistrationDeadline = DateTime.Now.AddDays(10) });
                
                var team = new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Alpha", Status = 0 };
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true, State = 1 });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));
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
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "u8_1@t.com" });
                context.Users.Add(new User { UserId = targetId, FullName = "Target", Email = "u8_2@t.com" });
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp 1", RegistrationDeadline = DateTime.Now.AddDays(10) });
                
                var team = new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Alpha", Status = 0 };
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true, State = 1 });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = targetId, IsLeader = false, State = 0 }); // Pending
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));
                var dto = new TransferLeadershipDto { NewUserId = targetId };

                // Act & Assert
                Func<Task> act = async () => await service.TransferLeadershipAsync(leaderId, teamId, dto);
                await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*accepted member*");
            }
        }

    }
}
