using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using licos_be.Models;
using licos_be.Constants;

namespace licos_be.Data
{
    public static class DatabaseSeeder
    {
        public static async Task SeedAsync(LicosDbContext dbContext, IConfiguration configuration)
        {
            // 1. Roles & Users (Fundamental)
            var systemRoles = GetSystemRoles();
            if (!await dbContext.SystemRoles.AnyAsync()) { await dbContext.SystemRoles.AddRangeAsync(systemRoles); await dbContext.SaveChangesAsync(); }

            var users = GetUsers(configuration);
            if (!await dbContext.Users.AnyAsync()) { await dbContext.Users.AddRangeAsync(users); await dbContext.SaveChangesAsync(); }

            var userRoles = GetUserRoles();
            if (!await dbContext.UserSystemRoles.AnyAsync()) { await dbContext.UserSystemRoles.AddRangeAsync(userRoles); await dbContext.SaveChangesAsync(); }

            // 2. Competitions (Basis for most other entities)
            var competitions = GetCompetitions();
            // Store original banner IDs to update later, add comps with null banners first to break circular dependency
            var bannerMap = competitions.Where(c => c.BannerId != null).ToDictionary(c => c.CompetitionId, c => c.BannerId);
            foreach (var c in competitions) c.BannerId = null; 

            if (!await dbContext.Competitions.AnyAsync()) { await dbContext.Competitions.AddRangeAsync(competitions); await dbContext.SaveChangesAsync(); }
            
            // 3. Templates (Basis for certificates)
            var templates = GetCertificateTemplates();
            if (!await dbContext.CertificateTemplates.AnyAsync()) { await dbContext.CertificateTemplates.AddRangeAsync(templates); await dbContext.SaveChangesAsync(); }
            
            var fields = GetCertTemplateFields();
            if (!await dbContext.CertTemplateFields.AnyAsync()) { await dbContext.CertTemplateFields.AddRangeAsync(fields); await dbContext.SaveChangesAsync(); }

            // 4. Media (Parent of Competition Banner)
            var media = GetMedia();
            if (!await dbContext.Media.AnyAsync()) { await dbContext.Media.AddRangeAsync(media); await dbContext.SaveChangesAsync(); }

            // 4b. Post-update Competition Banners
            var dbComps = await dbContext.Competitions.Where(c => bannerMap.Keys.Contains(c.CompetitionId)).ToListAsync();
            foreach (var dbComp in dbComps) { dbComp.BannerId = bannerMap[dbComp.CompetitionId]; }
            await dbContext.SaveChangesAsync();

            var criteria = GetScoringCriteria();
            if (!await dbContext.ScoringCriteria.AnyAsync()) { await dbContext.ScoringCriteria.AddRangeAsync(criteria); await dbContext.SaveChangesAsync(); }

            var prizes = GetPrizes();
            if (!await dbContext.Prizes.AnyAsync()) { await dbContext.Prizes.AddRangeAsync(prizes); await dbContext.SaveChangesAsync(); }

            var teams = GetTeams();
            if (!await dbContext.Teams.AnyAsync()) { await dbContext.Teams.AddRangeAsync(teams); await dbContext.SaveChangesAsync(); }
            
            var teamMembers = GetTeamMembers();
            if (!await dbContext.TeamMembers.AnyAsync()) { await dbContext.TeamMembers.AddRangeAsync(teamMembers); await dbContext.SaveChangesAsync(); }

            var teamInvites = GetTeamInvites();
            if (!await dbContext.TeamInvites.AnyAsync()) { await dbContext.TeamInvites.AddRangeAsync(teamInvites); await dbContext.SaveChangesAsync(); }

            var participants = GetCompetitionParticipants();
            if (!await dbContext.CompetitionParticipants.AnyAsync()) { await dbContext.CompetitionParticipants.AddRangeAsync(participants); await dbContext.SaveChangesAsync(); }

            var comments = GetCompetitionComments();
            if (!await dbContext.CompetitionComments.AnyAsync()) { await dbContext.CompetitionComments.AddRangeAsync(comments); await dbContext.SaveChangesAsync(); }

            // 5. Submissions
            var submissions = GetSubmissions();
            if (!await dbContext.Submissions.AnyAsync()) { await dbContext.Submissions.AddRangeAsync(submissions); await dbContext.SaveChangesAsync(); }

            var versions = GetSubmissionVersions();
            if (!await dbContext.SubmissionVersions.AnyAsync()) { await dbContext.SubmissionVersions.AddRangeAsync(versions); await dbContext.SaveChangesAsync(); }

            var likes = GetSubmissionLikes();
            if (!await dbContext.SubmissionLikes.AnyAsync()) { await dbContext.SubmissionLikes.AddRangeAsync(likes); await dbContext.SaveChangesAsync(); }

            // 6. Judging
            var sheets = GetJudgeScoreSheets();
            if (!await dbContext.JudgeScoreSheets.AnyAsync()) { await dbContext.JudgeScoreSheets.AddRangeAsync(sheets); await dbContext.SaveChangesAsync(); }

            var items = GetJudgeScoreItems();
            if (!await dbContext.JudgeScoreItems.AnyAsync()) { await dbContext.JudgeScoreItems.AddRangeAsync(items); await dbContext.SaveChangesAsync(); }

            var scores = GetOfficialScores();
            if (!await dbContext.OfficialScores.AnyAsync()) { await dbContext.OfficialScores.AddRangeAsync(scores); await dbContext.SaveChangesAsync(); }

            // 7. Communication
            var conversations = GetConversations();
            if (!await dbContext.Conversations.AnyAsync()) { await dbContext.Conversations.AddRangeAsync(conversations); await dbContext.SaveChangesAsync(); }
            
            var cParticipants = GetConversationParticipants();
            if (!await dbContext.ConversationParticipants.AnyAsync()) { await dbContext.ConversationParticipants.AddRangeAsync(cParticipants); await dbContext.SaveChangesAsync(); }
            
            var messages = GetMessages();
            if (!await dbContext.Messages.AnyAsync()) { await dbContext.Messages.AddRangeAsync(messages); await dbContext.SaveChangesAsync(); }
            
            // 8. Appeals
            var appeals = GetAppealCases();
            if (!await dbContext.AppealCases.AnyAsync()) { await dbContext.AppealCases.AddRangeAsync(appeals); await dbContext.SaveChangesAsync(); }

            var appealEvents = GetAppealEvents();
            if (!await dbContext.AppealEvents.AnyAsync()) { await dbContext.AppealEvents.AddRangeAsync(appealEvents); await dbContext.SaveChangesAsync(); }

            // 9. Prizes & Awards logic
            var rewards = GetPrizeRewards();
            if (!await dbContext.PrizeRewards.AnyAsync()) { await dbContext.PrizeRewards.AddRangeAsync(rewards); await dbContext.SaveChangesAsync(); }

            var awards = GetPrizeAwards();
            if (!await dbContext.PrizeAwards.AnyAsync()) { await dbContext.PrizeAwards.AddRangeAsync(awards); await dbContext.SaveChangesAsync(); }

            var certs = GetIssuedCertificates();
            if (!await dbContext.IssuedCertificates.AnyAsync()) { await dbContext.IssuedCertificates.AddRangeAsync(certs); await dbContext.SaveChangesAsync(); }

            // 10. Audit & Notifications
            var notifs = GetNotifications();
            if (!await dbContext.Notifications.AnyAsync()) { await dbContext.Notifications.AddRangeAsync(notifs); await dbContext.SaveChangesAsync(); }

            var posts = GetPublicPosts();
            if (!await dbContext.PublicPosts.AnyAsync()) { await dbContext.PublicPosts.AddRangeAsync(posts); await dbContext.SaveChangesAsync(); }

            var logs = GetAuditLogs();
            if (!await dbContext.AuditLogs.AnyAsync()) { await dbContext.AuditLogs.AddRangeAsync(logs); await dbContext.SaveChangesAsync(); }
        }

        public static readonly Guid AdminRoleId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        public static readonly Guid OrganizerRoleId = Guid.Parse("00000000-0000-0000-0000-000000000002");
        public static readonly Guid MentorRoleId = Guid.Parse("00000000-0000-0000-0000-000000000003");
        public static readonly Guid MemberRoleId = Guid.Parse("00000000-0000-0000-0000-000000000004");

        public static readonly Guid explicitUser = Guid.Parse("10000000-0000-0000-0000-000000000001");
        public static readonly Guid memberUser1 = Guid.Parse("10000000-0000-0000-0000-000000000002");
        public static readonly Guid memberUser2 = Guid.Parse("10000000-0000-0000-0000-000000000003");
        public static readonly Guid memberUser3 = Guid.Parse("10000000-0000-0000-0000-000000000004");
        public static readonly Guid memberUser4 = Guid.Parse("10000000-0000-0000-0000-000000000005");
        public static readonly Guid memberUser5 = Guid.Parse("10000000-0000-0000-0000-000000000006");
        public static readonly Guid mentorUser = Guid.Parse("10000000-0000-0000-0000-000000000007");
        public static readonly Guid organizerUser = Guid.Parse("10000000-0000-0000-0000-000000000008");
        public static readonly Guid bannedUser = Guid.Parse("10000000-0000-0000-0000-000000000009");
        public static readonly Guid pendingUser = Guid.Parse("10000000-0000-0000-0000-000000000010");
        public static readonly Guid invitedUser = Guid.Parse("10000000-0000-0000-0000-000000000011");
        public static readonly Guid randomUser0 = Guid.Parse("10000000-0000-0000-0000-000000000012");
        public static readonly Guid randomUser1 = Guid.Parse("10000000-0000-0000-0000-000000000013");
        public static readonly Guid randomUser2 = Guid.Parse("10000000-0000-0000-0000-000000000014");
        public static readonly Guid randomUser3 = Guid.Parse("10000000-0000-0000-0000-000000000015");
        public static readonly Guid randomUser4 = Guid.Parse("10000000-0000-0000-0000-000000000016");
        public static readonly Guid randomUser5 = Guid.Parse("10000000-0000-0000-0000-000000000017");
        public static readonly Guid randomUser6 = Guid.Parse("10000000-0000-0000-0000-000000000018");
        public static readonly Guid randomUser7 = Guid.Parse("10000000-0000-0000-0000-000000000019");
        public static readonly Guid randomUser8 = Guid.Parse("10000000-0000-0000-0000-000000000020");
        public static readonly Guid randomUser9 = Guid.Parse("10000000-0000-0000-0000-000000000021");
        public static readonly Guid multiRoleUser = Guid.Parse("10000000-0000-0000-0000-000000000022");
        
        public static readonly Guid compOpenTeam = Guid.Parse("20000000-0000-0000-0000-000000000001");
        public static readonly Guid compOpenIndividual = Guid.Parse("20000000-0000-0000-0000-000000000002");
        public static readonly Guid compGrading = Guid.Parse("20000000-0000-0000-0000-000000000003");
        public static readonly Guid compFinalized = Guid.Parse("20000000-0000-0000-0000-000000000004");
        public static readonly Guid compVoting = Guid.Parse("20000000-0000-0000-0000-000000000005");
        public static readonly Guid compVotingClosed = Guid.Parse("20000000-0000-0000-0000-000000000006");
        public static readonly Guid compPaused = Guid.Parse("20000000-0000-0000-0000-000000000007");
        public static readonly Guid compDraft = Guid.Parse("20000000-0000-0000-0000-000000000008");
        public static readonly Guid compClosed = Guid.Parse("20000000-0000-0000-0000-000000000009");
        public static readonly Guid compCancelled = Guid.Parse("20000000-0000-0000-0000-000000000010");

        public static readonly Guid teamAlpha = Guid.Parse("30000000-0000-0000-0000-000000000001");
        public static readonly Guid teamBeta = Guid.Parse("30000000-0000-0000-0000-000000000002");
        public static readonly Guid teamGrading = Guid.Parse("30000000-0000-0000-0000-000000000003");
        public static readonly Guid teamMinSize = Guid.Parse("30000000-0000-0000-0000-000000000004");
        public static readonly Guid teamDeleted = Guid.Parse("30000000-0000-0000-0000-000000000005");
        public static readonly Guid teamDraft = Guid.Parse("30000000-0000-0000-0000-000000000006");

        public static readonly Guid subGrading1 = Guid.Parse("40000000-0000-0000-0000-000000000001");
        public static readonly Guid subGrading2 = Guid.Parse("40000000-0000-0000-0000-000000000002");
        public static readonly Guid subGrading3 = Guid.Parse("40000000-0000-0000-0000-000000000003");
        public static readonly Guid subFinalized1 = Guid.Parse("40000000-0000-0000-0000-000000000004");
        public static readonly Guid subFinalized2 = Guid.Parse("40000000-0000-0000-0000-000000000005");
        public static readonly Guid subVoting1 = Guid.Parse("40000000-0000-0000-0000-000000000006");
        public static readonly Guid subVoting2 = Guid.Parse("40000000-0000-0000-0000-000000000007");
        public static readonly Guid subOpenIndividual = Guid.Parse("40000000-0000-0000-0000-000000000008");

        public static readonly Guid subVersionGrading1 = Guid.Parse("D0000000-0000-0000-0000-000000000001");
        public static readonly Guid subVersionFinalized1 = Guid.Parse("D0000000-0000-0000-0000-000000000002");
        public static readonly Guid subVersionVoting1 = Guid.Parse("D0000000-0000-0000-0000-000000000003");

        public static readonly Guid critTech = Guid.Parse("C0000000-0000-0000-0000-000000000001");
        public static readonly Guid critPresent = Guid.Parse("C0000000-0000-0000-0000-000000000002");
        public static readonly Guid critOriginal = Guid.Parse("C0000000-0000-0000-0000-000000000003");
        public static readonly Guid critImpact = Guid.Parse("C0000000-0000-0000-0000-000000000004");

        public static readonly Guid prizeGrand = Guid.Parse("E0000000-0000-0000-0000-000000000001");
        public static readonly Guid prizeRunnerUp = Guid.Parse("E0000000-0000-0000-0000-000000000002");

        public static readonly Guid partOpenTeam1 = Guid.Parse("B0000000-0000-0000-0000-000000000001");
        public static readonly Guid partOpenTeam2 = Guid.Parse("B0000000-0000-0000-0000-000000000002");
        public static readonly Guid partGrading1 = Guid.Parse("B0000000-0000-0000-0000-000000000003");
        public static readonly Guid partGrading2 = Guid.Parse("B0000000-0000-0000-0000-000000000004");
        public static readonly Guid partGrading3 = Guid.Parse("B0000000-0000-0000-0000-000000000005");
        public static readonly Guid partFinalized1 = Guid.Parse("B0000000-0000-0000-0000-000000000006");
        public static readonly Guid partVoting1 = Guid.Parse("B0000000-0000-0000-0000-000000000007");
        public static readonly Guid partClosed1 = Guid.Parse("B0000000-0000-0000-0000-000000000008");

        public static readonly Guid certTemplateId1 = Guid.Parse("A0000000-0000-0000-0000-000000000001");

        private static List<SystemRole> GetSystemRoles() => new()
        {
            new SystemRole { RoleId = AdminRoleId, RoleName = "Admin", RoleCode = "ADMIN", IsAssignable = false },
            new SystemRole { RoleId = OrganizerRoleId, RoleName = "Organizer", RoleCode = "ORGANIZER", IsAssignable = true },
            new SystemRole { RoleId = MentorRoleId, RoleName = "Mentor", RoleCode = "MENTOR", IsAssignable = true },
            new SystemRole { RoleId = MemberRoleId, RoleName = "Member", RoleCode = "MEMBER", IsAssignable = true }
        };

        private static List<User> GetUsers(IConfiguration config) => new()
        {
            new User { UserId = explicitUser, Email = config["SeedData:AdminEmail"] ?? "admin@licos.com", FullName = "Admin Account", Status = "ACTIVE", CreatedAt = DateTime.UtcNow },
            new User { UserId = memberUser1, Email = config["SeedData:Member1Email"] ?? "member1@test.com", FullName = "Member Alpha", Status = "ACTIVE", CreatedAt = DateTime.UtcNow },
            new User { UserId = memberUser2, Email = config["SeedData:Member2Email"] ?? "member2@test.com", FullName = "Member Beta", Status = "ACTIVE", CreatedAt = DateTime.UtcNow },
            new User { UserId = memberUser3, Email = "member.gamma@test.com", FullName = "Member Gamma", Status = "ACTIVE", CreatedAt = DateTime.UtcNow },
            new User { UserId = memberUser4, Email = "member.delta@test.com", FullName = "Member Delta", Status = "ACTIVE", CreatedAt = DateTime.UtcNow },
            new User { UserId = memberUser5, Email = "member.epsilon@test.com", FullName = "Member Epsilon", Status = "ACTIVE", CreatedAt = DateTime.UtcNow },
            new User { UserId = mentorUser, Email = config["SeedData:MentorEmail"] ?? "mentor@test.com", FullName = "Mentor Prime", Status = "ACTIVE", CreatedAt = DateTime.UtcNow },
            new User { UserId = organizerUser, Email = config["SeedData:OrganizerEmail"] ?? "organizer@test.com", FullName = "Orga Chief", Status = "ACTIVE", CreatedAt = DateTime.UtcNow },
            new User { UserId = bannedUser, Email = "banned@test.com", FullName = "Banned Person", Status = "PROHIBITED", CreatedAt = DateTime.UtcNow },
            new User { UserId = pendingUser, Email = "pending@test.com", FullName = "Pending Person", Status = "PENDING", CreatedAt = DateTime.UtcNow },
            new User { UserId = invitedUser, Email = "invited@test.com", FullName = "Invited Person", Status = "ACTIVE", CreatedAt = DateTime.UtcNow },
            new User { UserId = randomUser0, Email = "random0@test.com", FullName = "Random User 0", Status = "ACTIVE", CreatedAt = DateTime.UtcNow },
            new User { UserId = randomUser1, Email = "random1@test.com", FullName = "Random User 1", Status = "ACTIVE", CreatedAt = DateTime.UtcNow },
            new User { UserId = randomUser2, Email = "random2@test.com", FullName = "Random User 2", Status = "ACTIVE", CreatedAt = DateTime.UtcNow },
            new User { UserId = randomUser3, Email = "random3@test.com", FullName = "Random User 3", Status = "ACTIVE", CreatedAt = DateTime.UtcNow },
            new User { UserId = randomUser4, Email = "random4@test.com", FullName = "Random User 4", Status = "ACTIVE", CreatedAt = DateTime.UtcNow },
            new User { UserId = randomUser5, Email = "random5@test.com", FullName = "Random User 5", Status = "ACTIVE", CreatedAt = DateTime.UtcNow },
            new User { UserId = randomUser6, Email = "random6@test.com", FullName = "Random User 6", Status = "ACTIVE", CreatedAt = DateTime.UtcNow },
            new User { UserId = randomUser7, Email = "random7@test.com", FullName = "Random User 7", Status = "ACTIVE", CreatedAt = DateTime.UtcNow },
            new User { UserId = randomUser8, Email = "random8@test.com", FullName = "Random User 8", Status = "ACTIVE", CreatedAt = DateTime.UtcNow },
            new User { UserId = randomUser9, Email = "random9@test.com", FullName = "Random User 9", Status = "ACTIVE", CreatedAt = DateTime.UtcNow },
            new User { UserId = multiRoleUser, Email = config["SeedData:MultiRoleEmail"] ?? "multi_role@test.com", FullName = "Multi Role Account", Status = "ACTIVE", CreatedAt = DateTime.UtcNow }
        };

        private static List<UserSystemRole> GetUserRoles() => new()
        {
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = explicitUser, RoleId = AdminRoleId, GrantedAt = DateTime.UtcNow, IsActive = true },
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = mentorUser, RoleId = MentorRoleId, GrantedAt = DateTime.UtcNow, IsActive = true },
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = organizerUser, RoleId = OrganizerRoleId, GrantedAt = DateTime.UtcNow, IsActive = true },
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = memberUser1, RoleId = MemberRoleId, GrantedAt = DateTime.UtcNow, IsActive = true },
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = memberUser2, RoleId = MemberRoleId, GrantedAt = DateTime.UtcNow, IsActive = true },
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = multiRoleUser, RoleId = AdminRoleId, GrantedAt = DateTime.UtcNow, IsActive = true },
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = multiRoleUser, RoleId = MentorRoleId, GrantedAt = DateTime.UtcNow, IsActive = true },
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = multiRoleUser, RoleId = OrganizerRoleId, GrantedAt = DateTime.UtcNow, IsActive = true },
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = multiRoleUser, RoleId = MemberRoleId, GrantedAt = DateTime.UtcNow, IsActive = true }
        };

        private static List<Competition> GetCompetitions() => new()
        {
            new Competition { CompetitionId = compOpenTeam, CompetitionCode = "COMP01", Title = "Startup Weekend: EdTech", MinTeamMembers = 2, MaxTeamMembers = 10, RegistrationOpenAt = DateTime.UtcNow.AddDays(-5), RegistrationCloseAt = DateTime.UtcNow.AddDays(5), SubmissionOpenAt = DateTime.UtcNow.AddDays(6), SubmissionCloseAt = DateTime.UtcNow.AddDays(10), StatusCode = CompetitionStatusCode.Open, ParticipationModeCode = "TEAM", EvaluationModeCode = "JUDGE", CreatedByUserId = organizerUser, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow, BannerId = Guid.Parse("90000000-0000-0000-0000-000000000001") },
            new Competition { CompetitionId = compOpenIndividual, CompetitionCode = "COMP02", Title = "AI Innovation Challenge", MinTeamMembers = 1, MaxTeamMembers = 1, RegistrationOpenAt = DateTime.UtcNow.AddDays(-5), RegistrationCloseAt = DateTime.UtcNow.AddDays(5), SubmissionOpenAt = DateTime.UtcNow.AddDays(6), SubmissionCloseAt = DateTime.UtcNow.AddDays(10), StatusCode = CompetitionStatusCode.Open, ParticipationModeCode = "ANY", EvaluationModeCode = "HYBRID", CreatedByUserId = organizerUser, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Competition { CompetitionId = compGrading, CompetitionCode = "COMP03", Title = "Clean Code Championship", MinTeamMembers = 1, MaxTeamMembers = 4, RegistrationOpenAt = DateTime.UtcNow.AddDays(-20), RegistrationCloseAt = DateTime.UtcNow.AddDays(-10), SubmissionOpenAt = DateTime.UtcNow.AddDays(-9), SubmissionCloseAt = DateTime.UtcNow.AddDays(-1), StatusCode = CompetitionStatusCode.StatusScored, ParticipationModeCode = "TEAM", EvaluationModeCode = "JUDGE", CreatedByUserId = organizerUser, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Competition { CompetitionId = compFinalized, CompetitionCode = "COMP04", Title = "FinTech Awards 2025", MinTeamMembers = 1, MaxTeamMembers = 4, RegistrationOpenAt = DateTime.UtcNow.AddDays(-30), RegistrationCloseAt = DateTime.UtcNow.AddDays(-20), SubmissionOpenAt = DateTime.UtcNow.AddDays(-19), SubmissionCloseAt = DateTime.UtcNow.AddDays(-10), ResultsPublishedAt = DateTime.UtcNow.AddDays(-1), StatusCode = CompetitionStatusCode.Finalized, ParticipationModeCode = "ANY", EvaluationModeCode = "JUDGE", CreatedByUserId = organizerUser, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Competition { CompetitionId = compVoting, CompetitionCode = "COMP05", Title = "UI/UX Design Sprint", MinTeamMembers = 1, MaxTeamMembers = 1, RegistrationOpenAt = DateTime.UtcNow.AddDays(-20), RegistrationCloseAt = DateTime.UtcNow.AddDays(-10), SubmissionOpenAt = DateTime.UtcNow.AddDays(-9), SubmissionCloseAt = DateTime.UtcNow.AddDays(-5), VotingOpenAt = DateTime.UtcNow.AddDays(-4), VotingCloseAt = DateTime.UtcNow.AddDays(5), StatusCode = CompetitionStatusCode.Voting, ParticipationModeCode = "ANY", EvaluationModeCode = "PUBLIC", CreatedByUserId = organizerUser, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Competition { CompetitionId = compVotingClosed, CompetitionCode = "COMP06", Title = "Cybersecurity CTF", MinTeamMembers = 2, MaxTeamMembers = 4, RegistrationOpenAt = DateTime.UtcNow.AddDays(-30), RegistrationCloseAt = DateTime.UtcNow.AddDays(-20), SubmissionOpenAt = DateTime.UtcNow.AddDays(-19), SubmissionCloseAt = DateTime.UtcNow.AddDays(-10), VotingOpenAt = DateTime.UtcNow.AddDays(-9), VotingCloseAt = DateTime.UtcNow.AddDays(-1), StatusCode = CompetitionStatusCode.VotingClosed, ParticipationModeCode = "TEAM", EvaluationModeCode = "HYBRID", CreatedByUserId = organizerUser, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Competition { CompetitionId = compPaused, CompetitionCode = "COMP07", Title = "Cloud Excellence Award", MinTeamMembers = 1, MaxTeamMembers = 4, RegistrationOpenAt = DateTime.UtcNow.AddDays(-5), RegistrationCloseAt = DateTime.UtcNow.AddDays(5), SubmissionOpenAt = DateTime.UtcNow.AddDays(6), SubmissionCloseAt = DateTime.UtcNow.AddDays(10), StatusCode = CompetitionStatusCode.Paused, PreviousStatusCode = CompetitionStatusCode.Open, PauseReason = "Reviewing requirements", ParticipationModeCode = "ANY", EvaluationModeCode = "JUDGE", CreatedByUserId = organizerUser, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Competition { CompetitionId = compDraft, CompetitionCode = "COMP08", Title = "Open Source Month", MinTeamMembers = 1, MaxTeamMembers = 4, RegistrationOpenAt = DateTime.UtcNow.AddDays(10), RegistrationCloseAt = DateTime.UtcNow.AddDays(20), SubmissionOpenAt = DateTime.UtcNow.AddDays(21), SubmissionCloseAt = DateTime.UtcNow.AddDays(30), StatusCode = CompetitionStatusCode.Draft, ParticipationModeCode = "TEAM", EvaluationModeCode = "JUDGE", CreatedByUserId = organizerUser, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Competition { CompetitionId = compClosed, CompetitionCode = "COMP09", Title = "Data Science Marathon", MinTeamMembers = 1, MaxTeamMembers = 4, RegistrationOpenAt = DateTime.UtcNow.AddDays(-40), RegistrationCloseAt = DateTime.UtcNow.AddDays(-30), SubmissionOpenAt = DateTime.UtcNow.AddDays(-29), SubmissionCloseAt = DateTime.UtcNow.AddDays(-20), StatusCode = CompetitionStatusCode.Closed, ParticipationModeCode = "ANY", EvaluationModeCode = "JUDGE", CreatedByUserId = organizerUser, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Competition { CompetitionId = compCancelled, CompetitionCode = "COMP10", Title = "Blockchain Hackathon", MinTeamMembers = 1, MaxTeamMembers = 4, RegistrationOpenAt = DateTime.UtcNow.AddDays(-40), RegistrationCloseAt = DateTime.UtcNow.AddDays(-30), SubmissionOpenAt = DateTime.UtcNow.AddDays(-29), SubmissionCloseAt = DateTime.UtcNow.AddDays(-20), StatusCode = CompetitionStatusCode.Cancelled, ParticipationModeCode = "ANY", EvaluationModeCode = "JUDGE", CreatedByUserId = organizerUser, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
        };

        private static List<ScoringCriterion> GetScoringCriteria() => new()
        {
            new ScoringCriterion { CriterionId = critTech, CompetitionId = compGrading, CriterionCode = "TECH", CriterionName = "Technical", WeightPct = 50, MaxScore = 100, IsActive = true, CreatedAt = DateTime.UtcNow },
            new ScoringCriterion { CriterionId = critPresent, CompetitionId = compFinalized, CriterionCode = "PRESENT", CriterionName = "Presentation", WeightPct = 40, MaxScore = 10, IsActive = true, CreatedAt = DateTime.UtcNow },
            new ScoringCriterion { CriterionId = critOriginal, CompetitionId = compFinalized, CriterionCode = "ORIGINAL", CriterionName = "Originality", WeightPct = 30, MaxScore = 10, IsActive = true, CreatedAt = DateTime.UtcNow },
            new ScoringCriterion { CriterionId = critImpact, CompetitionId = compFinalized, CriterionCode = "IMPACT", CriterionName = "Impact", WeightPct = 30, MaxScore = 10, IsActive = true, CreatedAt = DateTime.UtcNow }
        };

        private static List<Prize> GetPrizes() => new()
        {
            new Prize { PrizeId = prizeGrand, CompetitionId = compFinalized, PrizeName = "Grand Prize", MonetaryValue = 5000m, CreatedAt = DateTime.UtcNow },
            new Prize { PrizeId = prizeRunnerUp, CompetitionId = compFinalized, PrizeName = "Runner Up", MonetaryValue = 2000m, CreatedAt = DateTime.UtcNow }
        };

        private static List<Team> GetTeams() => new()
        {
            new Team { TeamId = teamAlpha, CompetitionId = compGrading, TeamName = "Alpha Squad", Status = 1, CreatedAt = DateTime.UtcNow },
            new Team { TeamId = teamBeta, CompetitionId = compGrading, TeamName = "Beta Force", Status = 1, CreatedAt = DateTime.UtcNow },
            new Team { TeamId = teamGrading, CompetitionId = compGrading, TeamName = "Code Wizards", Status = 1, CreatedAt = DateTime.UtcNow },
            new Team { TeamId = teamMinSize, CompetitionId = compOpenTeam, TeamName = "Tiny Team", Status = 1, CreatedAt = DateTime.UtcNow },
            new Team { TeamId = teamDeleted, CompetitionId = compClosed, TeamName = "Ghost Team", Status = 255, CreatedAt = DateTime.UtcNow },
            new Team { TeamId = teamDraft, CompetitionId = compDraft, TeamName = "Draft Squad", Status = 0, CreatedAt = DateTime.UtcNow }
        };

        private static List<TeamMember> GetTeamMembers() => new()
        {
            new TeamMember { TeamId = teamAlpha, UserId = memberUser2, IsLeader = true, State = true, JoinedAt = DateTime.UtcNow },
            new TeamMember { TeamId = teamAlpha, UserId = memberUser1, IsLeader = false, State = true, JoinedAt = DateTime.UtcNow },
            new TeamMember { TeamId = teamAlpha, UserId = memberUser5, IsLeader = false, State = true, JoinedAt = DateTime.UtcNow },
            new TeamMember { TeamId = teamBeta, UserId = randomUser0, IsLeader = true, State = true, JoinedAt = DateTime.UtcNow },
            new TeamMember { TeamId = teamBeta, UserId = randomUser1, IsLeader = false, State = true, JoinedAt = DateTime.UtcNow },
            new TeamMember { TeamId = teamGrading, UserId = randomUser2, IsLeader = true, State = true, JoinedAt = DateTime.UtcNow },
            new TeamMember { TeamId = teamGrading, UserId = randomUser3, IsLeader = false, State = true, JoinedAt = DateTime.UtcNow },
            new TeamMember { TeamId = teamMinSize, UserId = randomUser4, IsLeader = true, State = true, JoinedAt = DateTime.UtcNow },
            new TeamMember { TeamId = teamMinSize, UserId = randomUser5, IsLeader = false, State = true, JoinedAt = DateTime.UtcNow }
        };

        private static List<TeamInvite> GetTeamInvites() => new()
        {
            new TeamInvite { InviteId = Guid.NewGuid(), TeamId = teamAlpha, ReceiverId = invitedUser, State = 0, InvitedAt = DateTime.UtcNow },
            new TeamInvite { InviteId = Guid.NewGuid(), TeamId = teamBeta, ReceiverId = memberUser4, State = 0, InvitedAt = DateTime.UtcNow },
            new TeamInvite { InviteId = Guid.NewGuid(), TeamId = teamAlpha, ReceiverId = randomUser6, State = 1, InvitedAt = DateTime.UtcNow },
            new TeamInvite { InviteId = Guid.NewGuid(), TeamId = teamBeta, ReceiverId = randomUser7, State = 2, InvitedAt = DateTime.UtcNow }
        };

        private static List<CompetitionParticipant> GetCompetitionParticipants() => new()
        {
            new CompetitionParticipant { ParticipantId = partOpenTeam1, CompetitionId = compOpenTeam, UserId = memberUser1, RegistrationStatusCode = "REGISTERED", RegisteredAt = DateTime.UtcNow },
            new CompetitionParticipant { ParticipantId = partOpenTeam2, CompetitionId = compOpenTeam, UserId = memberUser2, RegistrationStatusCode = "REGISTERED", RegisteredAt = DateTime.UtcNow },
            new CompetitionParticipant { ParticipantId = Guid.Parse("B0000000-0000-0000-0000-000000000009"), CompetitionId = compGrading, UserId = memberUser1, RegistrationStatusCode = "REGISTERED", RegisteredAt = DateTime.UtcNow },
            new CompetitionParticipant { ParticipantId = partGrading2, CompetitionId = compGrading, UserId = randomUser2, RegistrationStatusCode = "REGISTERED", RegisteredAt = DateTime.UtcNow },
            new CompetitionParticipant { ParticipantId = partGrading3, CompetitionId = compGrading, UserId = memberUser2, RegistrationStatusCode = "REGISTERED", RegisteredAt = DateTime.UtcNow },
            new CompetitionParticipant { ParticipantId = Guid.Parse("B0000000-0000-0000-0000-000000000010"), CompetitionId = compGrading, UserId = memberUser5, RegistrationStatusCode = "REGISTERED", RegisteredAt = DateTime.UtcNow },
            new CompetitionParticipant { ParticipantId = Guid.Parse("B0000000-0000-0000-0000-000000000011"), CompetitionId = compGrading, UserId = randomUser0, RegistrationStatusCode = "REGISTERED", RegisteredAt = DateTime.UtcNow },
            new CompetitionParticipant { ParticipantId = Guid.Parse("B0000000-0000-0000-0000-000000000012"), CompetitionId = compGrading, UserId = randomUser1, RegistrationStatusCode = "REGISTERED", RegisteredAt = DateTime.UtcNow },
            new CompetitionParticipant { ParticipantId = partFinalized1, CompetitionId = compFinalized, UserId = memberUser1, RegistrationStatusCode = "REGISTERED", RegisteredAt = DateTime.UtcNow },
            new CompetitionParticipant { ParticipantId = partVoting1, CompetitionId = compVoting, UserId = memberUser3, RegistrationStatusCode = "REGISTERED", RegisteredAt = DateTime.UtcNow },
            new CompetitionParticipant { ParticipantId = partClosed1, CompetitionId = compClosed, UserId = memberUser1, RegistrationStatusCode = "WITHDRAWN", RegisteredAt = DateTime.UtcNow }
        };

        private static List<Submission> GetSubmissions() => new()
        {
            new Submission { SubmissionId = subGrading1, CompetitionId = compGrading, ParticipantId = null, TeamId = teamGrading, OwnerTypeCode = "TEAM", Title = "Tech Sol", StatusCode = SubmissionStatus.Submitted, LatestSubmittedAt = DateTime.UtcNow, CreatedByUserId = randomUser2, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Submission { SubmissionId = subGrading2, CompetitionId = compGrading, ParticipantId = null, TeamId = teamBeta, OwnerTypeCode = "TEAM", Title = "Weak Sol", StatusCode = SubmissionStatus.Submitted, LatestSubmittedAt = DateTime.UtcNow, CreatedByUserId = randomUser0, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Submission { SubmissionId = subGrading3, CompetitionId = compGrading, ParticipantId = null, TeamId = teamAlpha, OwnerTypeCode = "TEAM", Title = "Old Sol", StatusCode = SubmissionStatus.Graded, LatestSubmittedAt = DateTime.UtcNow, CreatedByUserId = memberUser2, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Submission { SubmissionId = subFinalized1, CompetitionId = compFinalized, ParticipantId = partFinalized1, TeamId = null, OwnerTypeCode = "INDIVIDUAL", Title = "Final Sol", StatusCode = SubmissionStatus.Finalized, LatestSubmittedAt = DateTime.UtcNow, CreatedByUserId = memberUser1, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Submission { SubmissionId = subFinalized2, CompetitionId = compFinalized, ParticipantId = null, TeamId = null, OwnerTypeCode = "INDIVIDUAL", Title = "Final Sol 2", StatusCode = SubmissionStatus.Finalized, LatestSubmittedAt = DateTime.UtcNow, CreatedByUserId = memberUser3, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Submission { SubmissionId = subVoting1, CompetitionId = compVoting, ParticipantId = partVoting1, TeamId = null, OwnerTypeCode = "INDIVIDUAL", Title = "Vote Sol 1", StatusCode = SubmissionStatus.Submitted, LatestSubmittedAt = DateTime.UtcNow, CreatedByUserId = memberUser3, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Submission { SubmissionId = subVoting2, CompetitionId = compVoting, ParticipantId = null, TeamId = null, OwnerTypeCode = "INDIVIDUAL", Title = "Vote Sol 2", StatusCode = SubmissionStatus.Submitted, LatestSubmittedAt = DateTime.UtcNow, CreatedByUserId = memberUser1, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Submission { SubmissionId = subOpenIndividual, CompetitionId = compOpenIndividual, ParticipantId = null, TeamId = null, OwnerTypeCode = "INDIVIDUAL", Title = "AI Sol", StatusCode = SubmissionStatus.Submitted, LatestSubmittedAt = DateTime.UtcNow, CreatedByUserId = memberUser3, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
        };

        private static List<SubmissionVersion> GetSubmissionVersions() => new()
        {
            new SubmissionVersion { SubmissionVersionId = subVersionGrading1, SubmissionId = subGrading1, VersionNumber = 1, SubmittedByUserId = randomUser2, VersionLabel = "v1", Title = "Tech Sol", IsValid = true, CreatedAt = DateTime.UtcNow, SubmittedAt = DateTime.UtcNow },
            new SubmissionVersion { SubmissionVersionId = subVersionFinalized1, SubmissionId = subFinalized1, VersionNumber = 1, SubmittedByUserId = memberUser1, VersionLabel = "v1", Title = "Final Sol", IsValid = true, CreatedAt = DateTime.UtcNow, SubmittedAt = DateTime.UtcNow },
            new SubmissionVersion { SubmissionVersionId = subVersionVoting1, SubmissionId = subVoting1, VersionNumber = 1, SubmittedByUserId = memberUser3, VersionLabel = "v1", Title = "Vote Sol 1", IsValid = true, CreatedAt = DateTime.UtcNow, SubmittedAt = DateTime.UtcNow }
        };

        private static List<SubmissionLike> GetSubmissionLikes() => new()
        {
            new SubmissionLike { SubmissionLikeId = Guid.NewGuid(), CompetitionId = compVoting, SubmissionId = subVoting1, LikedByUserId = memberUser1, LikedAt = DateTime.UtcNow },
            new SubmissionLike { SubmissionLikeId = Guid.NewGuid(), CompetitionId = compVoting, SubmissionId = subVoting1, LikedByUserId = randomUser9, LikedAt = DateTime.UtcNow },
            new SubmissionLike { SubmissionLikeId = Guid.NewGuid(), CompetitionId = compVoting, SubmissionId = subVoting2, LikedByUserId = randomUser8, LikedAt = DateTime.UtcNow }
        };

        private static List<JudgeScoreSheet> GetJudgeScoreSheets() => new()
        {
            new JudgeScoreSheet { JudgeScoreSheetId = Guid.Parse("50000000-0000-0000-0000-000000000001"), CompetitionId = compFinalized, SubmissionId = subFinalized1, ScoredVersionId = subVersionFinalized1, JudgeUserId = explicitUser, RawTotalScore = 85.5m, NormalizedScore = 85.50m, IsFinalized = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new JudgeScoreSheet { JudgeScoreSheetId = Guid.Parse("50000000-0000-0000-0000-000000000002"), CompetitionId = compFinalized, SubmissionId = subFinalized2, ScoredVersionId = subVersionFinalized1, JudgeUserId = explicitUser, RawTotalScore = 72.3m, NormalizedScore = 72.3m, IsFinalized = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new JudgeScoreSheet { JudgeScoreSheetId = Guid.Parse("50000000-0000-0000-0000-000000000003"), CompetitionId = compGrading, SubmissionId = subGrading3, ScoredVersionId = subVersionGrading1, JudgeUserId = explicitUser, RawTotalScore = 90.0m, NormalizedScore = 90.0m, IsFinalized = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
        };

        private static List<JudgeScoreItem> GetJudgeScoreItems() => new()
        {
            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = Guid.Parse("50000000-0000-0000-0000-000000000001"), CriterionId = critTech, RawScore = 45m, Comment = "Good Job", CreatedAt = DateTime.UtcNow },
            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = Guid.Parse("50000000-0000-0000-0000-000000000002"), CriterionId = critTech, RawScore = 32m, Comment = "Needs improvement", CreatedAt = DateTime.UtcNow },
            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = Guid.Parse("50000000-0000-0000-0000-000000000003"), CriterionId = critTech, RawScore = 50m, Comment = "Perfect tech", CreatedAt = DateTime.UtcNow }
        };

        private static List<OfficialScore> GetOfficialScores() => new()
        {
            new OfficialScore { OfficialScoreId = Guid.NewGuid(), CompetitionId = compFinalized, SubmissionId = subFinalized1, ScoredVersionId = subVersionFinalized1, OrganizerRawScore = 85.5m, FinalScore = 85.5m, RankNumber = 1, IsPublished = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new OfficialScore { OfficialScoreId = Guid.NewGuid(), CompetitionId = compFinalized, SubmissionId = subFinalized2, ScoredVersionId = subVersionFinalized1, OrganizerRawScore = 72.3m, FinalScore = 72.3m, RankNumber = 2, IsPublished = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
        };

        private static List<Conversation> GetConversations() => new()
        {
            new Conversation { ConversationId = Guid.Parse("60000000-0000-0000-0000-000000000001"), CompetitionId = compOpenTeam, Title = "General Chat", ConversationTypeCode = "GROUP_CHAT", InitiatorUserId = organizerUser, CreatedByUserId = organizerUser, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Conversation { ConversationId = Guid.Parse("60000000-0000-0000-0000-000000000002"), CompetitionId = compFinalized, Title = "Appeal Conv", ConversationTypeCode = "DIRECT", InitiatorUserId = memberUser3, CreatedByUserId = memberUser3, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
        };

        private static List<ConversationParticipant> GetConversationParticipants() => new()
        {
            new ConversationParticipant { ConversationParticipantId = Guid.NewGuid(), ConversationId = Guid.Parse("60000000-0000-0000-0000-000000000001"), UserId = organizerUser, ParticipantRoleCode = "ADMIN", JoinedAt = DateTime.UtcNow, IsActive = true },
            new ConversationParticipant { ConversationParticipantId = Guid.NewGuid(), ConversationId = Guid.Parse("60000000-0000-0000-0000-000000000001"), UserId = memberUser1, ParticipantRoleCode = "MEMBER", JoinedAt = DateTime.UtcNow, IsActive = true },
            new ConversationParticipant { ConversationParticipantId = Guid.NewGuid(), ConversationId = Guid.Parse("60000000-0000-0000-0000-000000000002"), UserId = memberUser3, ParticipantRoleCode = "MEMBER", JoinedAt = DateTime.UtcNow, IsActive = true },
            new ConversationParticipant { ConversationParticipantId = Guid.NewGuid(), ConversationId = Guid.Parse("60000000-0000-0000-0000-000000000002"), UserId = organizerUser, ParticipantRoleCode = "MEMBER", JoinedAt = DateTime.UtcNow, IsActive = true }
        };

        private static List<Message> GetMessages() => new()
        {
            new Message { MessageId = Guid.NewGuid(), ConversationId = Guid.Parse("60000000-0000-0000-0000-000000000001"), SenderUserId = organizerUser, Body = "Hello everyone", SentAt = DateTime.UtcNow },
            new Message { MessageId = Guid.NewGuid(), ConversationId = Guid.Parse("60000000-0000-0000-0000-000000000002"), SenderUserId = memberUser3, Body = "Why my score is 72.3?", SentAt = DateTime.UtcNow }
        };

        private static List<AppealCase> GetAppealCases() => new()
        {
            new AppealCase { AppealCaseId = Guid.Parse("70000000-0000-0000-0000-000000000001"), CompetitionId = compFinalized, SubmissionId = subFinalized2, RequesterUserId = memberUser3, DirectConversationId = Guid.Parse("60000000-0000-0000-0000-000000000002"), StatusCode = "PENDING", SubmittedAt = DateTime.UtcNow, AppealReason = "Re-evaluation please", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
        };

        private static List<AppealEvent> GetAppealEvents() => new()
        {
            new AppealEvent { AppealEventId = Guid.NewGuid(), AppealCaseId = Guid.Parse("70000000-0000-0000-0000-000000000001"), EventTypeCode = "CREATED", EventNote = "Appeal created", EventByUserId = memberUser3, EventAt = DateTime.UtcNow }
        };

        private static List<PrizeReward> GetPrizeRewards() => new()
        {
            new PrizeReward { PrizeRewardId = Guid.NewGuid(), PrizeId = prizeGrand, RewardName = "Gold Trophy", Description = "1st Place", Quantity = 1 }
        };

        private static List<PrizeAward> GetPrizeAwards() => new()
        {
            new PrizeAward { PrizeAwardId = Guid.Parse("80000000-0000-0000-0000-000000000001"), CompetitionId = compFinalized, PrizeId = prizeGrand, UserId = memberUser1, SubmissionId = subFinalized1, TeamId = null, AwardNote = "Winner", AwardedByUserId = organizerUser, AwardedAt = DateTime.UtcNow }
        };

        private static List<IssuedCertificate> GetIssuedCertificates() => new()
        {
            new IssuedCertificate { IssuedCertificateId = Guid.NewGuid(), CertificateCode = "CERT-001", FileUrl = "http://cert/1", IssuedToName = "Member Alpha", RecipientTypeCode = "USER", CompetitionId = compFinalized, CertificateTemplateId = certTemplateId1, UserId = memberUser1, SubmissionId = subFinalized1, PrizeAwardId = Guid.Parse("80000000-0000-0000-0000-000000000001"), IssuedByUserId = organizerUser, IssuedAt = DateTime.UtcNow }
        };

        private static List<AuditLog> GetAuditLogs() => new()
        {
            new AuditLog { AuditLogId = Guid.NewGuid(), ActorUserId = explicitUser, ActionCode = "COMPETITION_CREATED", EntityTypeCode = "COMPETITION", CompetitionId = compOpenTeam, OccurredAt = DateTime.UtcNow, DetailsJson = "{}" },
            new AuditLog { AuditLogId = Guid.NewGuid(), ActorUserId = memberUser2, ActionCode = "PARTICIPANT_REGISTERED", EntityTypeCode = "PARTICIPANT", CompetitionId = compOpenTeam, OccurredAt = DateTime.UtcNow, DetailsJson = "{}" }
        };

        private static List<Media> GetMedia() => new()
        {
            new Media { MediaId = Guid.Parse("90000000-0000-0000-0000-000000000001"), Type = "GALLERY_IMAGE", CloudinaryPublicId = "test_img_1", UploadedAt = DateTime.UtcNow, Url = "http://media/1", CompetitionId = compOpenTeam }
        };

        private static List<CertificateTemplate> GetCertificateTemplates() => new()
        {
            new CertificateTemplate { CertificateTemplateId = certTemplateId1, TemplateCode = "ACHIEVEMENT_01", TemplateName = "Achievement Certificate", IsActive = true, CreatedByUserId = organizerUser, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
        };

        private static List<CertTemplateField> GetCertTemplateFields() => new()
        {
            new CertTemplateField { FieldId = Guid.NewGuid(), TemplateId = certTemplateId1, FieldName = "RecipientName", Style = "bold" }
        };

        private static List<Notification> GetNotifications() => new()
        {
            new Notification { NotificationId = Guid.NewGuid(), ReceiverId = memberUser1, Title = "Competition Starts Soon", Message = "Competition Starts Soon", Type = "COMPETITION_REMINDER", IsRead = false, CreatedAt = DateTime.UtcNow },
            new Notification { NotificationId = Guid.NewGuid(), ReceiverId = memberUser1, Title = "You've been invited", Message = "You've been invited to team Alpha", Type = "TEAM_INVITATION", IsRead = false, CreatedAt = DateTime.UtcNow },
            new Notification { NotificationId = Guid.NewGuid(), ReceiverId = invitedUser, Title = "Team Alpha invite", Message = "Join Alpha via invitation", Type = "TEAM_INVITATION", IsRead = false, CreatedAt = DateTime.UtcNow },
            new Notification { NotificationId = Guid.NewGuid(), ReceiverId = explicitUser, Title = "System maintenance", Message = "We will be down for 2 hours", Type = "SYSTEM_ALERT", IsRead = true, CreatedAt = DateTime.UtcNow }
        };

        private static List<PublicPost> GetPublicPosts() => new()
        {
            new PublicPost { PublicPostId = Guid.NewGuid(), PostCode = "POST_01", Title = "Welcome to LICOS", Slug = "welcome-to-licos", ContentHtml = "<h1>Hello</h1>", StatusCode = "PUBLISHED", PublishedAt = DateTime.UtcNow, CreatedByUserId = organizerUser, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new PublicPost { PublicPostId = Guid.NewGuid(), PostCode = "POST_02", Title = "Upcoming Events Draft", Slug = "upcoming-events", ContentHtml = "<p>Draft content</p>", StatusCode = "DRAFT", CreatedByUserId = organizerUser, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
        };

        private static List<CompetitionComment> GetCompetitionComments() => new()
        {
            new CompetitionComment { CommentId = Guid.NewGuid(), CompetitionId = compFinalized, UserId = memberUser1, Body = "Great competition!", CreatedAt = DateTime.UtcNow },
            new CompetitionComment { CommentId = Guid.NewGuid(), CompetitionId = compFinalized, UserId = memberUser3, Body = "Well organized.", CreatedAt = DateTime.UtcNow }
        };
    }
}
