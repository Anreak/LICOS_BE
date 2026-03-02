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
    public class TeamServiceRemoveLeaveTeamTests
    {
        private DbContextOptions<LicosDbContext> CreateNewContextOptions()
        {
            return new DbContextOptionsBuilder<LicosDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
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
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "l1_1@t.com", Role = "Member" });
                context.Users.Add(new User { UserId = memberId, FullName = "Member", Email = "l1_2@t.com", Role = "Member" });
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp", IsTeamOnly = true, MinTeamSize = 2, RegistrationDeadline = DateTime.Now.AddDays(10) });
                
                var team = new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Alpha", Status = 1, IsDeleted = false };
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = memberId, IsLeader = false });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));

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
                team.IsDeleted.Should().BeFalse();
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
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "l2_1@t.com", Role = "Member" });
                context.Users.Add(new User { UserId = memberId, FullName = "Member", Email = "l2_2@t.com", Role = "Member" });
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp", IsTeamOnly = true, RegistrationDeadline = DateTime.Now.AddDays(10) });
                
                var team = new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Alpha", Status = 1, IsDeleted = false };
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = memberId, IsLeader = false });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));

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
                team.IsDeleted.Should().BeFalse();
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
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "l3_1@t.com", Role = "Member" });
                context.Users.Add(new User { UserId = memberAId, FullName = "Member A", Email = "l3_2@t.com", Role = "Member" });
                context.Users.Add(new User { UserId = memberBId, FullName = "Member B", Email = "l3_3@t.com", Role = "Member" });
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp", IsTeamOnly = true, RegistrationDeadline = DateTime.Now.AddDays(10) });
                
                var team = new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Alpha", Status = 1, IsDeleted = false };
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = memberAId, IsLeader = false });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = memberBId, IsLeader = false });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));

                // Act & Assert - Member A removes Member B
                Func<Task> act = async () => await service.RemoveMemberAsync(memberAId, teamId, memberBId);
                await act.Should().ThrowAsync<UnauthorizedAccessException>().WithMessage("*leader*");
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
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "l4_1@t.com", Role = "Member" });
                context.Users.Add(new User { UserId = memberId, FullName = "Member", Email = "l4_2@t.com", Role = "Member" });
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp", IsTeamOnly = true, RegistrationDeadline = DateTime.Now.AddDays(10) });
                
                var team = new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Alpha", Status = 1, IsDeleted = false };
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = memberId, IsLeader = false });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));

                // Act & Assert - Leader removes Self using RemoveMember
                Func<Task> act = async () => await service.RemoveMemberAsync(leaderId, teamId, leaderId);
                await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Leader cannot remove themselves*");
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
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "l5_1@t.com", Role = "Member" });
                context.Users.Add(new User { UserId = targetId, FullName = "Target", Email = "l5_2@t.com", Role = "Member" });
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp", IsTeamOnly = true, RegistrationDeadline = DateTime.Now.AddDays(10) });
                
                var team = new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Alpha", Status = 1, IsDeleted = false };
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));

                // Act & Assert
                Func<Task> act = async () => await service.RemoveMemberAsync(leaderId, teamId, targetId);
                await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("*not found in team*");
            }
        }

        [Fact]
        public async Task RemoveLeave_UTC_L06_LeaderSelf_Size1_Individual_ReturnsTaskCompleted()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var leaderId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "l6@t.com", Role = "Member" });
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp", IsTeamOnly = false, RegistrationDeadline = DateTime.Now.AddDays(10) }); // Individual
                
                var team = new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Alpha", Status = 1, IsDeleted = false };
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));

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
                team.IsDeleted.Should().BeTrue();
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
                context.Users.Add(new User { UserId = leaderId, FullName = "Leader", Email = "l7@t.com", Role = "Member" });
                context.Competitions.Add(new Competition { CompetitionId = compId, Title = "Comp", IsTeamOnly = true, RegistrationDeadline = DateTime.Now.AddDays(10) }); // Team Only
                
                var team = new Team { TeamId = teamId, CompetitionId = compId, TeamName = "Alpha", Status = 1, IsDeleted = false };
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = leaderId, IsLeader = true });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new NotificationRepository(context), new UserRepository(context));

                // Act & Assert
                Func<Task> act = async () => await service.LeaveTeamAsync(leaderId, teamId);
                await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*leader cannot leave*");
            }
        }
    }
}

