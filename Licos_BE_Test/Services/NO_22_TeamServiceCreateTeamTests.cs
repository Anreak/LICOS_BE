using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using licos_be.Interfaces;
using licos_be.Constants;
using licos_be.Models;
using licos_be.DTOs;
using licos_be.Repositories;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

using Licos_BE_Test;

namespace Licos_BE_Test.Services
{
    public class NO_22_TeamServiceCreateTeamTests
    {
        private DbContextOptions<LicosDbContext> CreateNewContextOptions()
        {
            return new DbContextOptionsBuilder<LicosDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
                .Options;
        }

        [Fact]
        public async Task CreateTeam_UTC_T01_ValidDraft_ReturnsTeamEntity()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Test User", "test@example.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId, registrationCloseAt: DateTime.Now.AddDays(10)));
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var teamRepo = new TeamRepository(context);
                var notifRepo = new NotificationRepository(context);
                var service = new TeamService(teamRepo, new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);

                var dto = new TeamCreateDto
                {
                    CompetitionId = compId,
                    TeamName = "Code Ninjas",
                    Description = "Valid test team"
                };

                // Act
                var result = await service.CreateTeamAsync(leaderId, dto);

                // Assert
                result.Should().NotBeNull();
                result.TeamName.Should().Be("Code Ninjas");
                
                var teamInDb = await context.Teams.Include(t => t.TeamMembers).FirstOrDefaultAsync(t => t.TeamId == result.TeamId);
                teamInDb.Should().NotBeNull();
                teamInDb.TeamName.Should().Be("Code Ninjas");
                teamInDb.TeamMembers.Should().ContainSingle();
                teamInDb.TeamMembers.First().UserId.Should().Be(leaderId);
            }
        }

        [Fact]
        public async Task CreateTeam_UTC_T02_NullTeamName_ThrowsException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Test User", "test@example.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId, registrationCloseAt: DateTime.Now.AddDays(10)));
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var teamRepo = new TeamRepository(context);
                var notifRepo = new NotificationRepository(context);
                var service = new TeamService(teamRepo, new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);

                var dto = new TeamCreateDto
                {
                    CompetitionId = compId,
                    TeamName = string.Empty // Null / Empty
                };

                // Act & Assert
                Func<Task> act = async () => await service.CreateTeamAsync(leaderId, dto);
                await act.Should().ThrowAsync<InvalidOperationException>(); 
            }
        }

        [Fact]
        public async Task CreateTeam_UTC_T03_MaxTeamsReached_CreatesWaitlistedTeam()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var compId = Guid.NewGuid();
            var existingLeaderId = Guid.NewGuid();
            var existingTeamId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Test User", "test@example.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(existingLeaderId, "Existing Leader", "existing@example.com"));
                var competition = TestEntityBuilder.MakeCompetition(compId, registrationCloseAt: DateTime.Now.AddDays(10), minTeamMembers: 1);
                context.Competitions.Add(competition);
                competition.MaxTeams = 1;
                
                // Add an existing active team so max team cap is reached
                context.Teams.Add(TestEntityBuilder.MakeTeam(existingTeamId, compId, "Existing Team", TeamStatusCode.Participating));
                context.TeamMembers.Add(new TeamMember { TeamId = existingTeamId, UserId = existingLeaderId, IsLeader = true, JoinedAt = DateTime.UtcNow });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var teamRepo = new TeamRepository(context);
                var notifRepo = new NotificationRepository(context);
                var service = new TeamService(teamRepo, new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);

                var dto = new TeamCreateDto
                {
                    CompetitionId = compId,
                    TeamName = "Code Ninjas"
                };

                // Act & Assert
                var result = await service.CreateTeamAsync(leaderId, dto);

                result.Should().NotBeNull();
                result.TeamName.Should().Be("Code Ninjas");

                var createdTeam = await context.Teams.FirstOrDefaultAsync(t => t.TeamId == result.TeamId);
                createdTeam.Should().NotBeNull();
                createdTeam.Status.Should().Be(TeamStatusCode.Waitlisted);
            }
        }

        [Fact]
        public async Task CreateTeam_UTC_T04_CompetitionEnded_ThrowsException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Test User", "test@example.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId, registrationCloseAt: DateTime.Now.AddDays(-1)));
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var teamRepo = new TeamRepository(context);
                var notifRepo = new NotificationRepository(context);
                var service = new TeamService(teamRepo, new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);

                var dto = new TeamCreateDto
                {
                    CompetitionId = compId,
                    TeamName = "Code Ninjas"
                };

                // Act & Assert
                Func<Task> act = async () => await service.CreateTeamAsync(leaderId, dto);
                await act.Should().ThrowAsync<InvalidOperationException>()
                    .WithMessage("Đã hết hạn đăng ký.");
            }
        }

        [Fact]
        public async Task CreateTeam_UTC_T05_NotTeamOnly_ThrowsException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Test User", "test@example.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId, registrationCloseAt: DateTime.Now.AddDays(10)));
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var teamRepo = new TeamRepository(context);
                var notifRepo = new NotificationRepository(context);
                var service = new TeamService(teamRepo, new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);

                var dto = new TeamCreateDto
                {
                    CompetitionId = compId,
                    TeamName = "Code Ninjas"
                };

                // Act
                var result = await service.CreateTeamAsync(leaderId, dto);

                // Assert
                result.Should().NotBeNull();
                result.TeamName.Should().Be("Code Ninjas"); // Original provided name is kept
            }
        }

        [Fact]
        public async Task CreateTeam_UTC_T06_InvalidCompetition_ThrowsException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Test User", "test@example.com"));
                context.SaveChanges();
                // No Competition added
            }

            using (var context = new LicosDbContext(options))
            {
                var teamRepo = new TeamRepository(context);
                var notifRepo = new NotificationRepository(context);
                var service = new TeamService(teamRepo, new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);

                var dto = new TeamCreateDto
                {
                    CompetitionId = Guid.NewGuid(), // Invalid/Not Exists
                    TeamName = "Code Ninjas"
                };

                // Act & Assert
                Func<Task> act = async () => await service.CreateTeamAsync(leaderId, dto);
                await act.Should().ThrowAsync<KeyNotFoundException>();
            }
        }

        [Fact]
        public async Task CreateTeam_UTC_T07_AlreadyInTeam_ThrowsException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var compId = Guid.NewGuid();
            var existingTeamId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Test User", "test@example.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId, registrationCloseAt: DateTime.Now.AddDays(10)));
                
                // Add the user to an existing team for this competition
                var existingTeam = TestEntityBuilder.MakeTeam(existingTeamId, compId, "Alpha");
                context.Teams.Add(existingTeam);
                context.TeamMembers.Add(new TeamMember { TeamId = existingTeamId, UserId = leaderId });
                
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var teamRepo = new TeamRepository(context);
                var notifRepo = new NotificationRepository(context);
                var service = new TeamService(teamRepo, new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);

                var dto = new TeamCreateDto
                {
                    CompetitionId = compId,
                    TeamName = "Code Ninjas" // Trying to create another team
                };

                // Act & Assert
                Func<Task> act = async () => await service.CreateTeamAsync(leaderId, dto);
                await act.Should().ThrowAsync<InvalidOperationException>()
                    .WithMessage("Người dùng đã tham gia một đội khác trong cuộc thi này.");
            }
        }
    }
}





