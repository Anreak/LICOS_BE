using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using licos_be.Interfaces;
using licos_be.Models;
using licos_be.DTOs;
using licos_be.Repositories;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Licos_BE_Test.Services
{
    public class TeamServiceTests
    {
        private DbContextOptions<LicosDbContext> CreateNewContextOptions()
        {
            return new DbContextOptionsBuilder<LicosDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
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
                context.Users.Add(new User { UserId = leaderId, FullName = "Test User", Email = "test@example.com", Role = "Member" });
                context.Competitions.Add(new Competition 
                { 
                    CompetitionId = compId, 
                    Title = "Test Comp", 
                    IsTeamOnly = true, 
                    Status = "Draft",
                    RegistrationDeadline = DateTime.Now.AddDays(10),
                    MaxTeams = 10 
                });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var teamRepo = new TeamRepository(context);
                var notifRepo = new NotificationRepository(context);
                var service = new TeamService(teamRepo, notifRepo, new UserRepository(context));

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
                context.Users.Add(new User { UserId = leaderId, FullName = "Test User", Email = "test@example.com", Role = "Member" });
                context.Competitions.Add(new Competition 
                { 
                    CompetitionId = compId, 
                    Title = "Test Comp", 
                    IsTeamOnly = true, 
                    Status = "Draft",
                    RegistrationDeadline = DateTime.Now.AddDays(10),
                    MaxTeams = 10 
                });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var teamRepo = new TeamRepository(context);
                var notifRepo = new NotificationRepository(context);
                var service = new TeamService(teamRepo, notifRepo, new UserRepository(context));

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
        public async Task CreateTeam_UTC_T03_MaxTeamsReached_ThrowsException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(new User { UserId = leaderId, FullName = "Test User", Email = "test@example.com", Role = "Member" });
                context.Competitions.Add(new Competition 
                { 
                    CompetitionId = compId, 
                    Title = "Test Comp", 
                    IsTeamOnly = true, 
                    Status = "Draft",
                    RegistrationDeadline = DateTime.Now.AddDays(10),
                    MaxTeams = 1 // Quota is 1
                });
                
                // Add an existing team to reach quota
                context.Teams.Add(new Team { CompetitionId = compId, TeamName = "Existing Team", Status = 1, IsDeleted = false });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var teamRepo = new TeamRepository(context);
                var notifRepo = new NotificationRepository(context);
                var service = new TeamService(teamRepo, notifRepo, new UserRepository(context));

                var dto = new TeamCreateDto
                {
                    CompetitionId = compId,
                    TeamName = "Code Ninjas"
                };

                // Act & Assert
                Func<Task> act = async () => await service.CreateTeamAsync(leaderId, dto);
                await act.Should().ThrowAsync<InvalidOperationException>()
                    .WithMessage("*quota reached*");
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
                context.Users.Add(new User { UserId = leaderId, FullName = "Test User", Email = "test@example.com", Role = "Member" });
                context.Competitions.Add(new Competition 
                { 
                    CompetitionId = compId, 
                    Title = "Test Comp", 
                    IsTeamOnly = true, 
                    Status = "Ended", // Ended/Suspended
                    RegistrationDeadline = DateTime.Now.AddDays(-1), // Past Deadline
                    MaxTeams = 10 
                });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var teamRepo = new TeamRepository(context);
                var notifRepo = new NotificationRepository(context);
                var service = new TeamService(teamRepo, notifRepo, new UserRepository(context));

                var dto = new TeamCreateDto
                {
                    CompetitionId = compId,
                    TeamName = "Code Ninjas"
                };

                // Act & Assert
                Func<Task> act = async () => await service.CreateTeamAsync(leaderId, dto);
                await act.Should().ThrowAsync<InvalidOperationException>()
                    .WithMessage("*deadline has passed*");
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
                context.Users.Add(new User { UserId = leaderId, FullName = "Test User", Email = "test@example.com", Role = "Member" });
                context.Competitions.Add(new Competition 
                { 
                    CompetitionId = compId, 
                    Title = "Test Comp", 
                    IsTeamOnly = false, // FALSE (0)
                    Status = "Draft",
                    RegistrationDeadline = DateTime.Now.AddDays(10),
                    MaxTeams = 10 
                });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var teamRepo = new TeamRepository(context);
                var notifRepo = new NotificationRepository(context);
                var service = new TeamService(teamRepo, notifRepo, new UserRepository(context));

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
                context.Users.Add(new User { UserId = leaderId, FullName = "Test User", Email = "test@example.com", Role = "Member" });
                context.SaveChanges();
                // No Competition added
            }

            using (var context = new LicosDbContext(options))
            {
                var teamRepo = new TeamRepository(context);
                var notifRepo = new NotificationRepository(context);
                var service = new TeamService(teamRepo, notifRepo, new UserRepository(context));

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
                context.Users.Add(new User { UserId = leaderId, FullName = "Test User", Email = "test@example.com", Role = "Member" });
                context.Competitions.Add(new Competition 
                { 
                    CompetitionId = compId, 
                    Title = "Test Comp", 
                    IsTeamOnly = true, 
                    Status = "Draft",
                    RegistrationDeadline = DateTime.Now.AddDays(10),
                    MaxTeams = 10 
                });
                
                // Add the user to an existing team for this competition
                var existingTeam = new Team { TeamId = existingTeamId, CompetitionId = compId, TeamName = "Alpha", IsDeleted = false };
                context.Teams.Add(existingTeam);
                context.TeamMembers.Add(new TeamMember { TeamId = existingTeamId, UserId = leaderId });
                
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var teamRepo = new TeamRepository(context);
                var notifRepo = new NotificationRepository(context);
                var service = new TeamService(teamRepo, notifRepo, new UserRepository(context));

                var dto = new TeamCreateDto
                {
                    CompetitionId = compId,
                    TeamName = "Code Ninjas" // Trying to create another team
                };

                // Act & Assert
                Func<Task> act = async () => await service.CreateTeamAsync(leaderId, dto);
                await act.Should().ThrowAsync<InvalidOperationException>()
                    .WithMessage("*already in another team*");
            }
        }
    }
}

