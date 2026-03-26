using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Bogus;
using licos_be.Constants;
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
            .RuleFor(u => u.Status, f => "Active")
            .RuleFor(u => u.CreatedAt, f => f.Date.Past(1));

        var users = userFaker.Generate(49);
        
        var explicitUserId = Guid.Parse("62748B75-B60B-4B5D-A962-60B05E95B00A");
        var explicitUser = await context.Users.FirstOrDefaultAsync(u => u.UserId == explicitUserId);
        
        if (explicitUser == null)
        {
            explicitUser = new User
            {
                UserId = explicitUserId,
                Email = "wibuneverdia@gmail.com",
                FullName = "Wibu Neverdia",
                AvatarUrl = "https://cloudflare-ipfs.com/ipfs/Qmd3W5DuhgHirLHGVixi6V76LhCkZUz6pnFt5AJBiyvHye/avatar/1.jpg",
                Status = "Active",
                CreatedAt = DateTime.UtcNow.AddDays(-10)
            };
            users.Insert(0, explicitUser);
            await context.Users.AddRangeAsync(users);
            await context.SaveChangesAsync();
        }
        else
        {
            // If explicit user exists, we still want to seed other users if table is empty or near empty
            if (await context.Users.CountAsync() < 10)
            {
                await context.Users.AddRangeAsync(users);
                await context.SaveChangesAsync();
            }
            users = await context.Users.ToListAsync();
        }

        // 2. Seed System Roles
        var rolesToSeed = new[]
        {
            new { Code = "Organizer", Name = "Competition Organizer" },
            new { Code = "Member", Name = "Competition Member" },
            new { Code = "Mentor", Name = "Competition Mentor" },
            new { Code = "Admin", Name = "System Administrator" }
        };

        foreach (var roleData in rolesToSeed)
        {
            var exists = await context.SystemRoles.AnyAsync(r => r.RoleCode == roleData.Code);
            if (!exists)
            {
                await context.SystemRoles.AddAsync(new SystemRole
                {
                    RoleId = Guid.NewGuid(),
                    RoleCode = roleData.Code,
                    RoleName = roleData.Name,
                    IsAssignable = true,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }
        await context.SaveChangesAsync();

        var organizerRole = await context.SystemRoles.FirstAsync(r => r.RoleCode == "Organizer");
        var mentorRole = await context.SystemRoles.FirstAsync(r => r.RoleCode == "Mentor");
        var memberRole = await context.SystemRoles.FirstAsync(r => r.RoleCode == "Member");

        // 3. Assign Roles to explicitUser
        var rolesToAssign = new[] { organizerRole.RoleId, mentorRole.RoleId };
        foreach (var roleId in rolesToAssign)
        {
            var hasRole = await context.UserSystemRoles.AnyAsync(r => r.UserId == explicitUserId && r.RoleId == roleId);
            if (!hasRole)
            {
                await context.UserSystemRoles.AddAsync(new UserSystemRole
                {
                    UserSystemRoleId = Guid.NewGuid(),
                    UserId = explicitUserId,
                    RoleId = roleId,
                    GrantedAt = DateTime.UtcNow,
                    GrantedByUserId = null,
                    IsActive = true
                });
            }
        }
        await context.SaveChangesAsync();

        // 4. Seed Competitions
        if (!await context.Competitions.AnyAsync())
        {
            var competitionTitles = new[]
            {
                "Global AI Innovation Challenge 2026",
                "Sustainable Future Hackathon",
                "Mobile UI/UX Design Sprint",
                "Cybersecurity Warriors CTF",
                "FinTech Disruptors Summit",
                "Cloud Architecture Excellence Award",
                "Open Source Contribution Month"
            };

            var compFaker = new Faker<Competition>()
                .RuleFor(c => c.CompetitionId, f => Guid.NewGuid())
                .RuleFor(c => c.CompetitionCode, f => f.Random.AlphaNumeric(8).ToUpper())
                .RuleFor(c => c.CreatedByUserId, f => f.PickRandom(users).UserId)
                .RuleFor(c => c.Title, f => f.PickRandom(competitionTitles))
                .RuleFor(c => c.Description, f => f.Lorem.Paragraphs(2))
                .RuleFor(c => c.StatusCode, f => f.PickRandom(new[] 
                { 
                    CompetitionStatusCode.Open, 
                    CompetitionStatusCode.Draft, 
                    CompetitionStatusCode.Grading,
                    CompetitionStatusCode.Paused 
                }))
                .RuleFor(c => c.ParticipationModeCode, f => f.PickRandom(ParticipationMode.Team, ParticipationMode.Any))
                .RuleFor(c => c.EvaluationModeCode, f => EvaluationMode.Judge)
                .RuleFor(c => c.OrganizerWeightPct, f => 70)
                .RuleFor(c => c.LikeWeightPct, f => 30)
                .RuleFor(c => c.MinTeamMembers, f => (byte)2)
                .RuleFor(c => c.MaxTeamMembers, f => (byte)5)
                .RuleFor(c => c.RegistrationOpenAt, f => f.Date.Past(1))
                .RuleFor(c => c.RegistrationCloseAt, f => f.Date.Soon(30))
                .RuleFor(c => c.SubmissionOpenAt, (f, c) => c.RegistrationOpenAt.AddDays(5))
                .RuleFor(c => c.SubmissionCloseAt, (f, c) => c.RegistrationCloseAt.AddDays(7))
                .RuleFor(c => c.CreatedAt, f => f.Date.Past(1))
                .RuleFor(c => c.UpdatedAt, f => DateTime.UtcNow);

            var competitions = compFaker.Generate(7);

            // Special Case: Team Competition (Open)
            competitions[0].CompetitionId = Guid.Parse("11111111-1111-1111-1111-111111111111");
            competitions[0].Title = "Startup Weekend: EdTech Edition";
            competitions[0].ParticipationModeCode = ParticipationMode.Team;
            competitions[0].StatusCode = CompetitionStatusCode.Open;
            competitions[0].RegistrationOpenAt = DateTime.UtcNow.AddDays(-5);
            competitions[0].RegistrationCloseAt = DateTime.UtcNow.AddDays(10);
            competitions[0].CreatedByUserId = explicitUserId; // Explicit user as organizer

            // Special Case: Grading Competition
            competitions[1].Title = "Clean Code Championship";
            competitions[1].StatusCode = CompetitionStatusCode.Grading;
            competitions[1].SubmissionCloseAt = DateTime.UtcNow.AddDays(-2);

            await context.Competitions.AddRangeAsync(competitions);
            await context.SaveChangesAsync();

            // 5. Seed Scoring Criteria for the Grading Competition
            var criteria = new List<ScoringCriterion>
            {
                new ScoringCriterion 
                { 
                    CriterionId = Guid.NewGuid(), 
                    CompetitionId = competitions[1].CompetitionId, 
                    CriterionCode = "CODE_QUALITY",
                    CriterionName = "Code Quality", 
                    WeightPct = 40.00m, 
                    MaxScore = 10, 
                    Description = "Readability, maintainability, and structure.",
                    SortOrder = 1,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new ScoringCriterion 
                { 
                    CriterionId = Guid.NewGuid(), 
                    CompetitionId = competitions[1].CompetitionId, 
                    CriterionCode = "INNOVATION",
                    CriterionName = "Innovation", 
                    WeightPct = 30.00m, 
                    MaxScore = 10, 
                    Description = "Novelty of the solution.",
                    SortOrder = 2,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new ScoringCriterion 
                { 
                    CriterionId = Guid.NewGuid(), 
                    CompetitionId = competitions[1].CompetitionId, 
                    CriterionCode = "EFFICIENCY",
                    CriterionName = "Efficiency", 
                    WeightPct = 30.00m, 
                    MaxScore = 10, 
                    Description = "Performance and resource usage.",
                    SortOrder = 3,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                }
            };
            await context.ScoringCriteria.AddRangeAsync(criteria);
            await context.SaveChangesAsync();

            // 6. Seed Teams and Members
            var teamComps = competitions.Where(c => c.ParticipationModeCode == ParticipationMode.Team).ToList();
            var teamFaker = new Faker<Team>()
                .RuleFor(t => t.TeamId, f => Guid.NewGuid())
                .RuleFor(t => t.TeamName, f => f.Company.CompanyName() + " " + f.PickRandom("Team", "Squad", "Group", "Collective"))
                .RuleFor(t => t.TeamDescription, f => f.Company.CatchPhrase())
                .RuleFor(t => t.Status, f => TeamStatusCode.Participating)
                .RuleFor(t => t.CreatedAt, f => f.Date.Recent(30))
                .RuleFor(t => t.UpdatedAt, f => DateTime.UtcNow);

            var teamInvites = new List<TeamInvite>();
            var teamMembers = new List<TeamMember>();
            var participants = new List<CompetitionParticipant>();

            foreach (var comp in teamComps)
            {
                var teamCount = new Random().Next(2, 4);
                var compTeams = teamFaker.Generate(teamCount);
                
                // Track users used in this specific competition to avoid duplicates
                var usedUserIds = new HashSet<Guid>();
                usedUserIds.Add(explicitUserId); // Avoid explicit user being picked randomly here

                foreach (var team in compTeams)
                {
                    team.CompetitionId = comp.CompetitionId;
                    await context.Teams.AddAsync(team);
                    await context.SaveChangesAsync();

                    // Every team needs members
                    var memberCount = new Random().Next(2, 5);
                    var eligibleUsers = users
                        .Where(u => !usedUserIds.Contains(u.UserId))
                        .OrderBy(x => Guid.NewGuid())
                        .Take(memberCount)
                        .ToList();
                    
                    for (int i = 0; i < eligibleUsers.Count; i++)
                    {
                        var user = eligibleUsers[i];
                        usedUserIds.Add(user.UserId); // Mark user as used for this competition
                        
                        var isLeader = (i == 0);

                        var member = new TeamMember
                        {
                            TeamId = team.TeamId,
                            UserId = user.UserId,
                            IsLeader = isLeader,
                            JoinedAt = team.CreatedAt.AddHours(new Random().Next(1, 48))
                        };
                        teamMembers.Add(member);

                        // Also add as competition participant
                        participants.Add(new CompetitionParticipant
                        {
                            ParticipantId = Guid.NewGuid(),
                            CompetitionId = comp.CompetitionId,
                            UserId = user.UserId,
                            RegistrationStatusCode = "REGISTERED",
                            RegisteredAt = member.JoinedAt,
                            CreatedAt = member.JoinedAt
                        });
                    }

                    // Add a pending invite for explicit user in one of the teams
                    if (comp.CompetitionId == competitions[0].CompetitionId && team == compTeams.First())
                    {
                        teamInvites.Add(new TeamInvite
                        {
                            InviteId = Guid.NewGuid(),
                            TeamId = team.TeamId,
                            ReceiverId = explicitUserId,
                            State = 0, // Pending
                            InvitedAt = DateTime.UtcNow.AddDays(-1)
                        });
                    }
                }
            }

            // 7. Seed Solo Participants for "ANY" competitions
            var soloComps = competitions.Where(c => c.ParticipationModeCode == ParticipationMode.Any).ToList();
            foreach (var comp in soloComps)
            {
                var participantCount = new Random().Next(5, 10);
                var selectedUsers = users.OrderBy(x => Guid.NewGuid()).Take(participantCount).ToList();
                
                foreach (var user in selectedUsers)
                {
                    participants.Add(new CompetitionParticipant
                    {
                        ParticipantId = Guid.NewGuid(),
                        CompetitionId = comp.CompetitionId,
                        UserId = user.UserId,
                        RegistrationStatusCode = "REGISTERED",
                        RegisteredAt = DateTime.UtcNow.AddDays(-new Random().Next(1, 10)),
                        CreatedAt = DateTime.UtcNow.AddDays(-10)
                    });
                }
            }

            await context.TeamMembers.AddRangeAsync(teamMembers);
            await context.TeamInvites.AddRangeAsync(teamInvites);
            
            // Final deduplication for safety
            var uniqueParticipants = participants
                .GroupBy(p => new { p.CompetitionId, p.UserId })
                .Select(g => g.First())
                .ToList();

            await context.CompetitionParticipants.AddRangeAsync(uniqueParticipants);
            await context.SaveChangesAsync();
        }
    }
}
