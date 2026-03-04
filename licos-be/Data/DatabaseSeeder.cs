using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Bogus;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(LicosDbContext context)
    {
        // 1. Generate Users
        var userFaker = new Faker<User>()
            .RuleFor(u => u.UserId, f => Guid.NewGuid())
            .RuleFor(u => u.Email, f => f.Internet.Email())
            .RuleFor(u => u.FullName, f => f.Name.FullName())
            .RuleFor(u => u.AvatarUrl, f => f.Internet.Avatar())
            .RuleFor(u => u.PhoneNumber, f => f.Phone.PhoneNumber("##########"))
            .RuleFor(u => u.Status, f => "Active")
            .RuleFor(u => u.CreatedAt, f => f.Date.Past(1));

        var users = userFaker.Generate(49);
        
        var explicitUserId = Guid.Parse("62748B75-B60B-4B5D-A962-60B05E95B00A");
        var explicitUser = new User
        {
            UserId = explicitUserId,
            Email = "wibuneverdia@gmail.com",
            FullName = "Wibu Neverdia",
            AvatarUrl = "https://cloudflare-ipfs.com/ipfs/Qmd3W5DuhgHirLHGVixi6V76LhCkZUz6pnFt5AJBiyvHye/avatar/1.jpg",
            PhoneNumber = "1234567890",
            Status = "Active",
            CreatedAt = DateTime.UtcNow.AddDays(-10)
        };
        users.Insert(0, explicitUser);
        await context.Users.AddRangeAsync(users);
        await context.SaveChangesAsync();

        // 2. Generate Competitions
        var compFaker = new Faker<Competition>()
            .RuleFor(c => c.CompetitionId, f => Guid.NewGuid())
            .RuleFor(c => c.OrganizerId, f => f.PickRandom(users).UserId)
            .RuleFor(c => c.Title, f => f.Company.CatchPhrase())
            .RuleFor(c => c.Description, f => f.Lorem.Paragraph())
            .RuleFor(c => c.Status, f => f.PickRandom(new[] { "Open", "Draft" }))
            .RuleFor(c => c.IsTeamOnly, f => f.Random.Bool(0.6f))
            .RuleFor(c => c.MinTeamSize, f => f.Random.Int(2, 3))
            .RuleFor(c => c.MaxTeamSize, f => f.Random.Int(4, 5))
            .RuleFor(c => c.MaxTeams, f => f.Random.Int(10, 20))
            .RuleFor(c => c.RegistrationDeadline, f => f.Date.Future(1))
            .RuleFor(c => c.StartDate, (f, c) => c.RegistrationDeadline?.AddDays(f.Random.Int(1, 5)))
            .RuleFor(c => c.EndDate, (f, c) => c.StartDate?.AddDays(f.Random.Int(5, 14)))
            .RuleFor(c => c.CreatedAt, f => f.Date.Past(1));

        var competitions = compFaker.Generate(5);
        // Ensure at least one is TeamOnly and Open
        competitions[0].CompetitionId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        competitions[0].IsTeamOnly = true;
        competitions[0].Status = "Open";

        await context.Competitions.AddRangeAsync(competitions);
        await context.SaveChangesAsync();

        // 3. Generate Teams and Members
        var teamComps = competitions.Where(c => c.IsTeamOnly == true).ToList();
        if (teamComps.Any())
        {
            var teamFaker = new Faker<Team>()
                .RuleFor(t => t.TeamId, f => Guid.NewGuid())
                .RuleFor(t => t.CompetitionId, f => f.PickRandom(teamComps).CompetitionId)
                .RuleFor(t => t.TeamName, f => f.Company.CompanyName())
                .RuleFor(t => t.JoinCode, f => f.Random.String2(6, "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789"))
                .RuleFor(t => t.Description, f => f.Lorem.Sentence())
                .RuleFor(t => t.Status, f => (byte)0) // 0=Draft initially
                .RuleFor(t => t.CreatedAt, f => f.Date.Recent(30))
                .RuleFor(t => t.IsDeleted, f => false);

            var teams = teamFaker.Generate(10);
            await context.Teams.AddRangeAsync(teams);
            await context.SaveChangesAsync();

            // 4. Generate Team Members and Invites
            var teamInvites = new List<TeamInvite>();
            var teamMembers = new List<TeamMember>();
            
            foreach (var team in teams)
            {
                var comp = teamComps.First(c => c.CompetitionId == team.CompetitionId);
                var minSize = comp.MinTeamSize ?? 1;
                var maxSize = comp.MaxTeamSize ?? 5;
                
                var faker = new Bogus.Faker();
                int memberCount = faker.Random.Int(1, maxSize);
                var eligibleUsers = users.Where(u => u.UserId != explicitUserId).ToList();
                var selectedUsers = faker.PickRandom(eligibleUsers, Math.Min(memberCount, eligibleUsers.Count)).ToList();
                
                for (int i = 0; i < selectedUsers.Count; i++)
                {
                    var user = selectedUsers[i];
                    bool isLeader = (i == 0); // First user is leader
                    
                    // Simulate Invite
                    var invite = new TeamInvite
                    {
                        InviteId = Guid.NewGuid(),
                        TeamId = team.TeamId,
                        ReceiverId = user.UserId,
                        State = 1, // 1 = Accepted
                        InvitedAt = faker.Date.Past(1, team.CreatedAt ?? DateTime.Now)
                    };
                    teamInvites.Add(invite);
                    
                    // Add as Member
                    var member = new TeamMember
                    {
                        TeamId = team.TeamId,
                        UserId = user.UserId,
                        IsLeader = isLeader,
                        JoinedAt = invite.InvitedAt.AddHours(faker.Random.Int(1, 48))
                    };
                    teamMembers.Add(member);
                }

                // Check if min team size is reached
                if (memberCount >= minSize)
                {
                    team.Status = 1; // 1 = Participating
                }
                
                // Add some pending invites for random users not in the team
                var uninvitedUsers = users.Except(selectedUsers).ToList();
                int pendingCount = faker.Random.Int(0, 3);
                var pendingUsers = faker.PickRandom(uninvitedUsers, Math.Min(pendingCount, uninvitedUsers.Count)).ToList();
                
                foreach (var pUser in pendingUsers)
                {
                    var pInvite = new TeamInvite
                    {
                        InviteId = Guid.NewGuid(),
                        TeamId = team.TeamId,
                        ReceiverId = pUser.UserId,
                        State = 0, // 0 = Pending
                        InvitedAt = faker.Date.Recent(7)
                    };
                    teamInvites.Add(pInvite);
                }
            }
            
            // 5. Explicit invites for wibuneverdia in ALL competitions that allow teams
            foreach (var comp in teamComps)
            {
                var compTeam = teams.FirstOrDefault(t => t.CompetitionId == comp.CompetitionId);
                if (compTeam != null)
                {
                    // Avoid duplicating an invite if Bogus already picked this user, which could happen
                    var alreadyInvited = teamInvites.Any(ti => ti.TeamId == compTeam.TeamId && ti.ReceiverId == explicitUserId);
                    var alreadyMember = teamMembers.Any(tm => tm.TeamId == compTeam.TeamId && tm.UserId == explicitUserId);
                    
                    if (!alreadyInvited && !alreadyMember)
                    {
                        teamInvites.Add(new TeamInvite
                        {
                            InviteId = Guid.NewGuid(),
                            TeamId = compTeam.TeamId,
                            ReceiverId = explicitUserId,
                            State = 0, // Pending
                            InvitedAt = DateTime.UtcNow.AddDays(-1)
                        });
                    }
                    else if (alreadyInvited)
                    {
                        // Ensure it's not in accepted state per user requirements
                        var existingInvite = teamInvites.First(ti => ti.TeamId == compTeam.TeamId && ti.ReceiverId == explicitUserId);
                        existingInvite.State = 0; // Force it to Pending
                    }
                }
            }
            
            await context.TeamInvites.AddRangeAsync(teamInvites);
            await context.TeamMembers.AddRangeAsync(teamMembers);
            await context.SaveChangesAsync();
        }
    }
}
