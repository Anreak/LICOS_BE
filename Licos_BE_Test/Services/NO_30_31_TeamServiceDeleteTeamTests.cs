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
    public class NO_30_31_TeamServiceDeleteTeamTests
    {
        private DbContextOptions<LicosDbContext> CreateNewContextOptions()
        {
            return new DbContextOptionsBuilder<LicosDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
                .Options;
        }

        [Fact]
        public async Task DeleteTeam_UTC_D01_LeaderOpenCompetition_ReturnsTaskCompleted()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var memberId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "d1_1@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(memberId, "Member", "d1_2@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId)); // Open
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 0);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = memberId, IsLeader = false });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);

                // Act
                await service.DeleteTeamAsync(leaderId, teamId);

                // Assert
                var team = await context.Teams.FindAsync(teamId);
                team.Should().BeNull();

                var members = await context.TeamMembers.Where(tm => tm.TeamId == teamId).ToListAsync();
                members.Should().BeEmpty();

                var invites = await context.TeamInvites.Where(ti => ti.TeamId == teamId).ToListAsync();
                invites.Should().BeEmpty();
            }
        }

        [Fact]
        public async Task DeleteTeam_UTC_D02_RegMemberOpenCompetition_ThrowsUnauthorizedAccessException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var memberId = Guid.NewGuid(); // Regular Member
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "d2_1@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(memberId, "Member Executing", "d2_2@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId)); // Open
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 0);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = memberId, IsLeader = false });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);

                // Act & Assert
                Func<Task> act = async () => await service.DeleteTeamAsync(memberId, teamId);
                await act.Should().ThrowAsync<UnauthorizedAccessException>().WithMessage("*trưởng đội*");
            }
        }

        [Fact]
        public async Task DeleteTeam_UTC_D03_LeaderEndedCompetition_ThrowsInvalidOperationException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var memberId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "d3_1@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(memberId, "Member", "d3_2@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId, registrationCloseAt: DateTime.Now.AddDays(-1))); // Ended
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 0);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = memberId, IsLeader = false });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);

                // Act & Assert
                Func<Task> act = async () => await service.DeleteTeamAsync(leaderId, teamId);
                // The expected HTTP status is 400 Bad Request, so we expect InvalidOperationException here. 
                // We'll see if the method has the business logic to throw this based on RegistrationDeadline. 
                await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*hết hạn đăng ký*");
            }
        }

        [Fact]
        public async Task DeleteTeam_UTC_D04_AlreadyDeleted_ThrowsKeyNotFoundException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "d4_1@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId)); // Open
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 255); // Already deleted
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);

                // Act & Assert
                Func<Task> act = async () => await service.DeleteTeamAsync(leaderId, teamId);
                
                // Expect 404 Not Found since it's already deleted. The repository GetTeamWithMembersAndCompetitionAsync 
                // likely filters out IsDeleted == true. If it returns null, service throws KeyNotFoundException.
                await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("*không tìm thấy*");
            }
        }
    }
}





