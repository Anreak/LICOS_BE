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
    public class NO_27_31_TeamServiceRemoveLeaveTeamTests
    {
        private DbContextOptions<LicosDbContext> CreateNewContextOptions()
        {
            return new DbContextOptionsBuilder<LicosDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
                .Options;
        }

        [Fact]
        public async Task RemoveLeave_UTC_L01_MemberSelf_ReturnsTaskCompleted()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var memberId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "l1_1@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(memberId, "Member", "l1_2@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId, minTeamMembers: 2));
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 1);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = memberId, IsLeader = false });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);

                // Act - Member leaves
                await service.LeaveTeamAsync(memberId, teamId);

                // Assert
                var member = await context.TeamMembers.FirstOrDefaultAsync(tm => tm.UserId == memberId);
                member.Should().BeNull(); // Physically removed
                
                var invite = await context.TeamInvites.FirstOrDefaultAsync(ti => ti.ReceiverId == memberId && ti.TeamId == teamId);
                if (invite != null)
                {
                    invite.State.Should().Be(3); // Voided
                }
                
                var team = await context.Teams.FindAsync(teamId);
                team.Should().NotBeNull();
                team.Status.Should().NotBe(TeamStatusCode.Deleted);
                team.Status.Should().Be(0); // Demoted to Draft because Size < 2
            }
        }

        [Fact]
        public async Task RemoveLeave_UTC_L02_LeaderRemovesMember_ReturnsTaskCompleted()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var memberId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "l2_1@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(memberId, "Member", "l2_2@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId));
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 1);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = memberId, IsLeader = false });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);

                // Act - Leader removes member
                await service.RemoveMemberAsync(leaderId, teamId, memberId);

                // Assert
                var member = await context.TeamMembers.FirstOrDefaultAsync(tm => tm.UserId == memberId);
                member.Should().BeNull(); // Physically removed

                var invite = await context.TeamInvites.FirstOrDefaultAsync(ti => ti.ReceiverId == memberId && ti.TeamId == teamId);
                if (invite != null)
                {
                    invite.State.Should().Be(3); // Voided
                }

                var team = await context.Teams.FindAsync(teamId);
                team.Should().NotBeNull();
                team.Status.Should().NotBe(TeamStatusCode.Deleted);
            }
        }

        [Fact]
        public async Task RemoveLeave_UTC_L03_MemberRemovesAnother_ThrowsUnauthorizedAccessException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var memberAId = Guid.NewGuid();
            var memberBId = Guid.NewGuid();
            var leaderId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "l3_1@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(memberAId, "Member A", "l3_2@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(memberBId, "Member B", "l3_3@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId));
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 1);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = memberAId, IsLeader = false });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = memberBId, IsLeader = false });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);

                // Act & Assert - Member A removes Member B
                Func<Task> act = async () => await service.RemoveMemberAsync(memberAId, teamId, memberBId);
                await act.Should().ThrowAsync<UnauthorizedAccessException>().WithMessage("*trưởng đội*");
            }
        }

        [Fact]
        public async Task RemoveLeave_UTC_L04_LeaderSelf_SizeGT1_ThrowsInvalidOperationException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var memberId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "l4_1@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(memberId, "Member", "l4_2@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId));
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 1);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = memberId, IsLeader = false });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);

                // Act & Assert - Leader removes Self using RemoveMember
                Func<Task> act = async () => await service.RemoveMemberAsync(leaderId, teamId, leaderId);
                await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*tự xóa chính mình*");
            }
        }

        [Fact]
        public async Task RemoveLeave_UTC_L05_LeaderRemovesNotInTeam_ThrowsKeyNotFoundException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var targetId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "l5_1@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(targetId, "Target", "l5_2@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId));
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 1);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);

                // Act & Assert
                Func<Task> act = async () => await service.RemoveMemberAsync(leaderId, teamId, targetId);
                await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("*không tìm thấy*");
            }
        }

        [Fact(Skip = "Individual mode no longer uses TeamService")]
        public async Task RemoveLeave_UTC_L06_LeaderSelf_Size1_Individual_ReturnsTaskCompleted()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "l6@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId)); // Individual
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 1);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);

                // Act - Leader Self Leaves
                await service.LeaveTeamAsync(leaderId, teamId);

                // Assert
                var member = await context.TeamMembers.FirstOrDefaultAsync(tm => tm.UserId == leaderId);
                member.Should().BeNull(); // Physically removed

                var invite = await context.TeamInvites.FirstOrDefaultAsync(ti => ti.ReceiverId == leaderId && ti.TeamId == teamId);
                if (invite != null)
                {
                    invite.State.Should().Be(3); // Voided
                }

                var team = await context.Teams.FindAsync(teamId);
                team.Should().NotBeNull();
                team.Status.Should().Be(TeamStatusCode.Deleted);
            }
        }

        [Fact]
        public async Task RemoveLeave_UTC_L07_LeaderSelf_Size1_Team_ThrowsInvalidOperationException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(leaderId, "Leader", "l7@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId)); // Team Only
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 1);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);

                // Act & Assert
                Func<Task> act = async () => await service.LeaveTeamAsync(leaderId, teamId);
                await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*không thể rời đội*");
            }
        }
    }
}





