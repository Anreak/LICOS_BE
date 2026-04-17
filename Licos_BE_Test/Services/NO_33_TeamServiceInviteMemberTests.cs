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
using static System.Net.Mime.MediaTypeNames;

using Licos_BE_Test;

namespace Licos_BE_Test.Services
{
    public class NO_33_TeamServiceInviteMemberTests
    {
        private DbContextOptions<LicosDbContext> CreateNewContextOptions()
        {
            return new DbContextOptionsBuilder<LicosDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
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
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "leader1@test.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(targetUserId, "Target User", "target1@test.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId));
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 1);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var mockNotif = new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>();
                var service = new TeamService(new TeamRepository(context), mockNotif.Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);
                var dto = new InviteMemberDto { UserId = targetUserId, Force = false };

                // Act
                await service.InviteMemberAsync(leaderId, teamId, dto);

                // Assert
                var member = await context.TeamInvites.FirstOrDefaultAsync(tm => tm.TeamId == teamId && tm.ReceiverId == targetUserId);
                member.Should().NotBeNull();
                member.State.Should().Be(0); // Pending

                mockNotif.Verify(n => n.NotifyTeamInviteAsync(targetUserId, Moq.It.IsAny<string>(), "Alpha", Moq.It.IsAny<string>()), Moq.Times.Once);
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
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "l2@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(targetUserId, "Target", "t2@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(extraUserId, "Extra", "e2@t.com"));
                
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId, maxTeamMembers: 2)); // Max Size: 2
                
                context.Teams.Add(TestEntityBuilder.MakeTeam(teamId, compId, "Beta"));
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = extraUserId }); // Slot 2 filled
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);
                var dto = new InviteMemberDto { UserId = targetUserId };

                // Act & Assert
                Func<Task> act = async () => await service.InviteMemberAsync(leaderId, teamId, dto);
                await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*đội đã đầy*");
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
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "l3@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(targetUserId, "Target", "t3@t.com"));
                
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId)); // Max Size = 2
                
                context.Teams.Add(TestEntityBuilder.MakeTeam(teamId, compId, "Gamma"));
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true }); // 1 slot left
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);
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
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "l4@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(targetUserId, "Target", "t4@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId));
                
                context.Teams.Add(TestEntityBuilder.MakeTeam(teamId, compId, "Delta"));
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.TeamInvites.Add(new TeamInvite { TeamId = teamId, ReceiverId = targetUserId, State = 0 }); // Already pending
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);
                var dto = new InviteMemberDto { UserId = targetUserId };

                // Act & Assert
                Func<Task> act = async () => await service.InviteMemberAsync(leaderId, teamId, dto);
                await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*lời mời đang chờ*");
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
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "l5@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(targetUserId, "Target", "t5@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId));
                
                context.Teams.Add(TestEntityBuilder.MakeTeam(teamId, compId, "Epsilon"));
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });

                context.Teams.Add(TestEntityBuilder.MakeTeam(otherTeamId, compId, "Zeta"));
                context.TeamMembers.Add(new TeamMember { TeamId = otherTeamId, UserId = targetUserId }); // Target user in another team
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);
                var dto = new InviteMemberDto { UserId = targetUserId };

                // Act & Assert
                Func<Task> act = async () => await service.InviteMemberAsync(leaderId, teamId, dto);
                await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*đội khác*");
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
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "l6@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId));
                
                context.Teams.Add(TestEntityBuilder.MakeTeam(teamId, compId, "Eta"));
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);
                var dto = new InviteMemberDto { UserId = targetUserId }; // Target does not exist

                // Act & Assert
                Func<Task> act = async () => await service.InviteMemberAsync(leaderId, teamId, dto);
                await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("*không tìm thấy*");
            }
        }
    }
}





