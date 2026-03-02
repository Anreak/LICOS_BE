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
using static System.Net.Mime.MediaTypeNames;

namespace Licos_BE_Test.Services
{
    public class TeamServiceInviteMemberTests
    {
        private DbContextOptions<LicosDbContext> CreateNewContextOptions()
        {
            return new DbContextOptionsBuilder<LicosDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
        }

        [Fact]
        public async Task InviteMember_UTC_I01_ValidInvite_ReturnsTaskCompleted()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var targetUserId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "leader1@test.com", Role = "Member" });
                context.Users.Add(new User { UserId = targetUserId, FullName = "Target User", Email = "target1@test.com", Role = "Member" });
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp 1", MaxTeamSize = 5, RegistrationDeadline = DateTime.Now.AddDays(10) });
                
                var team = new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Alpha", Status = 1 };
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));
                var dto = new InviteMemberDto { UserId = targetUserId, Force = false };

                // Act
                await service.InviteMemberAsync(leaderId, teamId, dto);

                // Assert
                var member = await context.TeamInvites.FirstOrDefaultAsync(tm => tm.TeamId == teamId && tm.ReceiverId == targetUserId);
                member.Should().NotBeNull();
                member.State.Should().Be(0); // Pending

                var notif = await context.Notifications.FirstOrDefaultAsync(n => n.ReceiverId == targetUserId);
                notif.Should().NotBeNull();
                notif.Type.Should().Be("TeamInvite");
            }
        }

        [Fact]
        public async Task InviteMember_UTC_I02_TeamFull_ThrowsInvalidOperationException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var targetUserId = Guid.NewGuid();
            var extraUserId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "l2@t.com", Role = "Member" });
                context.Users.Add(new User { UserId = targetUserId, FullName = "Target", Email = "t2@t.com", Role = "Member" });
                context.Users.Add(new User { UserId = extraUserId, FullName = "Extra", Email = "e2@t.com", Role = "Member" });
                
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp", MaxTeamSize = 2, RegistrationDeadline = DateTime.Now.AddDays(10) }); // Max Size: 2
                
                context.Teams.Add(new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Beta" });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = extraUserId }); // Slot 2 filled
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));
                var dto = new InviteMemberDto { UserId = targetUserId };

                // Act & Assert
                Func<Task> act = async () => await service.InviteMemberAsync(leaderId, teamId, dto);
                await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*roster is full*");
            }
        }

        [Fact]
        public async Task InviteMember_UTC_I03_OneSlotLeft_ReturnsTaskCompleted()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var targetUserId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "l3@t.com", Role = "Member" });
                context.Users.Add(new User { UserId = targetUserId, FullName = "Target", Email = "t3@t.com", Role = "Member" });
                
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp", MaxTeamSize = 2, RegistrationDeadline = DateTime.Now.AddDays(10) }); // Max Size = 2
                
                context.Teams.Add(new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Gamma" });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true }); // 1 slot left
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));
                var dto = new InviteMemberDto { UserId = targetUserId };

                // Act
                await service.InviteMemberAsync(leaderId, teamId, dto);

                // Assert
                var invite = await context.TeamInvites.FirstOrDefaultAsync(tm => tm.TeamId == teamId && tm.ReceiverId == targetUserId);
                invite.Should().NotBeNull();
                invite.State.Should().Be(0);
            }
        }

        [Fact]
        public async Task InviteMember_UTC_I04_AlreadyPending_ThrowsInvalidOperationException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var targetUserId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "l4@t.com", Role = "Member" });
                context.Users.Add(new User { UserId = targetUserId, FullName = "Target", Email = "t4@t.com", Role = "Member" });
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp", MaxTeamSize = 5, RegistrationDeadline = DateTime.Now.AddDays(10) });
                
                context.Teams.Add(new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Delta" });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.TeamInvites.Add(new TeamInvite { TeamId = teamId, ReceiverId = targetUserId, State = 0 }); // Already pending
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));
                var dto = new InviteMemberDto { UserId = targetUserId };

                // Act & Assert
                Func<Task> act = async () => await service.InviteMemberAsync(leaderId, teamId, dto);
                await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*already has a pending invite*");
            }
        }

        [Fact]
        public async Task InviteMember_UTC_I05_InAnotherTeam_ThrowsInvalidOperationException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var targetUserId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var otherTeamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "l5@t.com", Role = "Member" });
                context.Users.Add(new User { UserId = targetUserId, FullName = "Target", Email = "t5@t.com", Role = "Member" });
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp", MaxTeamSize = 5, RegistrationDeadline = DateTime.Now.AddDays(10) });
                
                context.Teams.Add(new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Epsilon" });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });

                context.Teams.Add(new Team { TeamId = otherTeamId, CompetitionId = compId, TeamName = "Zeta" });
                context.TeamMembers.Add(new TeamMember { TeamId = otherTeamId, UserId = targetUserId }); // Target user in another team
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));
                var dto = new InviteMemberDto { UserId = targetUserId };

                // Act & Assert
                Func<Task> act = async () => await service.InviteMemberAsync(leaderId, teamId, dto);
                await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*already participating*");
            }
        }

        [Fact]
        public async Task InviteMember_UTC_I06_UserNotFound_ThrowsKeyNotFoundException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var targetUserId = Guid.NewGuid(); // Not added to Users
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "l6@t.com", Role = "Member" });
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp", MaxTeamSize = 5, RegistrationDeadline = DateTime.Now.AddDays(10) });
                
                context.Teams.Add(new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Eta" });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));
                var dto = new InviteMemberDto { UserId = targetUserId }; // Target does not exist

                // Act & Assert
                Func<Task> act = async () => await service.InviteMemberAsync(leaderId, teamId, dto);
                await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("*user not found*");
            }
        }
    }
}

