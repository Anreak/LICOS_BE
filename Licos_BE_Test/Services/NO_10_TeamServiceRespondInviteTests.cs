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
    public class NO_10_TeamServiceRespondInviteTests
    {
        private DbContextOptions<LicosDbContext> CreateNewContextOptions()
        {
            return new DbContextOptionsBuilder<LicosDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
                .Options;
        }

        [Fact]
        public async Task RespondInvite_UTC_R01_Accept_Draft_ReturnsTaskCompleted()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var targetUserId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(targetUserId, "Target User", "r1@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId)); // Accept won't hit min size
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 0);
                context.Teams.Add(team);
                context.TeamInvites.Add(new TeamInvite { TeamId = teamId, ReceiverId = targetUserId, State = 0 }); // Target is pending
                // Leader member to simulate a team
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = Guid.NewGuid(), IsLeader = true });
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);
                var dto = new RespondInviteDto { State = 1 }; // Accept

                // Act
                await service.RespondInviteAsync(targetUserId, teamId, dto);

                // Assert
                var member = await context.TeamMembers.FirstOrDefaultAsync(tm => tm.TeamId == teamId && tm.UserId == targetUserId);
                member.Should().NotBeNull();
                
                var invite = await context.TeamInvites.FirstOrDefaultAsync(ti => ti.TeamId == teamId && ti.ReceiverId == targetUserId);
                invite.State.Should().Be(1); // Accepted

                var team = await context.Teams.FindAsync(teamId);
                team.Status.Should().Be(0); // Still 0 (Draft)
            }
        }

        [Fact]
        public async Task RespondInvite_UTC_R02_Decline_ReturnsTaskCompleted()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var targetUserId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(targetUserId, "Target User", "r2@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId));
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 0);
                context.Teams.Add(team);
                context.TeamInvites.Add(new TeamInvite { TeamId = teamId, ReceiverId = targetUserId, State = 0 }); // Pending
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);
                var dto = new RespondInviteDto { State = 2 }; // Decline

                // Act
                await service.RespondInviteAsync(targetUserId, teamId, dto);

                // Assert
                var member = await context.TeamMembers.FirstOrDefaultAsync(tm => tm.TeamId == teamId && tm.UserId == targetUserId);
                member.Should().BeNull(); // Should not be created

                var invite = await context.TeamInvites.FirstOrDefaultAsync(ti => ti.TeamId == teamId && ti.ReceiverId == targetUserId);
                invite.Should().NotBeNull();
                invite.State.Should().Be(2); // Declined
            }
        }

        [Fact]
        public async Task RespondInvite_UTC_R03_DeadlinePassed_ThrowsInvalidOperationException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var targetUserId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(targetUserId, "Target User", "r4@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId, registrationCloseAt: DateTime.Now.AddDays(-1))); // Deadline passed
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 0);
                context.Teams.Add(team);
                context.TeamInvites.Add(new TeamInvite { TeamId = teamId, ReceiverId = targetUserId, State = 0 }); // Target is pending
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);
                var dto = new RespondInviteDto { State = 1 }; // Accept

                // Act & Assert
                Func<Task> act = async () => await service.RespondInviteAsync(targetUserId, teamId, dto);
                await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*kết thúc*");
            }
        }

        [Fact]
        public async Task RespondInvite_UTC_R04_NoPendingInvite_ThrowsInvalidOperationException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var targetUserId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(targetUserId, "Target User", "r5@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId));
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 0);
                context.Teams.Add(team);
                // No pending TeamInvite record for targetUserId
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);
                var dto = new RespondInviteDto { State = 1 }; // Accept

                // Act & Assert
                Func<Task> act = async () => await service.RespondInviteAsync(targetUserId, teamId, dto);
                await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*đang chờ*");
            }
        }

        [Fact]
        public async Task RespondInvite_UTC_R05_Accept_PromotesTeam_ReturnsTaskCompleted()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var targetUserId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(targetUserId, "Target User", "r6@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId, minTeamMembers: 2)); // Need 2 members for promotion
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 0);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = Guid.NewGuid(), IsLeader = true }); // Leader (1 accepted)
                context.TeamInvites.Add(new TeamInvite { TeamId = teamId, ReceiverId = targetUserId, State = 0 }); // Target is pending
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);
                var dto = new RespondInviteDto { State = 1 }; // Accept

                // Act
                await service.RespondInviteAsync(targetUserId, teamId, dto);

                // Assert
                var member = await context.TeamMembers.FirstOrDefaultAsync(tm => tm.TeamId == teamId && tm.UserId == targetUserId);
                member.Should().NotBeNull();
                
                var invite = await context.TeamInvites.FirstOrDefaultAsync(ti => ti.TeamId == teamId && ti.ReceiverId == targetUserId);
                invite.State.Should().Be(1); // Accepted

                var team = await context.Teams.FindAsync(teamId);
                team.Status.Should().Be(1); // Should be Promoted to Participating (1)
            }
        }

        [Fact]
        public async Task RespondInvite_UTC_R06_Accept_AlreadyInAnotherTeam_ThrowsInvalidOperationException()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var targetUserId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var otherTeamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(targetUserId, "Target User", "r7@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId));
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 0);
                context.Teams.Add(team);
                context.TeamInvites.Add(new TeamInvite { TeamId = teamId, ReceiverId = targetUserId, State = 0 }); // Pending invite here

                var otherTeam = TestEntityBuilder.MakeTeam(otherTeamId, compId, "Beta", 1);
                context.Teams.Add(otherTeam);
                context.TeamMembers.Add(new TeamMember { TeamId = otherTeamId, UserId = targetUserId }); // Already accepted in another team
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);
                var dto = new RespondInviteDto { State = 1 }; // Accept

                // Act & Assert
                Func<Task> act = async () => await service.RespondInviteAsync(targetUserId, teamId, dto);
                await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*thành viên của một đội khác*");
            }
        }

        [Fact]
        public async Task RespondInvite_UTC_R07_Accept_VoidsOtherPendingInvites()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var targetUserId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var otherTeamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(targetUserId, "Target User", "r8@t.com"));
                context.Competitions.Add(TestEntityBuilder.MakeCompetition(compId, registrationCloseAt: DateTime.Now.AddDays(10)));
                
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", 0);
                context.Teams.Add(team);
                context.TeamInvites.Add(new TeamInvite { TeamId = teamId, ReceiverId = targetUserId, State = 0 }); // Pending invite 1

                var otherTeam = TestEntityBuilder.MakeTeam(otherTeamId, compId, "Beta", 0);
                context.Teams.Add(otherTeam);
                context.TeamInvites.Add(new TeamInvite { TeamId = otherTeamId, ReceiverId = targetUserId, State = 0 }); // Pending invite 2
                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(new TeamRepository(context), new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object, new UserRepository(context), new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object, new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object, new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);
                var dto = new RespondInviteDto { State = 1 }; // Accept first invite

                // Act
                await service.RespondInviteAsync(targetUserId, teamId, dto);

                // Assert
                var firstInvite = await context.TeamInvites.FirstOrDefaultAsync(tm => tm.TeamId == teamId && tm.ReceiverId == targetUserId);
                firstInvite.State.Should().Be(1); // Accepted

                var secondInvite = await context.TeamInvites.FirstOrDefaultAsync(tm => tm.TeamId == otherTeamId && tm.ReceiverId == targetUserId);
                secondInvite.State.Should().Be(3); 
            }
        }

        [Fact]
        public async Task RespondInvite_UTC_R08_Accept_WhenMaxTeamsReached_SetsWaitlisted()
        {
            // Arrange
            var options = CreateNewContextOptions();
            var targetUserId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var otherLeaderId = Guid.NewGuid();
            var otherTeamId = Guid.NewGuid();
            var compId = Guid.NewGuid();

            using (var context = new LicosDbContext(options))
            {
                context.Users.Add(TestEntityBuilder.MakeUser(targetUserId, "Target User", "r9_target@t.com"));
                context.Users.Add(TestEntityBuilder.MakeUser(otherLeaderId, "Other Leader", "r9_leader@t.com"));

                var competition = TestEntityBuilder.MakeCompetition(compId, minTeamMembers: 2, registrationCloseAt: DateTime.Now.AddDays(10));
                competition.MaxTeams = 1;
                context.Competitions.Add(competition);

                // Team being accepted into (currently Draft with 1 member)
                var team = TestEntityBuilder.MakeTeam(teamId, compId, "Alpha", TeamStatusCode.Draft);
                context.Teams.Add(team);
                context.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = Guid.NewGuid(), IsLeader = true, JoinedAt = DateTime.UtcNow });
                context.TeamInvites.Add(new TeamInvite { TeamId = teamId, ReceiverId = targetUserId, State = 0, InvitedAt = DateTime.UtcNow });

                // Existing active team to fill MaxTeams
                var otherTeam = TestEntityBuilder.MakeTeam(otherTeamId, compId, "Beta", TeamStatusCode.Participating);
                context.Teams.Add(otherTeam);
                context.TeamMembers.Add(new TeamMember { TeamId = otherTeamId, UserId = otherLeaderId, IsLeader = true, JoinedAt = DateTime.UtcNow });

                context.SaveChanges();
            }

            using (var context = new LicosDbContext(options))
            {
                var service = new TeamService(
                    new TeamRepository(context),
                    new Moq.Mock<licos_be.Interfaces.IServices.INotificationService>().Object,
                    new UserRepository(context),
                    new Moq.Mock<licos_be.Interfaces.Services.IParticipantService>().Object,
                    new Moq.Mock<licos_be.Interfaces.Repositories.IParticipantRepository>().Object,
                    new Moq.Mock<licos_be.Interfaces.IServices.IChatService>().Object);

                var dto = new RespondInviteDto { State = 1 }; // Accept

                // Act
                await service.RespondInviteAsync(targetUserId, teamId, dto);

                // Assert
                var invite = await context.TeamInvites.FirstOrDefaultAsync(ti => ti.TeamId == teamId && ti.ReceiverId == targetUserId);
                invite.Should().NotBeNull();
                invite.State.Should().Be(1);

                var member = await context.TeamMembers.FirstOrDefaultAsync(tm => tm.TeamId == teamId && tm.UserId == targetUserId);
                member.Should().NotBeNull();

                var updatedTeam = await context.Teams.FindAsync(teamId);
                updatedTeam.Should().NotBeNull();
                updatedTeam.Status.Should().Be(TeamStatusCode.Waitlisted);
            }
        }
    }
}





