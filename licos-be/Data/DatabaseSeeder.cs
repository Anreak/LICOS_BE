using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using licos_be.Constants;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace licos_be.Data
{
    public static class DatabaseSeeder
    {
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
        public static readonly Guid teamClosed = Guid.Parse("30000000-0000-0000-0000-000000000007");

        public static readonly Guid subGrading1 = Guid.Parse("40000000-0000-0000-0000-000000000001");
        public static readonly Guid subGrading2 = Guid.Parse("40000000-0000-0000-0000-000000000002");
        public static readonly Guid subGrading3 = Guid.Parse("40000000-0000-0000-0000-000000000003");
        public static readonly Guid subFinalized1 = Guid.Parse("40000000-0000-0000-0000-000000000004");
        public static readonly Guid subFinalized2 = Guid.Parse("40000000-0000-0000-0000-000000000005");
        public static readonly Guid subVoting1 = Guid.Parse("40000000-0000-0000-0000-000000000006");
        public static readonly Guid subVoting2 = Guid.Parse("40000000-0000-0000-0000-000000000007");
        public static readonly Guid subClosed1 = Guid.Parse("40000000-0000-0000-0000-000000000008");

        public static readonly Guid subVersionGrading1 = Guid.Parse("D0000000-0000-0000-0000-000000000001");
        public static readonly Guid subVersionFinalized1 = Guid.Parse("D0000000-0000-0000-0000-000000000002");
        public static readonly Guid subVersionVoting1 = Guid.Parse("D0000000-0000-0000-0000-000000000003");
        public static readonly Guid subVersionGrading1V2 = Guid.Parse("D0000000-0000-0000-0000-000000000004");
        public static readonly Guid subVersionGrading2 = Guid.Parse("D0000000-0000-0000-0000-000000000005");
        public static readonly Guid subVersionGrading3 = Guid.Parse("D0000000-0000-0000-0000-000000000006");
        public static readonly Guid subVersionFinalized2 = Guid.Parse("D0000000-0000-0000-0000-000000000007");
        public static readonly Guid subVersionVoting2 = Guid.Parse("D0000000-0000-0000-0000-000000000008");
        public static readonly Guid subVersionClosed1 = Guid.Parse("D0000000-0000-0000-0000-000000000009");

        public static readonly Guid sheetFinalized1 = Guid.Parse("50000000-0000-0000-0000-000000000001");
        public static readonly Guid sheetFinalized2 = Guid.Parse("50000000-0000-0000-0000-000000000002");
        public static readonly Guid sheetGrading1 = Guid.Parse("50000000-0000-0000-0000-000000000003");
        public static readonly Guid sheetGrading2 = Guid.Parse("50000000-0000-0000-0000-000000000004");
        public static readonly Guid sheetGrading3 = Guid.Parse("50000000-0000-0000-0000-000000000005");

        public static readonly Guid officialScoreFinalized1 = Guid.Parse("51000000-0000-0000-0000-000000000001");
        public static readonly Guid officialScoreFinalized2 = Guid.Parse("51000000-0000-0000-0000-000000000002");
        public static readonly Guid officialScoreClosed1 = Guid.Parse("51000000-0000-0000-0000-000000000003");

        public static readonly Guid convGeneralOpenTeam = Guid.Parse("60000000-0000-0000-0000-000000000001");
        public static readonly Guid convDirectFinalized = Guid.Parse("60000000-0000-0000-0000-000000000002");
        public static readonly Guid convAppealFinalized1 = Guid.Parse("60000000-0000-0000-0000-000000000003");
        public static readonly Guid convAppealResolved1 = Guid.Parse("60000000-0000-0000-0000-000000000004");
        public static readonly Guid convAppealRejected1 = Guid.Parse("60000000-0000-0000-0000-000000000005");
        public static readonly Guid convAppealPending1 = Guid.Parse("60000000-0000-0000-0000-000000000006");

        public static readonly Guid msgGeneral1 = Guid.Parse("61000000-0000-0000-0000-000000000001");
        public static readonly Guid msgGeneral2 = Guid.Parse("61000000-0000-0000-0000-000000000002");
        public static readonly Guid msgDirect1 = Guid.Parse("61000000-0000-0000-0000-000000000003");
        public static readonly Guid msgDirect2 = Guid.Parse("61000000-0000-0000-0000-000000000004");
        public static readonly Guid msgAppeal1 = Guid.Parse("61000000-0000-0000-0000-000000000005");
        public static readonly Guid msgAppeal2 = Guid.Parse("61000000-0000-0000-0000-000000000006");

        public static readonly Guid appealCaseFinalized1 = Guid.Parse("70000000-0000-0000-0000-000000000001");
        public static readonly Guid appealCaseResolved1 = Guid.Parse("70000000-0000-0000-0000-000000000002");
        public static readonly Guid appealCaseRejected1 = Guid.Parse("70000000-0000-0000-0000-000000000003");

        public static readonly Guid prizeAward1 = Guid.Parse("80000000-0000-0000-0000-000000000001");
        public static readonly Guid prizeAward2 = Guid.Parse("80000000-0000-0000-0000-000000000002");

        public static readonly Guid mediaBannerOpenTeam = Guid.Parse("90000000-0000-0000-0000-000000000001");
        public static readonly Guid mediaBannerFinalized = Guid.Parse("90000000-0000-0000-0000-000000000002");
        public static readonly Guid mediaCertificateBg = Guid.Parse("90000000-0000-0000-0000-000000000003");
        public static readonly Guid mediaRewardImage = Guid.Parse("90000000-0000-0000-0000-000000000004");

        public static readonly Guid critGradingTech = Guid.Parse("C0000000-0000-0000-0000-000000000001");
        public static readonly Guid critGradingExecution = Guid.Parse("C0000000-0000-0000-0000-000000000002");
        public static readonly Guid critGradingImpact = Guid.Parse("C0000000-0000-0000-0000-000000000003");
        public static readonly Guid critFinalTech = Guid.Parse("C0000000-0000-0000-0000-000000000004");
        public static readonly Guid critFinalPresent = Guid.Parse("C0000000-0000-0000-0000-000000000005");
        public static readonly Guid critFinalOriginal = Guid.Parse("C0000000-0000-0000-0000-000000000006");
        public static readonly Guid critFinalImpact = Guid.Parse("C0000000-0000-0000-0000-000000000007");

        public static readonly Guid prizeGrand = Guid.Parse("E0000000-0000-0000-0000-000000000001");
        public static readonly Guid prizeRunnerUp = Guid.Parse("E0000000-0000-0000-0000-000000000002");
        public static readonly Guid prizeCommunity = Guid.Parse("E0000000-0000-0000-0000-000000000003");

        public static readonly Guid partOpenTeam1 = Guid.Parse("B0000000-0000-0000-0000-000000000001");
        public static readonly Guid partOpenTeam2 = Guid.Parse("B0000000-0000-0000-0000-000000000002");
        public static readonly Guid partOpenTeam3 = Guid.Parse("B0000000-0000-0000-0000-000000000003");
        public static readonly Guid partOpenTeam4 = Guid.Parse("B0000000-0000-0000-0000-000000000004");
        public static readonly Guid partOpenTeam5 = Guid.Parse("B0000000-0000-0000-0000-000000000005");
        public static readonly Guid partOpenIndividual1 = Guid.Parse("B0000000-0000-0000-0000-000000000006");
        public static readonly Guid partGrading1 = Guid.Parse("B0000000-0000-0000-0000-000000000007");
        public static readonly Guid partGrading2 = Guid.Parse("B0000000-0000-0000-0000-000000000008");
        public static readonly Guid partGrading3 = Guid.Parse("B0000000-0000-0000-0000-000000000009");
        public static readonly Guid partGrading4 = Guid.Parse("B0000000-0000-0000-0000-000000000010");
        public static readonly Guid partGrading5 = Guid.Parse("B0000000-0000-0000-0000-000000000011");
        public static readonly Guid partGrading6 = Guid.Parse("B0000000-0000-0000-0000-000000000012");
        public static readonly Guid partGrading7 = Guid.Parse("B0000000-0000-0000-0000-000000000013");
        public static readonly Guid partGrading8 = Guid.Parse("B0000000-0000-0000-0000-000000000014");
        public static readonly Guid partGradingDisqualified = Guid.Parse("B0000000-0000-0000-0000-000000000015");
        public static readonly Guid partFinalized1 = Guid.Parse("B0000000-0000-0000-0000-000000000016");
        public static readonly Guid partFinalized2 = Guid.Parse("B0000000-0000-0000-0000-000000000017");
        public static readonly Guid partVoting1 = Guid.Parse("B0000000-0000-0000-0000-000000000018");
        public static readonly Guid partVoting2 = Guid.Parse("B0000000-0000-0000-0000-000000000019");
        public static readonly Guid partVoting3 = Guid.Parse("B0000000-0000-0000-0000-000000000020");
        public static readonly Guid partClosed1 = Guid.Parse("B0000000-0000-0000-0000-000000000021");

        public static readonly Guid certTemplateId1 = Guid.Parse("A0000000-0000-0000-0000-000000000001");

        public static readonly Guid comment1 = Guid.Parse("C1000000-0000-0000-0000-000000000001");
        public static readonly Guid comment2 = Guid.Parse("C1000000-0000-0000-0000-000000000002");
        public static readonly Guid comment3 = Guid.Parse("C1000000-0000-0000-0000-000000000003");
        public static readonly Guid comment4 = Guid.Parse("C1000000-0000-0000-0000-000000000004");

        public static readonly Guid issuedCert1 = Guid.Parse("A1000000-0000-0000-0000-000000000001");
        public static readonly Guid appealCasePending1 = Guid.Parse("70000000-0000-0000-0000-000000000010");

        // Integration Test Case GUIDs
        public static readonly Guid compReminderDeadline = Guid.Parse("20000000-0000-0000-0000-000000000011");
        public static readonly Guid compReminderStart = Guid.Parse("20000000-0000-0000-0000-000000000012");
        public static readonly Guid partReminderDeadline = Guid.Parse("B0000000-0000-0000-0000-000000000030");
        public static readonly Guid partFinalizedAbsent = Guid.Parse("B0000000-0000-0000-0000-000000000031");
        public static readonly Guid sheetGradingIncomplete1 = Guid.Parse("50000000-0000-0000-0000-000000000010");
        public static readonly Guid appealEventRejected1_Submitted = Guid.Parse("71000000-0000-0000-0000-000000000001");
        public static readonly Guid appealEventRejected1_Reviewed = Guid.Parse("71000000-0000-0000-0000-000000000002");
        public static readonly Guid appealEventRejected1_Rejected = Guid.Parse("71000000-0000-0000-0000-000000000003");

        public static async Task SeedAsync(LicosDbContext dbContext, IConfiguration configuration)
        {
            var now = DateTime.UtcNow;

            await SeedIfEmptyAsync(dbContext.SystemRoles, GetSystemRoles(now), dbContext);
            await SeedIfEmptyAsync(dbContext.Users, GetUsers(configuration, now), dbContext);
            await SeedIfEmptyAsync(dbContext.UserSystemRoles, GetUserRoles(now), dbContext);

            var competitions = GetCompetitions(now);
            var competitionSeeded = false;
            var bannerMap = competitions
                .Where(c => c.BannerId.HasValue)
                .ToDictionary(c => c.CompetitionId, c => c.BannerId);

            foreach (var competition in competitions)
            {
                competition.BannerId = null;
            }

            if (!await dbContext.Competitions.AnyAsync())
            {
                await dbContext.Competitions.AddRangeAsync(competitions);
                await dbContext.SaveChangesAsync();
                competitionSeeded = true;
            }

            await SeedIfEmptyAsync(dbContext.CompetitionOrganizerJudges, GetCompetitionOrganizerJudges(now), dbContext);
            await SeedIfEmptyAsync(dbContext.CertificateTemplates, GetCertificateTemplates(now), dbContext);
            await SeedIfEmptyAsync(dbContext.CertTemplateFields, GetCertTemplateFields(), dbContext);
            await SeedIfEmptyAsync(dbContext.Media, GetMedia(now), dbContext);

            if (competitionSeeded)
            {
                await ApplyCompetitionBannersAsync(dbContext, bannerMap);
            }

            await SeedIfEmptyAsync(dbContext.ScoringCriteria, GetScoringCriteria(now), dbContext);
            await SeedIfEmptyAsync(dbContext.Prizes, GetPrizes(now), dbContext);
            await SeedIfEmptyAsync(dbContext.Teams, GetTeams(now), dbContext);
            await SeedIfEmptyAsync(dbContext.TeamMembers, GetTeamMembers(now), dbContext);
            await SeedIfEmptyAsync(dbContext.TeamInvites, GetTeamInvites(now), dbContext);
            await SeedIfEmptyAsync(dbContext.CompetitionParticipants, GetCompetitionParticipants(now), dbContext);
            await SeedIfEmptyAsync(dbContext.CompetitionComments, GetCompetitionComments(now), dbContext);

            await SeedIfEmptyAsync(dbContext.Submissions, GetSubmissions(now), dbContext);
            await SeedIfEmptyAsync(dbContext.SubmissionVersions, GetSubmissionVersions(now), dbContext);
            await SeedIfEmptyAsync(dbContext.SubmissionLikes, GetSubmissionLikes(now), dbContext);

            await SeedIfEmptyAsync(dbContext.JudgeScoreSheets, GetJudgeScoreSheets(now), dbContext);
            await SeedIfEmptyAsync(dbContext.JudgeScoreItems, GetJudgeScoreItems(now), dbContext);
            await SeedIfEmptyAsync(dbContext.OfficialScores, GetOfficialScores(now), dbContext);

            await SeedIfEmptyAsync(dbContext.Conversations, GetConversations(now), dbContext);
            await SeedIfEmptyAsync(dbContext.ConversationParticipants, GetConversationParticipants(now), dbContext);
            await SeedIfEmptyAsync(dbContext.Messages, GetMessages(now), dbContext);
            await SeedIfEmptyAsync(dbContext.MessageReads, GetMessageReads(now), dbContext);

            await SeedIfEmptyAsync(dbContext.AppealCases, GetAppealCases(now), dbContext);
            await SeedIfEmptyAsync(dbContext.AppealEvents, GetAppealEvents(now), dbContext);

            await SeedIfEmptyAsync(dbContext.PrizeRewards, GetPrizeRewards(), dbContext);
            await SeedIfEmptyAsync(dbContext.PrizeAwards, GetPrizeAwards(now), dbContext);
            await SeedIfEmptyAsync(dbContext.IssuedCertificates, GetIssuedCertificates(now), dbContext);

            await SeedIfEmptyAsync(dbContext.Notifications, GetNotifications(now), dbContext);
            await SeedIfEmptyAsync(dbContext.PublicPosts, GetPublicPosts(now), dbContext);
            await SeedIfEmptyAsync(dbContext.AuditLogs, GetAuditLogs(now), dbContext);
        }

        private static async Task SeedIfEmptyAsync<TEntity>(DbSet<TEntity> dbSet, IEnumerable<TEntity> data, LicosDbContext dbContext)
            where TEntity : class
        {
            if (await dbSet.AnyAsync())
            {
                return;
            }

            await dbSet.AddRangeAsync(data);
            await dbContext.SaveChangesAsync();
        }

        private static async Task ApplyCompetitionBannersAsync(LicosDbContext dbContext, IDictionary<Guid, Guid?> bannerMap)
        {
            if (bannerMap.Count == 0)
            {
                return;
            }

            var seededCompetitions = await dbContext.Competitions
                .Where(c => bannerMap.Keys.Contains(c.CompetitionId))
                .ToListAsync();

            var changed = false;
            foreach (var competition in seededCompetitions)
            {
                if (!bannerMap.TryGetValue(competition.CompetitionId, out var bannerId) || !bannerId.HasValue)
                {
                    continue;
                }

                if (competition.BannerId != bannerId)
                {
                    competition.BannerId = bannerId;
                    changed = true;
                }
            }

            if (changed)
            {
                await dbContext.SaveChangesAsync();
            }
        }

        private static List<SystemRole> GetSystemRoles(DateTime now) =>
        [
            new SystemRole { RoleId = AdminRoleId, RoleName = "Admin", RoleCode = "ADMIN", IsAssignable = false, CreatedAt = now.AddDays(-180) },
            new SystemRole { RoleId = OrganizerRoleId, RoleName = "Organizer", RoleCode = "ORGANIZER", IsAssignable = true, CreatedAt = now.AddDays(-180) },
            new SystemRole { RoleId = MentorRoleId, RoleName = "Mentor", RoleCode = "MENTOR", IsAssignable = true, CreatedAt = now.AddDays(-180) },
            new SystemRole { RoleId = MemberRoleId, RoleName = "Member", RoleCode = "MEMBER", IsAssignable = true, CreatedAt = now.AddDays(-180) }
        ];

        private static List<User> GetUsers(IConfiguration config, DateTime now) =>
        [
            new User { UserId = explicitUser, Email = config["SeedData:AdminEmail"] ?? "admin@licos.com", FullName = "Explicit Admin", Status = UserStatus.Active, CreatedAt = now.AddDays(-160) },
            new User { UserId = memberUser1, Email = config["SeedData:Member1Email"] ?? "member1@test.com", FullName = "Member Alpha", Status = UserStatus.Active, CreatedAt = now.AddDays(-100) },
            new User { UserId = memberUser2, Email = config["SeedData:Member2Email"] ?? "member2@test.com", FullName = "Member Beta", Status = UserStatus.Active, CreatedAt = now.AddDays(-95) },
            new User { UserId = memberUser3, Email = "member.gamma@test.com", FullName = "Member Gamma", Status = UserStatus.Active, CreatedAt = now.AddDays(-90) },
            new User { UserId = memberUser4, Email = "member.delta@test.com", FullName = "Member Delta", Status = UserStatus.Active, CreatedAt = now.AddDays(-88) },
            new User { UserId = memberUser5, Email = "member.epsilon@test.com", FullName = "Member Epsilon", Status = UserStatus.Active, CreatedAt = now.AddDays(-86) },
            new User { UserId = mentorUser, Email = config["SeedData:MentorEmail"] ?? "mentor@test.com", FullName = "Mentor Prime", Status = UserStatus.Active, CreatedAt = now.AddDays(-150) },
            new User { UserId = organizerUser, Email = config["SeedData:OrganizerEmail"] ?? "organizer@test.com", FullName = "Organizer Chief", Status = UserStatus.Active, CreatedAt = now.AddDays(-155) },
            new User { UserId = bannedUser, Email = "banned@test.com", FullName = "Banned Person", Status = UserStatus.Prohibited, CreatedAt = now.AddDays(-120) },
            new User { UserId = pendingUser, Email = "pending@test.com", FullName = "Pending Person", Status = UserStatus.Pending, CreatedAt = now.AddDays(-10) },
            new User { UserId = invitedUser, Email = "invited@test.com", FullName = "Invited Person", Status = UserStatus.Active, CreatedAt = now.AddDays(-40) },
            new User { UserId = randomUser0, Email = "random0@test.com", FullName = "Random User 0", Status = UserStatus.Active, CreatedAt = now.AddDays(-80) },
            new User { UserId = randomUser1, Email = "random1@test.com", FullName = "Random User 1", Status = UserStatus.Active, CreatedAt = now.AddDays(-79) },
            new User { UserId = randomUser2, Email = "random2@test.com", FullName = "Random User 2", Status = UserStatus.Active, CreatedAt = now.AddDays(-78) },
            new User { UserId = randomUser3, Email = "random3@test.com", FullName = "Random User 3", Status = UserStatus.Active, CreatedAt = now.AddDays(-77) },
            new User { UserId = randomUser4, Email = "random4@test.com", FullName = "Random User 4", Status = UserStatus.Active, CreatedAt = now.AddDays(-76) },
            new User { UserId = randomUser5, Email = "random5@test.com", FullName = "Random User 5", Status = UserStatus.Active, CreatedAt = now.AddDays(-75) },
            new User { UserId = randomUser6, Email = "random6@test.com", FullName = "Random User 6", Status = UserStatus.Active, CreatedAt = now.AddDays(-74) },
            new User { UserId = randomUser7, Email = "random7@test.com", FullName = "Random User 7", Status = UserStatus.Active, CreatedAt = now.AddDays(-73) },
            new User { UserId = randomUser8, Email = "random8@test.com", FullName = "Random User 8", Status = UserStatus.Active, CreatedAt = now.AddDays(-72) },
            new User { UserId = randomUser9, Email = "random9@test.com", FullName = "Random User 9", Status = UserStatus.Active, CreatedAt = now.AddDays(-71) },
            new User { UserId = multiRoleUser, Email = config["SeedData:MultiRoleEmail"] ?? "multi_role@test.com", FullName = "Explicit Full Roles", Status = UserStatus.Active, CreatedAt = now.AddDays(-140) }
        ];

        private static List<UserSystemRole> GetUserRoles(DateTime now) =>
        [
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = explicitUser, RoleId = AdminRoleId, GrantedAt = now.AddDays(-150), IsActive = true },
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = explicitUser, RoleId = OrganizerRoleId, GrantedAt = now.AddDays(-150), IsActive = true },
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = explicitUser, RoleId = MentorRoleId, GrantedAt = now.AddDays(-150), IsActive = true },
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = explicitUser, RoleId = MemberRoleId, GrantedAt = now.AddDays(-150), IsActive = true },
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = mentorUser, RoleId = MentorRoleId, GrantedAt = now.AddDays(-145), IsActive = true },
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = organizerUser, RoleId = OrganizerRoleId, GrantedAt = now.AddDays(-145), IsActive = true },
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = memberUser1, RoleId = MemberRoleId, GrantedAt = now.AddDays(-100), IsActive = true },
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = memberUser2, RoleId = MemberRoleId, GrantedAt = now.AddDays(-95), IsActive = true },
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = multiRoleUser, RoleId = AdminRoleId, GrantedAt = now.AddDays(-140), IsActive = true },
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = multiRoleUser, RoleId = MentorRoleId, GrantedAt = now.AddDays(-140), IsActive = true },
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = multiRoleUser, RoleId = OrganizerRoleId, GrantedAt = now.AddDays(-140), IsActive = true },
            new UserSystemRole { UserSystemRoleId = Guid.NewGuid(), UserId = multiRoleUser, RoleId = MemberRoleId, GrantedAt = now.AddDays(-140), IsActive = true }
        ];

        private static List<Competition> GetCompetitions(DateTime now) =>
        [
            new Competition
            {
                CompetitionId = compOpenTeam,
                CompetitionCode = "COMP01",
                Title = "Startup Weekend: EdTech",
                Summary = "Team-based registration currently open.",
                Description = "Build practical EdTech prototypes with mentor feedback.",
                RulesText = "Each team must have 2-5 active members.",
                SubmissionDriveUrl = "https://drive.google.com/drive/folders/licos-comp01",
                BannerId = mediaBannerOpenTeam,
                StatusCode = CompetitionStatusCode.RegistrationOpen,
                ParticipationModeCode = ParticipationMode.Team,
                EvaluationModeCode = EvaluationMode.ORGANIZER_ONLY,
                FundingSourceCode = "LAB",
                TotalBudgetVnd = 150_000_000m,
                OrganizerWeightPct = 100m,
                LikeWeightPct = 0m,
                MinTeamMembers = 2,
                MaxTeamMembers = 5,
                MaxTeams = 30,
                RegistrationOpenAt = now.AddDays(-2),
                RegistrationCloseAt = now.AddDays(5),
                SubmissionOpenAt = now.AddDays(6),
                SubmissionCloseAt = now.AddDays(12),
                ExpectedResultsPublishedAt = now.AddDays(15),
                AppealReceptionDays = 5,
                CreatedByUserId = organizerUser,
                UpdatedByUserId = organizerUser,
                CreatedAt = now.AddDays(-8),
                UpdatedAt = now.AddDays(-1)
            },
            new Competition
            {
                CompetitionId = compOpenIndividual,
                CompetitionCode = "COMP02",
                Title = "AI Innovation Challenge",
                Summary = "Individual registration with weighted evaluation.",
                Description = "Prototype AI products with explainable outcomes.",
                RulesText = "Participants submit source and demo links.",
                SubmissionDriveUrl = "https://drive.google.com/drive/folders/licos-comp02",
                StatusCode = CompetitionStatusCode.RegistrationOpen,
                ParticipationModeCode = ParticipationMode.Individual,
                EvaluationModeCode = EvaluationMode.WEIGHTED,
                FundingSourceCode = "SELF_RAISED",
                TotalBudgetVnd = 200_000_000m,
                OrganizerWeightPct = 70m,
                LikeWeightPct = 30m,
                MinTeamMembers = 1,
                MaxTeamMembers = 1,
                MaxTeams = null,
                RegistrationOpenAt = now.AddDays(-1),
                RegistrationCloseAt = now.AddDays(3),
                SubmissionOpenAt = now.AddDays(4),
                SubmissionCloseAt = now.AddDays(8),
                VotingOpenAt = now.AddDays(9),
                VotingCloseAt = now.AddDays(11),
                ExpectedResultsPublishedAt = now.AddDays(12),
                AppealReceptionDays = 3,
                CreatedByUserId = organizerUser,
                UpdatedByUserId = organizerUser,
                CreatedAt = now.AddDays(-12),
                UpdatedAt = now.AddDays(-1)
            },
            new Competition
            {
                CompetitionId = compGrading,
                CompetitionCode = "COMP03",
                Title = "Clean Code Championship",
                Summary = "Judging phase with finalized judge sheets.",
                Description = "Evaluate maintainability, execution quality, and impact.",
                RulesText = "All teams must submit before the deadline.",
                SubmissionDriveUrl = "https://drive.google.com/drive/folders/licos-comp03",
                StatusCode = CompetitionStatusCode.Judging,
                ParticipationModeCode = ParticipationMode.Team,
                EvaluationModeCode = EvaluationMode.ORGANIZER_ONLY,
                FundingSourceCode = "LAB",
                TotalBudgetVnd = 100_000_000m,
                OrganizerWeightPct = 100m,
                LikeWeightPct = 0m,
                MinTeamMembers = 2,
                MaxTeamMembers = 4,
                MaxTeams = 40,
                RegistrationOpenAt = now.AddDays(-40),
                RegistrationCloseAt = now.AddDays(-30),
                SubmissionOpenAt = now.AddDays(-29),
                SubmissionCloseAt = now.AddDays(-20),
                ExpectedResultsPublishedAt = now.AddDays(-10),
                AppealReceptionDays = 5,
                CreatedByUserId = organizerUser,
                UpdatedByUserId = organizerUser,
                CreatedAt = now.AddDays(-60),
                UpdatedAt = now.AddDays(-3)
            },
            new Competition
            {
                CompetitionId = compFinalized,
                CompetitionCode = "COMP04",
                Title = "FinTech Awards 2025",
                Summary = "Results published and appeal window active.",
                Description = "Final ranking is published with weighted judge + like scores.",
                RulesText = "Appeals must be submitted before the appeal close time.",
                SubmissionDriveUrl = "https://drive.google.com/drive/folders/licos-comp04",
                BannerId = mediaBannerFinalized,
                StatusCode = CompetitionStatusCode.AppealOpen,
                ParticipationModeCode = ParticipationMode.Individual,
                EvaluationModeCode = EvaluationMode.WEIGHTED,
                FundingSourceCode = "LAB",
                TotalBudgetVnd = 300_000_000m,
                OrganizerWeightPct = 70m,
                LikeWeightPct = 30m,
                MinTeamMembers = 1,
                MaxTeamMembers = 1,
                MaxTeams = null,
                RegistrationOpenAt = now.AddDays(-60),
                RegistrationCloseAt = now.AddDays(-50),
                SubmissionOpenAt = now.AddDays(-49),
                SubmissionCloseAt = now.AddDays(-40),
                VotingOpenAt = now.AddDays(-39),
                VotingCloseAt = now.AddDays(-30),
                ExpectedResultsPublishedAt = now.AddDays(-28),
                ResultsPublishedAt = now.AddDays(-2),
                AppealReceptionDays = 7,
                AppealCloseAt = now.AddDays(3),
                CreatedByUserId = organizerUser,
                UpdatedByUserId = organizerUser,
                CreatedAt = now.AddDays(-80),
                UpdatedAt = now.AddDays(-1)
            },
            new Competition
            {
                CompetitionId = compVoting,
                CompetitionCode = "COMP05",
                Title = "UI/UX Design Sprint",
                Summary = "Like-only competition in active voting phase.",
                Description = "Public likes determine leaderboard ranking.",
                RulesText = "Voting is open until VotingCloseAt.",
                SubmissionDriveUrl = "https://drive.google.com/drive/folders/licos-comp05",
                StatusCode = CompetitionStatusCode.Judging,
                ParticipationModeCode = ParticipationMode.Individual,
                EvaluationModeCode = EvaluationMode.LIKE_ONLY,
                FundingSourceCode = "SELF_RAISED",
                TotalBudgetVnd = 80_000_000m,
                OrganizerWeightPct = 0m,
                LikeWeightPct = 100m,
                MinTeamMembers = 1,
                MaxTeamMembers = 1,
                MaxTeams = null,
                RegistrationOpenAt = now.AddDays(-20),
                RegistrationCloseAt = now.AddDays(-14),
                SubmissionOpenAt = now.AddDays(-13),
                SubmissionCloseAt = now.AddDays(-7),
                VotingOpenAt = now.AddDays(-6),
                VotingCloseAt = now.AddDays(2),
                ExpectedResultsPublishedAt = now.AddDays(3),
                AppealReceptionDays = 2,
                CreatedByUserId = organizerUser,
                UpdatedByUserId = organizerUser,
                CreatedAt = now.AddDays(-30),
                UpdatedAt = now.AddHours(-10)
            },
            new Competition
            {
                CompetitionId = compVotingClosed,
                CompetitionCode = "COMP06",
                Title = "Cybersecurity CTF",
                Summary = "Voting completed and results published.",
                Description = "Like-only ranking is locked after voting close.",
                RulesText = "Results are archived after awarding.",
                SubmissionDriveUrl = "https://drive.google.com/drive/folders/licos-comp06",
                StatusCode = CompetitionStatusCode.StatusResultsPublished,
                ParticipationModeCode = ParticipationMode.Individual,
                EvaluationModeCode = EvaluationMode.LIKE_ONLY,
                FundingSourceCode = "LAB",
                TotalBudgetVnd = 120_000_000m,
                OrganizerWeightPct = 0m,
                LikeWeightPct = 100m,
                MinTeamMembers = 1,
                MaxTeamMembers = 1,
                MaxTeams = null,
                RegistrationOpenAt = now.AddDays(-35),
                RegistrationCloseAt = now.AddDays(-28),
                SubmissionOpenAt = now.AddDays(-27),
                SubmissionCloseAt = now.AddDays(-20),
                VotingOpenAt = now.AddDays(-19),
                VotingCloseAt = now.AddDays(-8),
                ExpectedResultsPublishedAt = now.AddDays(-7),
                ResultsPublishedAt = now.AddDays(-6),
                AppealReceptionDays = null,
                AppealCloseAt = null,
                CreatedByUserId = organizerUser,
                UpdatedByUserId = organizerUser,
                CreatedAt = now.AddDays(-50),
                UpdatedAt = now.AddDays(-5)
            },
            new Competition
            {
                CompetitionId = compPaused,
                CompetitionCode = "COMP07",
                Title = "Cloud Excellence Award",
                Summary = "Temporarily paused from registration stage.",
                Description = "Competition is paused during requirements review.",
                RulesText = "No updates allowed while paused.",
                SubmissionDriveUrl = "https://drive.google.com/drive/folders/licos-comp07",
                StatusCode = CompetitionStatusCode.Paused,
                PreviousStatusCode = CompetitionStatusCode.RegistrationOpen,
                PauseReason = "Reviewing updated legal requirements.",
                PausedAt = now.AddDays(-1),
                PausedByUserId = organizerUser,
                ParticipationModeCode = ParticipationMode.Team,
                EvaluationModeCode = EvaluationMode.ORGANIZER_ONLY,
                FundingSourceCode = "LAB",
                TotalBudgetVnd = 90_000_000m,
                OrganizerWeightPct = 100m,
                LikeWeightPct = 0m,
                MinTeamMembers = 2,
                MaxTeamMembers = 5,
                MaxTeams = 24,
                RegistrationOpenAt = now.AddDays(-4),
                RegistrationCloseAt = now.AddDays(6),
                SubmissionOpenAt = now.AddDays(7),
                SubmissionCloseAt = now.AddDays(12),
                ExpectedResultsPublishedAt = now.AddDays(14),
                AppealReceptionDays = 4,
                CreatedByUserId = organizerUser,
                UpdatedByUserId = organizerUser,
                CreatedAt = now.AddDays(-9),
                UpdatedAt = now.AddDays(-1)
            },
            new Competition
            {
                CompetitionId = compDraft,
                CompetitionCode = "COMP08",
                Title = "Open Source Month",
                Summary = "Draft competition not yet published.",
                Description = "Internal draft with pending setup.",
                RulesText = "Only organizers can edit draft details.",
                SubmissionDriveUrl = "https://drive.google.com/drive/folders/licos-comp08",
                StatusCode = CompetitionStatusCode.Draft,
                ParticipationModeCode = ParticipationMode.Team,
                EvaluationModeCode = EvaluationMode.ORGANIZER_ONLY,
                FundingSourceCode = "SELF_RAISED",
                TotalBudgetVnd = 70_000_000m,
                OrganizerWeightPct = 100m,
                LikeWeightPct = 0m,
                MinTeamMembers = 2,
                MaxTeamMembers = 5,
                MaxTeams = 20,
                RegistrationOpenAt = now.AddDays(7),
                RegistrationCloseAt = now.AddDays(14),
                SubmissionOpenAt = now.AddDays(15),
                SubmissionCloseAt = now.AddDays(22),
                ExpectedResultsPublishedAt = now.AddDays(27),
                AppealReceptionDays = 3,
                CreatedByUserId = organizerUser,
                UpdatedByUserId = organizerUser,
                CreatedAt = now.AddDays(-3),
                UpdatedAt = now.AddHours(-2)
            },
            new Competition
            {
                CompetitionId = compClosed,
                CompetitionCode = "COMP09",
                Title = "Data Science Marathon",
                Summary = "Competition fully closed after awarding.",
                Description = "Historical closed competition retained for reports.",
                RulesText = "Closed competitions are read-only.",
                SubmissionDriveUrl = "https://drive.google.com/drive/folders/licos-comp09",
                StatusCode = CompetitionStatusCode.Closed,
                ParticipationModeCode = ParticipationMode.Team,
                EvaluationModeCode = EvaluationMode.WEIGHTED,
                FundingSourceCode = "LAB",
                TotalBudgetVnd = 250_000_000m,
                OrganizerWeightPct = 80m,
                LikeWeightPct = 20m,
                MinTeamMembers = 2,
                MaxTeamMembers = 5,
                MaxTeams = 30,
                RegistrationOpenAt = now.AddDays(-90),
                RegistrationCloseAt = now.AddDays(-80),
                SubmissionOpenAt = now.AddDays(-79),
                SubmissionCloseAt = now.AddDays(-70),
                VotingOpenAt = now.AddDays(-69),
                VotingCloseAt = now.AddDays(-62),
                ExpectedResultsPublishedAt = now.AddDays(-60),
                ResultsPublishedAt = now.AddDays(-58),
                AppealReceptionDays = 5,
                AppealCloseAt = now.AddDays(-52),
                AwardedAt = now.AddDays(-50),
                ClosedAt = now.AddDays(-45),
                CreatedByUserId = organizerUser,
                UpdatedByUserId = organizerUser,
                CreatedAt = now.AddDays(-120),
                UpdatedAt = now.AddDays(-45)
            },
            new Competition
            {
                CompetitionId = compCancelled,
                CompetitionCode = "COMP10",
                Title = "Blockchain Hackathon",
                Summary = "Cancelled competition retained for audit history.",
                Description = "Cancelled due to venue and legal constraints.",
                RulesText = "No participation actions are available.",
                SubmissionDriveUrl = "https://drive.google.com/drive/folders/licos-comp10",
                StatusCode = CompetitionStatusCode.Cancelled,
                ParticipationModeCode = ParticipationMode.Individual,
                EvaluationModeCode = EvaluationMode.ORGANIZER_ONLY,
                FundingSourceCode = "SELF_RAISED",
                TotalBudgetVnd = 60_000_000m,
                OrganizerWeightPct = 100m,
                LikeWeightPct = 0m,
                MinTeamMembers = 1,
                MaxTeamMembers = 1,
                MaxTeams = null,
                RegistrationOpenAt = now.AddDays(-15),
                RegistrationCloseAt = now.AddDays(-5),
                SubmissionOpenAt = now.AddDays(-4),
                SubmissionCloseAt = now.AddDays(3),
                ExpectedResultsPublishedAt = now.AddDays(10),
                AppealReceptionDays = null,
                CreatedByUserId = organizerUser,
                UpdatedByUserId = organizerUser,
                CreatedAt = now.AddDays(-20),
                UpdatedAt = now.AddDays(-2)
            },
            new Competition
            {
                CompetitionId = compReminderDeadline,
                CompetitionCode = "COMP_REMINDER_1",
                Title = "Deadline Reminder Test",
                Summary = "Competition near submission deadline.",
                Description = "This competition is used to test automated deadline reminders.",
                RulesText = "N/A",
                BannerId = null,
                StatusCode = CompetitionStatusCode.StatusSubmissionOpen,
                ParticipationModeCode = ParticipationMode.Individual,
                EvaluationModeCode = EvaluationMode.ORGANIZER_ONLY,
                FundingSourceCode = "INTERNAL",
                TotalBudgetVnd = 10_000_000m,
                OrganizerWeightPct = 100m,
                LikeWeightPct = 0m,
                MinTeamMembers = 1,
                MaxTeamMembers = 1,
                MaxTeams = 100,
                RegistrationOpenAt = now.AddDays(-10),
                RegistrationCloseAt = now.AddDays(-2),
                SubmissionOpenAt = now.AddDays(-1),
                SubmissionCloseAt = now.AddHours(23), // Falling within 24h window
                SubmissionDriveUrl = "https://drive.google.com/drive/folders/licos-reminder-deadline",
                ExpectedResultsPublishedAt = now.AddDays(5),
                AppealReceptionDays = 3,
                CreatedByUserId = organizerUser,
                UpdatedByUserId = organizerUser,
                CreatedAt = now.AddDays(-15),
                UpdatedAt = now.AddDays(-15)
            },
            new Competition
            {
                CompetitionId = compReminderStart,
                CompetitionCode = "COMP_REMINDER_2",
                Title = "Start Reminder Test",
                Summary = "Competition about to start registration.",
                Description = "This competition is used to test automated start reminders.",
                RulesText = "N/A",
                BannerId = null,
                StatusCode = CompetitionStatusCode.Draft,
                ParticipationModeCode = ParticipationMode.Individual,
                EvaluationModeCode = EvaluationMode.ORGANIZER_ONLY,
                FundingSourceCode = "INTERNAL",
                TotalBudgetVnd = 5_000_000m,
                OrganizerWeightPct = 100m,
                LikeWeightPct = 0m,
                MinTeamMembers = 1,
                MaxTeamMembers = 1,
                MaxTeams = 100,
                RegistrationOpenAt = now.AddMinutes(50), // < 1h from now
                SubmissionDriveUrl = "https://drive.google.com/drive/folders/licos-reminder-start",
                RegistrationCloseAt = now.AddDays(7),
                SubmissionOpenAt = now.AddDays(8),
                SubmissionCloseAt = now.AddDays(14),
                ExpectedResultsPublishedAt = now.AddDays(20),
                AppealReceptionDays = 3,
                CreatedByUserId = organizerUser,
                UpdatedByUserId = organizerUser,
                CreatedAt = now.AddDays(-5),
                UpdatedAt = now.AddDays(-5)
            }
        ];

        private static List<CompetitionOrganizerJudge> GetCompetitionOrganizerJudges(DateTime now) =>
        [
            new CompetitionOrganizerJudge { CompetitionOrganizerJudgeId = Guid.NewGuid(), CompetitionId = compOpenTeam, OrganizerUserId = organizerUser, AssignedByUserId = explicitUser, AssignedAt = now.AddDays(-3) },
            new CompetitionOrganizerJudge { CompetitionOrganizerJudgeId = Guid.NewGuid(), CompetitionId = compOpenIndividual, OrganizerUserId = organizerUser, AssignedByUserId = explicitUser, AssignedAt = now.AddDays(-4) },
            new CompetitionOrganizerJudge { CompetitionOrganizerJudgeId = Guid.NewGuid(), CompetitionId = compGrading, OrganizerUserId = explicitUser, AssignedByUserId = explicitUser, AssignedAt = now.AddDays(-35) },
            new CompetitionOrganizerJudge { CompetitionOrganizerJudgeId = Guid.NewGuid(), CompetitionId = compFinalized, OrganizerUserId = explicitUser, AssignedByUserId = explicitUser, AssignedAt = now.AddDays(-50) },
            new CompetitionOrganizerJudge { CompetitionOrganizerJudgeId = Guid.NewGuid(), CompetitionId = compVoting, OrganizerUserId = organizerUser, AssignedByUserId = explicitUser, AssignedAt = now.AddDays(-12) },
            new CompetitionOrganizerJudge { CompetitionOrganizerJudgeId = Guid.NewGuid(), CompetitionId = compVotingClosed, OrganizerUserId = organizerUser, AssignedByUserId = explicitUser, AssignedAt = now.AddDays(-25) },
            new CompetitionOrganizerJudge { CompetitionOrganizerJudgeId = Guid.NewGuid(), CompetitionId = compPaused, OrganizerUserId = organizerUser, AssignedByUserId = explicitUser, AssignedAt = now.AddDays(-4) },
            new CompetitionOrganizerJudge { CompetitionOrganizerJudgeId = Guid.NewGuid(), CompetitionId = compDraft, OrganizerUserId = organizerUser, AssignedByUserId = explicitUser, AssignedAt = now.AddDays(-2) },
            new CompetitionOrganizerJudge { CompetitionOrganizerJudgeId = Guid.NewGuid(), CompetitionId = compClosed, OrganizerUserId = explicitUser, AssignedByUserId = explicitUser, AssignedAt = now.AddDays(-85) },
            new CompetitionOrganizerJudge { CompetitionOrganizerJudgeId = Guid.NewGuid(), CompetitionId = compCancelled, OrganizerUserId = organizerUser, AssignedByUserId = explicitUser, AssignedAt = now.AddDays(-10) }
        ];

        private static List<CertificateTemplate> GetCertificateTemplates(DateTime now) =>
        [
            new CertificateTemplate
            {
                CertificateTemplateId = certTemplateId1,
                TemplateCode = "ACHIEVEMENT_01",
                TemplateName = "Achievement Certificate",
                Description = "Default certificate template for winners and finalists.",
                IsActive = true,
                BackgroundMediaId = null,
                CreatedByUserId = organizerUser,
                CreatedAt = now.AddDays(-30),
                UpdatedAt = now.AddDays(-5)
            }
        ];

        private static List<CertTemplateField> GetCertTemplateFields() =>
        [
            new CertTemplateField { FieldId = Guid.NewGuid(), TemplateId = certTemplateId1, FieldName = CertificateFields.WinnerName, PosX = 0.50, PosY = 0.45, Width = 0.70, Height = 0.08, Style = "font-size:36px;font-weight:700;text-align:center;" },
            new CertTemplateField { FieldId = Guid.NewGuid(), TemplateId = certTemplateId1, FieldName = CertificateFields.CompetitionName, PosX = 0.50, PosY = 0.55, Width = 0.75, Height = 0.06, Style = "font-size:24px;text-align:center;" },
            new CertTemplateField { FieldId = Guid.NewGuid(), TemplateId = certTemplateId1, FieldName = CertificateFields.IssueDate, PosX = 0.50, PosY = 0.68, Width = 0.45, Height = 0.05, Style = "font-size:18px;text-align:center;" }
        ];

        private static List<Media> GetMedia(DateTime now) =>
        [
            new Media
            {
                MediaId = mediaBannerOpenTeam,
                CompetitionId = compOpenTeam,
                Type = MediaTypes.GalleryImage,
                CloudinaryPublicId = "licos/competitions/comp01/banner",
                UploadedAt = now.AddDays(-8),
                Url = "https://res.cloudinary.com/demo/image/upload/v1/licos/competitions/comp01/banner.jpg"
            },
            new Media
            {
                MediaId = mediaBannerFinalized,
                CompetitionId = compFinalized,
                Type = MediaTypes.GalleryImage,
                CloudinaryPublicId = "licos/competitions/comp04/banner",
                UploadedAt = now.AddDays(-70),
                Url = "https://res.cloudinary.com/demo/image/upload/v1/licos/competitions/comp04/banner.jpg"
            },
            new Media
            {
                MediaId = mediaCertificateBg,
                CompetitionId = null,
                Type = MediaTypes.CertificateImage,
                CloudinaryPublicId = "licos/certificates/templates/default-bg",
                UploadedAt = now.AddDays(-35),
                Url = "https://res.cloudinary.com/demo/image/upload/v1/licos/certificates/templates/default-bg.png"
            },
            new Media
            {
                MediaId = mediaRewardImage,
                CompetitionId = null,
                Type = MediaTypes.RewardImage,
                CloudinaryPublicId = "licos/rewards/gold-trophy",
                UploadedAt = now.AddDays(-20),
                Url = "https://res.cloudinary.com/demo/image/upload/v1/licos/rewards/gold-trophy.png"
            }
        ];

        private static List<ScoringCriterion> GetScoringCriteria(DateTime now) =>
        [
            new ScoringCriterion { CriterionId = critGradingTech, CompetitionId = compGrading, CriterionCode = "TECH", CriterionName = "Technical Quality", WeightPct = 40m, MaxScore = 100m, SortOrder = 1, IsActive = true, CreatedAt = now.AddDays(-35) },
            new ScoringCriterion { CriterionId = critGradingExecution, CompetitionId = compGrading, CriterionCode = "EXECUTION", CriterionName = "Execution", WeightPct = 35m, MaxScore = 100m, SortOrder = 2, IsActive = true, CreatedAt = now.AddDays(-35) },
            new ScoringCriterion { CriterionId = critGradingImpact, CompetitionId = compGrading, CriterionCode = "IMPACT", CriterionName = "Impact", WeightPct = 25m, MaxScore = 100m, SortOrder = 3, IsActive = true, CreatedAt = now.AddDays(-35) },
            new ScoringCriterion { CriterionId = critFinalTech, CompetitionId = compFinalized, CriterionCode = "TECH", CriterionName = "Technical Quality", WeightPct = 35m, MaxScore = 100m, SortOrder = 1, IsActive = true, CreatedAt = now.AddDays(-55) },
            new ScoringCriterion { CriterionId = critFinalPresent, CompetitionId = compFinalized, CriterionCode = "PRESENT", CriterionName = "Presentation", WeightPct = 25m, MaxScore = 100m, SortOrder = 2, IsActive = true, CreatedAt = now.AddDays(-55) },
            new ScoringCriterion { CriterionId = critFinalOriginal, CompetitionId = compFinalized, CriterionCode = "ORIGINAL", CriterionName = "Originality", WeightPct = 20m, MaxScore = 100m, SortOrder = 3, IsActive = true, CreatedAt = now.AddDays(-55) },
            new ScoringCriterion { CriterionId = critFinalImpact, CompetitionId = compFinalized, CriterionCode = "IMPACT", CriterionName = "Impact", WeightPct = 20m, MaxScore = 100m, SortOrder = 4, IsActive = true, CreatedAt = now.AddDays(-55) }
        ];

        private static List<Prize> GetPrizes(DateTime now) =>
        [
            new Prize
            {
                PrizeId = prizeGrand,
                CompetitionId = compFinalized,
                PrizeName = "Grand Prize",
                PrizeDescription = "Top-ranked finalist",
                MonetaryValue = 5000m,
                RankFrom = 1,
                RankTo = 1,
                CertificateTemplateId = certTemplateId1,
                CreatedAt = now.AddDays(-2)
            },
            new Prize
            {
                PrizeId = prizeRunnerUp,
                CompetitionId = compFinalized,
                PrizeName = "Runner Up",
                PrizeDescription = "Second-ranked finalist",
                MonetaryValue = 2000m,
                RankFrom = 2,
                RankTo = 2,
                CertificateTemplateId = certTemplateId1,
                CreatedAt = now.AddDays(-2)
            },
            new Prize
            {
                PrizeId = prizeCommunity,
                CompetitionId = compVoting,
                PrizeName = "Community Choice",
                PrizeDescription = "Most liked submission",
                MonetaryValue = 1000m,
                RankFrom = 1,
                RankTo = 1,
                CertificateTemplateId = certTemplateId1,
                CreatedAt = now.AddDays(-4)
            }
        ];

        private static List<Team> GetTeams(DateTime now) =>
        [
            new Team { TeamId = teamAlpha, CompetitionId = compGrading, TeamName = "Alpha Squad", TeamDescription = "Refactoring-focused team", Status = TeamStatusCode.Participating, QualifiedAt = now.AddDays(-28), CreatedAt = now.AddDays(-34), UpdatedAt = now.AddDays(-3) },
            new Team { TeamId = teamBeta, CompetitionId = compGrading, TeamName = "Beta Force", TeamDescription = "High-velocity build team", Status = TeamStatusCode.Participating, QualifiedAt = now.AddDays(-28), CreatedAt = now.AddDays(-34), UpdatedAt = now.AddDays(-3) },
            new Team { TeamId = teamGrading, CompetitionId = compGrading, TeamName = "Code Wizards", TeamDescription = "Architecture-heavy team", Status = TeamStatusCode.Participating, QualifiedAt = now.AddDays(-28), CreatedAt = now.AddDays(-34), UpdatedAt = now.AddDays(-3) },
            new Team { TeamId = teamMinSize, CompetitionId = compOpenTeam, TeamName = "Tiny Team", TeamDescription = "Minimum-size eligible team", Status = TeamStatusCode.Participating, QualifiedAt = now.AddDays(-1), CreatedAt = now.AddDays(-2), UpdatedAt = now.AddHours(-6) },
            new Team { TeamId = teamDeleted, CompetitionId = compClosed, TeamName = "Ghost Team", TeamDescription = "Historical soft-deleted team", Status = TeamStatusCode.Deleted, QualifiedAt = now.AddDays(-78), CreatedAt = now.AddDays(-88), UpdatedAt = now.AddDays(-50) },
            new Team { TeamId = teamDraft, CompetitionId = compDraft, TeamName = "Draft Squad", TeamDescription = "Draft-stage team setup", Status = TeamStatusCode.Draft, QualifiedAt = null, CreatedAt = now.AddDays(-1), UpdatedAt = now.AddHours(-4) },
            new Team { TeamId = teamClosed, CompetitionId = compClosed, TeamName = "Data Masters", TeamDescription = "Historical winning data team", Status = TeamStatusCode.Participating, QualifiedAt = now.AddDays(-78), CreatedAt = now.AddDays(-85), UpdatedAt = now.AddDays(-45) }
        ];

        private static List<TeamMember> GetTeamMembers(DateTime now) =>
        [
            new TeamMember { TeamId = teamAlpha, UserId = memberUser2, IsLeader = true, State = true, JoinedAt = now.AddDays(-33) },
            new TeamMember { TeamId = teamAlpha, UserId = memberUser1, IsLeader = false, State = true, JoinedAt = now.AddDays(-33) },
            new TeamMember { TeamId = teamAlpha, UserId = memberUser5, IsLeader = false, State = true, JoinedAt = now.AddDays(-32) },
            new TeamMember { TeamId = teamAlpha, UserId = randomUser6, IsLeader = false, State = true, JoinedAt = now.AddDays(-31) },
            new TeamMember { TeamId = teamBeta, UserId = randomUser0, IsLeader = true, State = true, JoinedAt = now.AddDays(-33) },
            new TeamMember { TeamId = teamBeta, UserId = randomUser1, IsLeader = false, State = true, JoinedAt = now.AddDays(-33) },
            new TeamMember { TeamId = teamGrading, UserId = randomUser2, IsLeader = true, State = true, JoinedAt = now.AddDays(-33) },
            new TeamMember { TeamId = teamGrading, UserId = randomUser3, IsLeader = false, State = true, JoinedAt = now.AddDays(-33) },
            new TeamMember { TeamId = teamMinSize, UserId = randomUser4, IsLeader = true, State = true, JoinedAt = now.AddDays(-1) },
            new TeamMember { TeamId = teamMinSize, UserId = randomUser5, IsLeader = false, State = true, JoinedAt = now.AddDays(-1) },
            new TeamMember { TeamId = teamDraft, UserId = invitedUser, IsLeader = true, State = true, JoinedAt = now.AddHours(-20) },
            new TeamMember { TeamId = teamDeleted, UserId = memberUser4, IsLeader = true, State = false, JoinedAt = now.AddDays(-82) },
            new TeamMember { TeamId = teamClosed, UserId = randomUser0, IsLeader = true, State = true, JoinedAt = now.AddDays(-84) },
            new TeamMember { TeamId = teamClosed, UserId = randomUser1, IsLeader = false, State = true, JoinedAt = now.AddDays(-84) }
        ];

        private static List<TeamInvite> GetTeamInvites(DateTime now) =>
        [
            new TeamInvite { InviteId = Guid.NewGuid(), TeamId = teamMinSize, ReceiverId = memberUser4, State = 0, InvitedAt = now.AddHours(-5) },
            new TeamInvite { InviteId = Guid.NewGuid(), TeamId = teamAlpha, ReceiverId = randomUser6, State = 1, InvitedAt = now.AddDays(-31) },
            new TeamInvite { InviteId = Guid.NewGuid(), TeamId = teamBeta, ReceiverId = randomUser7, State = 2, InvitedAt = now.AddDays(-30) },
            new TeamInvite { InviteId = Guid.NewGuid(), TeamId = teamBeta, ReceiverId = invitedUser, State = 3, InvitedAt = now.AddDays(-29) }
        ];

        private static List<CompetitionParticipant> GetCompetitionParticipants(DateTime now) =>
        [
            new CompetitionParticipant { ParticipantId = partOpenTeam1, CompetitionId = compOpenTeam, UserId = memberUser1, RegistrationStatusCode = ParticipantRegistrationStatus.Registered, RegisteredAt = now.AddDays(-1), CreatedAt = now.AddDays(-1) },
            new CompetitionParticipant { ParticipantId = partOpenTeam2, CompetitionId = compOpenTeam, UserId = memberUser2, RegistrationStatusCode = ParticipantRegistrationStatus.Registered, RegisteredAt = now.AddDays(-1), CreatedAt = now.AddDays(-1) },
            new CompetitionParticipant { ParticipantId = partOpenTeam3, CompetitionId = compOpenTeam, UserId = randomUser4, RegistrationStatusCode = ParticipantRegistrationStatus.Approved, RegisteredAt = now.AddDays(-1), CreatedAt = now.AddDays(-1) },
            new CompetitionParticipant { ParticipantId = partOpenTeam4, CompetitionId = compOpenTeam, UserId = randomUser5, RegistrationStatusCode = ParticipantRegistrationStatus.Approved, RegisteredAt = now.AddDays(-1), CreatedAt = now.AddDays(-1) },
            new CompetitionParticipant { ParticipantId = partOpenTeam5, CompetitionId = compOpenTeam, UserId = memberUser4, RegistrationStatusCode = ParticipantRegistrationStatus.Registered, RegisteredAt = now.AddHours(-6), CreatedAt = now.AddHours(-6) },

            new CompetitionParticipant { ParticipantId = partOpenIndividual1, CompetitionId = compOpenIndividual, UserId = memberUser3, RegistrationStatusCode = ParticipantRegistrationStatus.Approved, RegisteredAt = now.AddDays(-1), CreatedAt = now.AddDays(-1) },

            new CompetitionParticipant { ParticipantId = partGrading1, CompetitionId = compGrading, UserId = memberUser1, RegistrationStatusCode = ParticipantRegistrationStatus.Approved, RegisteredAt = now.AddDays(-34), CreatedAt = now.AddDays(-34) },
            new CompetitionParticipant { ParticipantId = partGrading2, CompetitionId = compGrading, UserId = memberUser2, RegistrationStatusCode = ParticipantRegistrationStatus.Approved, RegisteredAt = now.AddDays(-34), CreatedAt = now.AddDays(-34) },
            new CompetitionParticipant { ParticipantId = partGrading3, CompetitionId = compGrading, UserId = memberUser5, RegistrationStatusCode = ParticipantRegistrationStatus.Approved, RegisteredAt = now.AddDays(-33), CreatedAt = now.AddDays(-33) },
            new CompetitionParticipant { ParticipantId = partGrading4, CompetitionId = compGrading, UserId = randomUser6, RegistrationStatusCode = ParticipantRegistrationStatus.Approved, RegisteredAt = now.AddDays(-32), CreatedAt = now.AddDays(-32) },
            new CompetitionParticipant { ParticipantId = partGrading5, CompetitionId = compGrading, UserId = randomUser0, RegistrationStatusCode = ParticipantRegistrationStatus.Approved, RegisteredAt = now.AddDays(-34), CreatedAt = now.AddDays(-34) },
            new CompetitionParticipant { ParticipantId = partGrading6, CompetitionId = compGrading, UserId = randomUser1, RegistrationStatusCode = ParticipantRegistrationStatus.Approved, RegisteredAt = now.AddDays(-34), CreatedAt = now.AddDays(-34) },
            new CompetitionParticipant { ParticipantId = partGrading7, CompetitionId = compGrading, UserId = randomUser2, RegistrationStatusCode = ParticipantRegistrationStatus.Approved, RegisteredAt = now.AddDays(-34), CreatedAt = now.AddDays(-34) },
            new CompetitionParticipant { ParticipantId = partGrading8, CompetitionId = compGrading, UserId = randomUser3, RegistrationStatusCode = ParticipantRegistrationStatus.Approved, RegisteredAt = now.AddDays(-34), CreatedAt = now.AddDays(-34) },
            new CompetitionParticipant { ParticipantId = partGradingDisqualified, CompetitionId = compGrading, UserId = randomUser7, RegistrationStatusCode = ParticipantRegistrationStatus.Disqualified, RegisteredAt = now.AddDays(-34), DisqualifiedAt = now.AddDays(-5), Notes = "Plagiarism policy violation.", CreatedAt = now.AddDays(-34) },

            new CompetitionParticipant { ParticipantId = partFinalized1, CompetitionId = compFinalized, UserId = memberUser1, RegistrationStatusCode = ParticipantRegistrationStatus.Approved, RegisteredAt = now.AddDays(-56), CreatedAt = now.AddDays(-56) },
            new CompetitionParticipant { ParticipantId = partFinalized2, CompetitionId = compFinalized, UserId = memberUser3, RegistrationStatusCode = ParticipantRegistrationStatus.Approved, RegisteredAt = now.AddDays(-56), CreatedAt = now.AddDays(-56) },

            new CompetitionParticipant { ParticipantId = partVoting1, CompetitionId = compVoting, UserId = memberUser3, RegistrationStatusCode = ParticipantRegistrationStatus.Approved, RegisteredAt = now.AddDays(-18), CreatedAt = now.AddDays(-18) },
            new CompetitionParticipant { ParticipantId = partVoting2, CompetitionId = compVoting, UserId = memberUser1, RegistrationStatusCode = ParticipantRegistrationStatus.Approved, RegisteredAt = now.AddDays(-18), CreatedAt = now.AddDays(-18) },
            new CompetitionParticipant { ParticipantId = partVoting3, CompetitionId = compVoting, UserId = randomUser8, RegistrationStatusCode = ParticipantRegistrationStatus.Approved, RegisteredAt = now.AddDays(-17), CreatedAt = now.AddDays(-17) },

            new CompetitionParticipant { ParticipantId = partClosed1, CompetitionId = compClosed, UserId = memberUser1, RegistrationStatusCode = ParticipantRegistrationStatus.Withdrawn, RegisteredAt = now.AddDays(-85), WithdrawnAt = now.AddDays(-72), Notes = "Withdrawn after preliminary round.", CreatedAt = now.AddDays(-85) },

            // New Participants for Test Cases
            new CompetitionParticipant { ParticipantId = partReminderDeadline, CompetitionId = compReminderDeadline, UserId = memberUser4, RegistrationStatusCode = ParticipantRegistrationStatus.Approved, RegisteredAt = now.AddDays(-5), CreatedAt = now.AddDays(-5) },
            new CompetitionParticipant { ParticipantId = partFinalizedAbsent, CompetitionId = compFinalized, UserId = memberUser5, RegistrationStatusCode = ParticipantRegistrationStatus.Approved, RegisteredAt = now.AddDays(-60), CreatedAt = now.AddDays(-60) }
        ];

        private static List<CompetitionComment> GetCompetitionComments(DateTime now) =>
        [
            new CompetitionComment { CommentId = comment1, CompetitionId = compFinalized, UserId = memberUser1, Body = "Great competition and transparent scoring.", CreatedAt = now.AddDays(-1) },
            new CompetitionComment { CommentId = comment2, CompetitionId = compFinalized, UserId = memberUser3, Body = "Appreciate the quick appeal communication.", CreatedAt = now.AddHours(-20) },
            new CompetitionComment { CommentId = comment3, CompetitionId = compOpenTeam, UserId = memberUser2, Body = "Looking forward to team formation activities.", CreatedAt = now.AddHours(-8) },
            new CompetitionComment { CommentId = comment4, CompetitionId = compOpenTeam, UserId = memberUser1, Body = "Can we register as individuals first then form teams?", CreatedAt = now.AddHours(-2) }
        ];

        private static List<Submission> GetSubmissions(DateTime now) =>
        [
            new Submission
            {
                SubmissionId = subGrading1,
                CompetitionId = compGrading,
                ParticipantId = null,
                TeamId = teamGrading,
                OwnerTypeCode = "TEAM",
                Title = "Smart CI Orchestration",
                StatusCode = SubmissionStatus.Graded,
                LastVersionNumber = 2,
                LatestSubmittedAt = now.AddDays(-19),
                CreatedByUserId = randomUser2,
                UpdatedByUserId = randomUser2,
                CreatedAt = now.AddDays(-28),
                UpdatedAt = now.AddDays(-19)
            },
            new Submission
            {
                SubmissionId = subGrading2,
                CompetitionId = compGrading,
                ParticipantId = null,
                TeamId = teamBeta,
                OwnerTypeCode = "TEAM",
                Title = "Runtime Safety Analyzer",
                StatusCode = SubmissionStatus.Graded,
                LastVersionNumber = 1,
                LatestSubmittedAt = now.AddDays(-19),
                CreatedByUserId = randomUser0,
                UpdatedByUserId = randomUser0,
                CreatedAt = now.AddDays(-29),
                UpdatedAt = now.AddDays(-19)
            },
            new Submission
            {
                SubmissionId = subGrading3,
                CompetitionId = compGrading,
                ParticipantId = null,
                TeamId = teamAlpha,
                OwnerTypeCode = "TEAM",
                Title = "Testability Refactor Kit",
                StatusCode = SubmissionStatus.Graded,
                LastVersionNumber = 1,
                LatestSubmittedAt = now.AddDays(-20),
                CreatedByUserId = memberUser2,
                UpdatedByUserId = memberUser2,
                CreatedAt = now.AddDays(-29),
                UpdatedAt = now.AddDays(-20)
            },
            new Submission
            {
                SubmissionId = subFinalized1,
                CompetitionId = compFinalized,
                ParticipantId = partFinalized1,
                TeamId = null,
                OwnerTypeCode = "INDIVIDUAL",
                Title = "Risk-Aware Credit Engine",
                StatusCode = SubmissionStatus.Finalized,
                LastVersionNumber = 1,
                LatestSubmittedAt = now.AddDays(-41),
                CreatedByUserId = memberUser1,
                UpdatedByUserId = memberUser1,
                CreatedAt = now.AddDays(-48),
                UpdatedAt = now.AddDays(-41)
            },
            new Submission
            {
                SubmissionId = subFinalized2,
                CompetitionId = compFinalized,
                ParticipantId = partFinalized2,
                TeamId = null,
                OwnerTypeCode = "INDIVIDUAL",
                Title = "FinGuard AI Assistant",
                StatusCode = SubmissionStatus.Finalized,
                LastVersionNumber = 1,
                LatestSubmittedAt = now.AddDays(-41),
                CreatedByUserId = memberUser3,
                UpdatedByUserId = memberUser3,
                CreatedAt = now.AddDays(-48),
                UpdatedAt = now.AddDays(-41)
            },
            new Submission
            {
                SubmissionId = subVoting1,
                CompetitionId = compVoting,
                ParticipantId = partVoting1,
                TeamId = null,
                OwnerTypeCode = "INDIVIDUAL",
                Title = "Inclusive UX Kit",
                StatusCode = SubmissionStatus.Submitted,
                LastVersionNumber = 1,
                LatestSubmittedAt = now.AddDays(-6),
                CreatedByUserId = memberUser3,
                UpdatedByUserId = memberUser3,
                CreatedAt = now.AddDays(-12),
                UpdatedAt = now.AddDays(-6)
            },
            new Submission
            {
                SubmissionId = subVoting2,
                CompetitionId = compVoting,
                ParticipantId = partVoting2,
                TeamId = null,
                OwnerTypeCode = "INDIVIDUAL",
                Title = "No-Code Journey Mapper",
                StatusCode = SubmissionStatus.Submitted,
                LastVersionNumber = 1,
                LatestSubmittedAt = now.AddDays(-6),
                CreatedByUserId = memberUser1,
                UpdatedByUserId = memberUser1,
                CreatedAt = now.AddDays(-12),
                UpdatedAt = now.AddDays(-6)
            },
            new Submission
            {
                SubmissionId = subClosed1,
                CompetitionId = compClosed,
                ParticipantId = null,
                TeamId = teamClosed,
                OwnerTypeCode = "TEAM",
                Title = "Data Insight Engine",
                StatusCode = SubmissionStatus.Finalized,
                LastVersionNumber = 1,
                LatestSubmittedAt = now.AddDays(-75),
                CreatedByUserId = randomUser0,
                UpdatedByUserId = randomUser0,
                CreatedAt = now.AddDays(-80),
                UpdatedAt = now.AddDays(-75)
            }
        ];

        private static List<SubmissionVersion> GetSubmissionVersions(DateTime now) =>
        [
            new SubmissionVersion
            {
                SubmissionVersionId = subVersionGrading1,
                SubmissionId = subGrading1,
                VersionNumber = 1,
                SubmittedByUserId = randomUser2,
                SubmittedAt = now.AddDays(-24),
                VersionLabel = "v1",
                Title = "Smart CI Orchestration",
                Summary = "Initial architecture and benchmark pipeline.",
                SourceCodeUrl = "https://github.com/licos/smart-ci-v1",
                DemoUrl = "https://demo.licos.dev/smart-ci-v1",
                IsValid = true,
                IsLate = false,
                CreatedAt = now.AddDays(-24)
            },
            new SubmissionVersion
            {
                SubmissionVersionId = subVersionGrading1V2,
                SubmissionId = subGrading1,
                VersionNumber = 2,
                SubmittedByUserId = randomUser2,
                SubmittedAt = now.AddDays(-19),
                VersionLabel = "v2",
                Title = "Smart CI Orchestration",
                Summary = "Improved reliability and fallback strategy.",
                SourceCodeUrl = "https://github.com/licos/smart-ci-v2",
                DemoUrl = "https://demo.licos.dev/smart-ci-v2",
                ReleaseNotes = "Added staged rollback and monitoring dashboard.",
                IsValid = true,
                IsLate = false,
                CreatedAt = now.AddDays(-19)
            },
            new SubmissionVersion
            {
                SubmissionVersionId = subVersionGrading2,
                SubmissionId = subGrading2,
                VersionNumber = 1,
                SubmittedByUserId = randomUser0,
                SubmittedAt = now.AddDays(-19),
                VersionLabel = "v1",
                Title = "Runtime Safety Analyzer",
                Summary = "Static and dynamic safety scanner.",
                SourceCodeUrl = "https://github.com/licos/runtime-safety-analyzer",
                DemoUrl = "https://demo.licos.dev/runtime-safety",
                IsValid = true,
                IsLate = false,
                CreatedAt = now.AddDays(-19)
            },
            new SubmissionVersion
            {
                SubmissionVersionId = subVersionGrading3,
                SubmissionId = subGrading3,
                VersionNumber = 1,
                SubmittedByUserId = memberUser2,
                SubmittedAt = now.AddDays(-20),
                VersionLabel = "v1",
                Title = "Testability Refactor Kit",
                Summary = "Pattern library for maintainable modules.",
                SourceCodeUrl = "https://github.com/licos/testability-refactor-kit",
                DemoUrl = "https://demo.licos.dev/refactor-kit",
                IsValid = true,
                IsLate = false,
                CreatedAt = now.AddDays(-20)
            },
            new SubmissionVersion
            {
                SubmissionVersionId = subVersionFinalized1,
                SubmissionId = subFinalized1,
                VersionNumber = 1,
                SubmittedByUserId = memberUser1,
                SubmittedAt = now.AddDays(-41),
                VersionLabel = "v1",
                Title = "Risk-Aware Credit Engine",
                Summary = "Hybrid risk scoring with explainability.",
                SourceCodeUrl = "https://github.com/licos/risk-aware-credit-engine",
                DemoUrl = "https://demo.licos.dev/risk-credit",
                IsValid = true,
                IsLate = false,
                CreatedAt = now.AddDays(-41)
            },
            new SubmissionVersion
            {
                SubmissionVersionId = subVersionFinalized2,
                SubmissionId = subFinalized2,
                VersionNumber = 1,
                SubmittedByUserId = memberUser3,
                SubmittedAt = now.AddDays(-41),
                VersionLabel = "v1",
                Title = "FinGuard AI Assistant",
                Summary = "Conversational financial policy assistant.",
                SourceCodeUrl = "https://github.com/licos/finguard-ai",
                DemoUrl = "https://demo.licos.dev/finguard",
                IsValid = true,
                IsLate = false,
                CreatedAt = now.AddDays(-41)
            },
            new SubmissionVersion
            {
                SubmissionVersionId = subVersionVoting1,
                SubmissionId = subVoting1,
                VersionNumber = 1,
                SubmittedByUserId = memberUser3,
                SubmittedAt = now.AddDays(-6),
                VersionLabel = "v1",
                Title = "Inclusive UX Kit",
                Summary = "Accessible design pattern toolkit.",
                SourceCodeUrl = "https://github.com/licos/inclusive-ux-kit",
                DemoUrl = "https://demo.licos.dev/inclusive-ux",
                IsValid = true,
                IsLate = false,
                CreatedAt = now.AddDays(-6)
            },
            new SubmissionVersion
            {
                SubmissionVersionId = subVersionVoting2,
                SubmissionId = subVoting2,
                VersionNumber = 1,
                SubmittedByUserId = memberUser1,
                SubmittedAt = now.AddDays(-6),
                VersionLabel = "v1",
                Title = "No-Code Journey Mapper",
                Summary = "Visual journey mapping for product teams.",
                SourceCodeUrl = "https://github.com/licos/no-code-journey-mapper",
                DemoUrl = "https://demo.licos.dev/journey-mapper",
                IsValid = true,
                IsLate = false,
                CreatedAt = now.AddDays(-6)
            },
            new SubmissionVersion
            {
                SubmissionVersionId = subVersionClosed1,
                SubmissionId = subClosed1,
                VersionNumber = 1,
                SubmittedByUserId = randomUser0,
                SubmittedAt = now.AddDays(-75),
                VersionLabel = "v1-final",
                Title = "Data Insight Engine",
                Summary = "Comprehensive data analytics suite for historical reporting.",
                SourceCodeUrl = "https://github.com/licos/data-insight-engine",
                DemoUrl = "https://demo.licos.dev/data-insight",
                IsValid = true,
                IsLate = false,
                CreatedAt = now.AddDays(-75)
            }
        ];

        private static List<SubmissionLike> GetSubmissionLikes(DateTime now) =>
        [
            new SubmissionLike { SubmissionLikeId = Guid.NewGuid(), CompetitionId = compVoting, SubmissionId = subVoting1, LikedByUserId = memberUser1, IsActive = true, LikedAt = now.AddDays(-2), CreatedAt = now.AddDays(-2) },
            new SubmissionLike { SubmissionLikeId = Guid.NewGuid(), CompetitionId = compVoting, SubmissionId = subVoting1, LikedByUserId = randomUser8, IsActive = true, LikedAt = now.AddDays(-1), CreatedAt = now.AddDays(-1) },
            new SubmissionLike { SubmissionLikeId = Guid.NewGuid(), CompetitionId = compVoting, SubmissionId = subVoting1, LikedByUserId = randomUser9, IsActive = true, LikedAt = now.AddHours(-10), CreatedAt = now.AddHours(-10) },
            new SubmissionLike { SubmissionLikeId = Guid.NewGuid(), CompetitionId = compVoting, SubmissionId = subVoting2, LikedByUserId = memberUser3, IsActive = true, LikedAt = now.AddDays(-2), CreatedAt = now.AddDays(-2) },
            new SubmissionLike { SubmissionLikeId = Guid.NewGuid(), CompetitionId = compVoting, SubmissionId = subVoting2, LikedByUserId = memberUser4, IsActive = true, LikedAt = now.AddHours(-12), CreatedAt = now.AddHours(-12) },
            new SubmissionLike { SubmissionLikeId = Guid.NewGuid(), CompetitionId = compVoting, SubmissionId = subVoting2, LikedByUserId = randomUser8, IsActive = false, LikedAt = now.AddDays(-3), UnlikedAt = now.AddDays(-1), CreatedAt = now.AddDays(-3) },
            new SubmissionLike { SubmissionLikeId = Guid.NewGuid(), CompetitionId = compFinalized, SubmissionId = subFinalized1, LikedByUserId = randomUser0, IsActive = true, LikedAt = now.AddDays(-3), CreatedAt = now.AddDays(-3) },
            new SubmissionLike { SubmissionLikeId = Guid.NewGuid(), CompetitionId = compFinalized, SubmissionId = subFinalized1, LikedByUserId = randomUser1, IsActive = true, LikedAt = now.AddDays(-3), CreatedAt = now.AddDays(-3) },
            new SubmissionLike { SubmissionLikeId = Guid.NewGuid(), CompetitionId = compFinalized, SubmissionId = subFinalized2, LikedByUserId = randomUser2, IsActive = true, LikedAt = now.AddDays(-3), CreatedAt = now.AddDays(-3) }
        ];

        private static List<JudgeScoreSheet> GetJudgeScoreSheets(DateTime now) =>
        [
            new JudgeScoreSheet
            {
                JudgeScoreSheetId = sheetFinalized1,
                CompetitionId = compFinalized,
                SubmissionId = subFinalized1,
                ScoredVersionId = subVersionFinalized1,
                JudgeUserId = explicitUser,
                JudgeComment = "Strong execution with clear risk controls.",
                RawTotalScore = 341m,
                NormalizedScore = 85.60m,
                IsFinalized = true,
                FinalizedAt = now.AddDays(-3),
                CreatedAt = now.AddDays(-3),
                UpdatedAt = now.AddDays(-3)
            },
            new JudgeScoreSheet
            {
                JudgeScoreSheetId = sheetFinalized2,
                CompetitionId = compFinalized,
                SubmissionId = subFinalized2,
                ScoredVersionId = subVersionFinalized2,
                JudgeUserId = explicitUser,
                JudgeComment = "Promising concept, but delivery maturity is lower.",
                RawTotalScore = 292m,
                NormalizedScore = 73.40m,
                IsFinalized = true,
                FinalizedAt = now.AddDays(-3),
                CreatedAt = now.AddDays(-3),
                UpdatedAt = now.AddDays(-3)
            },
            new JudgeScoreSheet
            {
                JudgeScoreSheetId = sheetGrading1,
                CompetitionId = compGrading,
                SubmissionId = subGrading1,
                ScoredVersionId = subVersionGrading1V2,
                JudgeUserId = explicitUser,
                JudgeComment = "Consistent quality and reliable architecture.",
                RawTotalScore = 247m,
                NormalizedScore = 82.70m,
                IsFinalized = true,
                FinalizedAt = now.AddDays(-4),
                CreatedAt = now.AddDays(-4),
                UpdatedAt = now.AddDays(-4)
            },
            new JudgeScoreSheet
            {
                JudgeScoreSheetId = sheetGrading2,
                CompetitionId = compGrading,
                SubmissionId = subGrading2,
                ScoredVersionId = subVersionGrading2,
                JudgeUserId = explicitUser,
                JudgeComment = "Adequate execution but limited impact evidence.",
                RawTotalScore = 210m,
                NormalizedScore = 69.80m,
                IsFinalized = true,
                FinalizedAt = now.AddDays(-4),
                CreatedAt = now.AddDays(-4),
                UpdatedAt = now.AddDays(-4)
            },
            new JudgeScoreSheet
            {
                JudgeScoreSheetId = sheetGrading3,
                CompetitionId = compGrading,
                SubmissionId = subGrading3,
                ScoredVersionId = subVersionGrading3,
                JudgeUserId = explicitUser,
                JudgeComment = "Excellent design tradeoffs and measurable outcomes.",
                RawTotalScore = 270m,
                NormalizedScore = 90.30m,
                IsFinalized = true,
                FinalizedAt = now.AddDays(-4),
                CreatedAt = now.AddDays(-4),
                UpdatedAt = now.AddDays(-4)
            },
            new JudgeScoreSheet
            {
                JudgeScoreSheetId = sheetGradingIncomplete1,
                CompetitionId = compGrading,
                SubmissionId = subGrading1,
                ScoredVersionId = subVersionGrading1V2,
                JudgeUserId = mentorUser,
                JudgeComment = "Initial review in progress, technical aspect looks solid but need to check demo.",
                RawTotalScore = 85m,
                NormalizedScore = 28.33m,
                IsFinalized = false,
                CreatedAt = now.AddDays(-1),
                UpdatedAt = now.AddDays(-1)
            }
        ];

        private static List<JudgeScoreItem> GetJudgeScoreItems(DateTime now) =>
        [
            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = sheetGrading1, CriterionId = critGradingTech, RawScore = 85m, Comment = "Clean architecture.", CreatedAt = now.AddDays(-4) },
            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = sheetGrading1, CriterionId = critGradingExecution, RawScore = 82m, Comment = "Good automation depth.", CreatedAt = now.AddDays(-4) },
            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = sheetGrading1, CriterionId = critGradingImpact, RawScore = 80m, Comment = "Practical value demonstrated.", CreatedAt = now.AddDays(-4) },

            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = sheetGrading2, CriterionId = critGradingTech, RawScore = 70m, Comment = "Solid baseline.", CreatedAt = now.AddDays(-4) },
            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = sheetGrading2, CriterionId = critGradingExecution, RawScore = 68m, Comment = "Some incomplete modules.", CreatedAt = now.AddDays(-4) },
            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = sheetGrading2, CriterionId = critGradingImpact, RawScore = 72m, Comment = "Impact needs validation.", CreatedAt = now.AddDays(-4) },

            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = sheetGrading3, CriterionId = critGradingTech, RawScore = 92m, Comment = "Excellent code quality.", CreatedAt = now.AddDays(-4) },
            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = sheetGrading3, CriterionId = critGradingExecution, RawScore = 90m, Comment = "Reliable execution.", CreatedAt = now.AddDays(-4) },
            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = sheetGrading3, CriterionId = critGradingImpact, RawScore = 88m, Comment = "Clear impact metrics.", CreatedAt = now.AddDays(-4) },

            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = sheetFinalized1, CriterionId = critFinalTech, RawScore = 88m, Comment = "Robust technical core.", CreatedAt = now.AddDays(-3) },
            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = sheetFinalized1, CriterionId = critFinalPresent, RawScore = 84m, Comment = "Clear storytelling.", CreatedAt = now.AddDays(-3) },
            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = sheetFinalized1, CriterionId = critFinalOriginal, RawScore = 86m, Comment = "Original approach.", CreatedAt = now.AddDays(-3) },
            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = sheetFinalized1, CriterionId = critFinalImpact, RawScore = 83m, Comment = "Strong projected impact.", CreatedAt = now.AddDays(-3) },

            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = sheetFinalized2, CriterionId = critFinalTech, RawScore = 76m, Comment = "Good baseline implementation.", CreatedAt = now.AddDays(-3) },
            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = sheetFinalized2, CriterionId = critFinalPresent, RawScore = 72m, Comment = "Presentation could be tighter.", CreatedAt = now.AddDays(-3) },
            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = sheetFinalized2, CriterionId = critFinalOriginal, RawScore = 70m, Comment = "Moderately novel.", CreatedAt = now.AddDays(-3) },
            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = sheetFinalized2, CriterionId = critFinalImpact, RawScore = 74m, Comment = "Impact assumptions need evidence.", CreatedAt = now.AddDays(-3) },

            new JudgeScoreItem { JudgeScoreItemId = Guid.NewGuid(), JudgeScoreSheetId = sheetGradingIncomplete1, CriterionId = critGradingTech, RawScore = 85m, Comment = "Well structured code.", CreatedAt = now.AddDays(-1) }
        ];

        private static List<OfficialScore> GetOfficialScores(DateTime now) =>
        [
            new OfficialScore
            {
                OfficialScoreId = officialScoreFinalized1,
                CompetitionId = compFinalized,
                SubmissionId = subFinalized1,
                ScoredVersionId = subVersionFinalized1,
                ConsensusSummary = "Strong across all weighted dimensions.",
                OrganizerRawScore = 341m,
                OrganizerNormalizedScore = 85.60m,
                LikeCount = 2,
                LikeNormalizedScore = 100m,
                FinalScore = 89.92m,
                RankNumber = 1,
                IsPublished = true,
                PublishedAt = now.AddDays(-2),
                FinalizedAt = now.AddDays(-2),
                FinalizedByUserId = organizerUser,
                UpdatedByUserId = organizerUser,
                CreatedAt = now.AddDays(-2),
                UpdatedAt = now.AddDays(-2)
            },
            new OfficialScore
            {
                OfficialScoreId = officialScoreFinalized2,
                CompetitionId = compFinalized,
                SubmissionId = subFinalized2,
                ScoredVersionId = subVersionFinalized2,
                ConsensusSummary = "Good proposal but lower weighted and like score.",
                OrganizerRawScore = 292m,
                OrganizerNormalizedScore = 73.40m,
                LikeCount = 1,
                LikeNormalizedScore = 50m,
                FinalScore = 66.38m,
                RankNumber = 2,
                IsPublished = true,
                PublishedAt = now.AddDays(-2),
                FinalizedAt = now.AddDays(-2),
                FinalizedByUserId = organizerUser,
                UpdatedByUserId = organizerUser,
                CreatedAt = now.AddDays(-2),
                UpdatedAt = now.AddDays(-2)
            },
            new OfficialScore
            {
                OfficialScoreId = officialScoreClosed1,
                CompetitionId = compClosed,
                SubmissionId = subClosed1,
                ScoredVersionId = subVersionClosed1,
                ConsensusSummary = "Excellent analytical depth and historical data handling.",
                OrganizerRawScore = 385m,
                OrganizerNormalizedScore = 96.50m,
                LikeCount = 15,
                LikeNormalizedScore = 95m,
                FinalScore = 96.20m,
                RankNumber = 1,
                IsPublished = true,
                PublishedAt = now.AddDays(-58),
                FinalizedAt = now.AddDays(-58),
                FinalizedByUserId = organizerUser,
                UpdatedByUserId = organizerUser,
                CreatedAt = now.AddDays(-58),
                UpdatedAt = now.AddDays(-58)
            }
        ];

        private static List<Conversation> GetConversations(DateTime now) =>
        [
            new Conversation
            {
                ConversationId = convGeneralOpenTeam,
                CompetitionId = compOpenTeam,
                ConversationTypeCode = ConversationTypeCode.GROUP,
                Title = "Alpha-1 Registration Discussion",
                InitiatorUserId = memberUser1,
                CreatedByUserId = memberUser1,
                IsClosed = false,
                LastMessageAt = now.AddHours(-1),
                CreatedAt = now.AddDays(-1),
                UpdatedAt = now.AddHours(-1)
            },
            new Conversation
            {
                ConversationId = convDirectFinalized,
                CompetitionId = compFinalized,
                ConversationTypeCode = ConversationTypeCode.PRIVATE,
                Title = "Support Thread - User #1003",
                InitiatorUserId = memberUser3,
                CreatedByUserId = memberUser3,
                IsClosed = false,
                LastMessageAt = now.AddHours(-5),
                CreatedAt = now.AddDays(-3),
                UpdatedAt = now.AddHours(-5)
            },
            new Conversation
            {
                ConversationId = convAppealFinalized1,
                CompetitionId = compFinalized,
                ConversationTypeCode = ConversationTypeCode.APPEAL,
                Title = "Appeal Case #7001 - Scoring Review",
                InitiatorUserId = memberUser3,
                CreatedByUserId = memberUser3,
                IsClosed = false,
                LastMessageAt = now.AddHours(-3),
                CreatedAt = now.AddDays(-2),
                UpdatedAt = now.AddHours(-3)
            },
            new Conversation
            {
                ConversationId = convAppealResolved1,
                CompetitionId = compFinalized,
                ConversationTypeCode = ConversationTypeCode.APPEAL,
                Title = "Appeal Case #7002 - Rank Conflict",
                InitiatorUserId = memberUser2,
                CreatedByUserId = memberUser2,
                IsClosed = false,
                LastMessageAt = now.AddDays(-2),
                CreatedAt = now.AddDays(-5),
                UpdatedAt = now.AddDays(-2)
            },
            new Conversation
            {
                ConversationId = convAppealRejected1,
                CompetitionId = compFinalized,
                ConversationTypeCode = ConversationTypeCode.APPEAL,
                Title = "Appeal Case #7003 - Criteria Query",
                InitiatorUserId = memberUser3,
                CreatedByUserId = memberUser3,
                IsClosed = true,
                LastMessageAt = now.AddDays(-1),
                CreatedAt = now.AddDays(-4),
                UpdatedAt = now.AddDays(-1)
            },
            new Conversation
            {
                ConversationId = convAppealPending1,
                CompetitionId = compFinalized,
                ConversationTypeCode = ConversationTypeCode.APPEAL,
                Title = "Appeal Case #7004 - Logic Test",
                InitiatorUserId = memberUser1,
                CreatedByUserId = memberUser1,
                IsClosed = false,
                LastMessageAt = now.AddHours(-2),
                CreatedAt = now.AddHours(-2),
                UpdatedAt = now.AddHours(-1)
            }
        ];

        private static List<ConversationParticipant> GetConversationParticipants(DateTime now) =>
        [
            new ConversationParticipant { ConversationParticipantId = Guid.NewGuid(), ConversationId = convGeneralOpenTeam, UserId = organizerUser, ParticipantRoleCode = "ORGANIZER", JoinedAt = now.AddDays(-1), LastReadAt = now.AddHours(-1), IsActive = true },
            new ConversationParticipant { ConversationParticipantId = Guid.NewGuid(), ConversationId = convGeneralOpenTeam, UserId = memberUser1, ParticipantRoleCode = "MEMBER", JoinedAt = now.AddHours(-20), LastReadAt = now.AddHours(-2), IsActive = true },
            new ConversationParticipant { ConversationParticipantId = Guid.NewGuid(), ConversationId = convGeneralOpenTeam, UserId = memberUser2, ParticipantRoleCode = "MEMBER", JoinedAt = now.AddHours(-18), LastReadAt = now.AddHours(-4), IsActive = true },

            new ConversationParticipant { ConversationParticipantId = Guid.NewGuid(), ConversationId = convDirectFinalized, UserId = memberUser3, ParticipantRoleCode = "MEMBER", JoinedAt = now.AddDays(-3), LastReadAt = now.AddHours(-5), IsActive = true },
            new ConversationParticipant { ConversationParticipantId = Guid.NewGuid(), ConversationId = convDirectFinalized, UserId = organizerUser, ParticipantRoleCode = "ORGANIZER", JoinedAt = now.AddDays(-3), LastReadAt = now.AddHours(-6), IsActive = true },

            // Appeal Case 1
            new ConversationParticipant { ConversationParticipantId = Guid.NewGuid(), ConversationId = convAppealFinalized1, UserId = memberUser3, ParticipantRoleCode = "MEMBER", JoinedAt = now.AddDays(-2), LastReadAt = now.AddHours(-2), IsActive = true },
            new ConversationParticipant { ConversationParticipantId = Guid.NewGuid(), ConversationId = convAppealFinalized1, UserId = organizerUser, ParticipantRoleCode = "ORGANIZER", JoinedAt = now.AddDays(-2), LastReadAt = now.AddHours(-3), IsActive = true },
            new ConversationParticipant { ConversationParticipantId = Guid.NewGuid(), ConversationId = convAppealFinalized1, UserId = explicitUser, ParticipantRoleCode = "ORGANIZER", JoinedAt = now.AddDays(-2), LastReadAt = now.AddHours(-4), IsActive = true },

            // Appeal Case 2
            new ConversationParticipant { ConversationParticipantId = Guid.NewGuid(), ConversationId = convAppealResolved1, UserId = memberUser2, ParticipantRoleCode = "MEMBER", JoinedAt = now.AddDays(-5), LastReadAt = now.AddDays(-2), IsActive = true },
            new ConversationParticipant { ConversationParticipantId = Guid.NewGuid(), ConversationId = convAppealResolved1, UserId = explicitUser, ParticipantRoleCode = "ORGANIZER", JoinedAt = now.AddDays(-5), LastReadAt = now.AddDays(-3), IsActive = true },

            // Appeal Case 3
            new ConversationParticipant { ConversationParticipantId = Guid.NewGuid(), ConversationId = convAppealRejected1, UserId = memberUser3, ParticipantRoleCode = "MEMBER", JoinedAt = now.AddDays(-4), LastReadAt = now.AddDays(-1), IsActive = true },
            new ConversationParticipant { ConversationParticipantId = Guid.NewGuid(), ConversationId = convAppealRejected1, UserId = explicitUser, ParticipantRoleCode = "ORGANIZER", JoinedAt = now.AddDays(-4), LastReadAt = now.AddDays(-2), IsActive = true },

            // Appeal Case 4
            new ConversationParticipant { ConversationParticipantId = Guid.NewGuid(), ConversationId = convAppealPending1, UserId = memberUser1, ParticipantRoleCode = "MEMBER", JoinedAt = now.AddHours(-2), LastReadAt = now.AddHours(-1), IsActive = true },
            new ConversationParticipant { ConversationParticipantId = Guid.NewGuid(), ConversationId = convAppealPending1, UserId = organizerUser, ParticipantRoleCode = "ORGANIZER", JoinedAt = now.AddHours(-2), LastReadAt = null, IsActive = true }
        ];

        private static List<Message> GetMessages(DateTime now) =>
        [
            new Message { MessageId = msgGeneral1, ConversationId = convGeneralOpenTeam, SenderUserId = organizerUser, Body = "Welcome to the competition chat.", SentAt = now.AddHours(-6) },
            new Message { MessageId = msgGeneral2, ConversationId = convGeneralOpenTeam, SenderUserId = memberUser1, Body = "Our team is ready for registration review.", SentAt = now.AddHours(-1) },
            new Message { MessageId = msgDirect1, ConversationId = convDirectFinalized, SenderUserId = memberUser3, Body = "I need details about my scoring breakdown.", SentAt = now.AddHours(-7) },
            new Message { MessageId = msgDirect2, ConversationId = convDirectFinalized, SenderUserId = organizerUser, Body = "Please open an appeal thread and include specific points.", SentAt = now.AddHours(-5) },
            new Message { MessageId = msgAppeal1, ConversationId = convAppealFinalized1, SenderUserId = memberUser3, Body = "Requesting review of presentation criterion.", SentAt = now.AddHours(-4) },
            new Message { MessageId = msgAppeal2, ConversationId = convAppealFinalized1, SenderUserId = explicitUser, Body = "Received. Judge review is in progress.", SentAt = now.AddHours(-3) }
        ];

        private static List<MessageRead> GetMessageReads(DateTime now) =>
        [
            new MessageRead { MessageReadId = Guid.NewGuid(), MessageId = msgGeneral1, UserId = memberUser1, ReadAt = now.AddHours(-2) },
            new MessageRead { MessageReadId = Guid.NewGuid(), MessageId = msgGeneral2, UserId = organizerUser, ReadAt = now.AddMinutes(-30) },
            new MessageRead { MessageReadId = Guid.NewGuid(), MessageId = msgDirect1, UserId = organizerUser, ReadAt = now.AddHours(-5) },
            new MessageRead { MessageReadId = Guid.NewGuid(), MessageId = msgAppeal1, UserId = explicitUser, ReadAt = now.AddHours(-3) }
        ];

        private static List<AppealCase> GetAppealCases(DateTime now) =>
        [
            new AppealCase
            {
                AppealCaseId = appealCaseFinalized1,
                CompetitionId = compFinalized,
                SubmissionId = subFinalized2,
                RequesterUserId = memberUser3,
                DirectConversationId = convAppealFinalized1,
                OfficialScoreId = officialScoreFinalized2,
                StatusCode = "PROCESSING",
                SubmittedAt = now.AddDays(-1),
                DueAt = now.AddDays(3),
                AssignedOrganizerUserId = organizerUser,
                AppealReason = "Please review the presentation and originality scores.",
                ResolutionSummary = null,
                ResolvedAt = null,
                ClosedAt = null,
                OldFinalScore = 66.38m,
                OldRankNumber = 2,
                FinalResolvedScore = null,
                TotalJudgesRequired = 1,
                TotalJudgesResponded = 0,
                CreatedAt = now.AddDays(-1),
                UpdatedAt = now.AddHours(-3)
            },
            new AppealCase
            {
                AppealCaseId = appealCaseResolved1,
                CompetitionId = compFinalized,
                SubmissionId = subFinalized1,
                RequesterUserId = memberUser1,
                DirectConversationId = convAppealResolved1,
                OfficialScoreId = officialScoreFinalized1,
                StatusCode = "CLOSED",
                SubmittedAt = now.AddDays(-5),
                DueAt = now.AddDays(-2),
                AssignedOrganizerUserId = explicitUser,
                AppealReason = "Minor typo in technical score calculation.",
                ResolutionSummary = "The score was verified and adjusted slightly to reflect correct criteria weighting.",
                ResolvedAt = now.AddDays(-3),
                ClosedAt = now.AddDays(-2),
                OldFinalScore = 88.50m,
                OldRankNumber = 1,
                FinalResolvedScore = 89.92m,
                TotalJudgesRequired = 1,
                TotalJudgesResponded = 1,
                CreatedAt = now.AddDays(-5),
                UpdatedAt = now.AddDays(-2)
            },
            new AppealCase
            {
                AppealCaseId = appealCaseRejected1,
                CompetitionId = compFinalized,
                SubmissionId = subFinalized1,
                RequesterUserId = memberUser1,
                DirectConversationId = convAppealRejected1,
                OfficialScoreId = officialScoreFinalized1,
                StatusCode = "CLOSED",
                SubmittedAt = now.AddDays(-5),
                DueAt = now.AddDays(-2),
                AssignedOrganizerUserId = explicitUser,
                AppealReason = "The technical score doesn't reflect the complexity of our AI model.",
                ResolutionSummary = "The appeal was rejected as the judge verified that the model complexity was already fully accounted for in the original technical score.",
                ResolvedAt = now.AddDays(-2),
                ClosedAt = now.AddDays(-1),
                OldFinalScore = 73.40m,
                OldRankNumber = 2,
                FinalResolvedScore = 73.40m,
                TotalJudgesRequired = 1,
                TotalJudgesResponded = 1,
                CreatedAt = now.AddDays(-4),
                UpdatedAt = now.AddDays(-1)
            },
            new AppealCase
            {
                AppealCaseId = appealCasePending1,
                CompetitionId = compFinalized,
                SubmissionId = subFinalized1,
                RequesterUserId = memberUser1,
                DirectConversationId = convAppealPending1,
                StatusCode = "PENDING",
                SubmittedAt = now.AddHours(-2),
                DueAt = now.AddDays(2),
                AppealReason = "Pending appeal for organizer resolve test.",
                TotalJudgesRequired = 1,
                TotalJudgesResponded = 0,
                CreatedAt = now.AddHours(-2),
                UpdatedAt = now.AddHours(-1)
            }
        ];

        private static List<AppealEvent> GetAppealEvents(DateTime now) =>
        [
            new AppealEvent
            {
                AppealEventId = Guid.NewGuid(),
                AppealCaseId = appealCaseFinalized1,
                EventTypeCode = "SUBMITTED",
                EventByUserId = memberUser3,
                EventAt = now.AddDays(-1),
                EventNote = "Appeal submitted for presentation component.",
                OldValue = "66.38",
                NewValue = null
            },
            new AppealEvent
            {
                AppealEventId = Guid.NewGuid(),
                AppealCaseId = appealCaseFinalized1,
                EventTypeCode = "REVIEW_REQUESTED",
                EventByUserId = organizerUser,
                EventAt = now.AddHours(-6),
                EventNote = "Organizer requested assigned judge review.",
                OldValue = null,
                NewValue = null
            },
            new AppealEvent
            {
                AppealEventId = Guid.NewGuid(),
                AppealCaseId = appealCaseResolved1,
                EventTypeCode = "SUBMITTED",
                EventByUserId = memberUser1,
                EventAt = now.AddDays(-5),
                EventNote = "Initial appeal submitted.",
                OldValue = "88.50",
                NewValue = null
            },
            new AppealEvent
            {
                AppealEventId = Guid.NewGuid(),
                AppealCaseId = appealCaseResolved1,
                EventTypeCode = "RESOLVED",
                EventByUserId = explicitUser,
                EventAt = now.AddDays(-3),
                EventNote = "Organizer reviewed and accepted the calculation fix.",
                OldValue = "88.50",
                NewValue = "89.92"
            },
            new AppealEvent
            {
                AppealEventId = Guid.NewGuid(),
                AppealCaseId = appealCaseResolved1,
                EventTypeCode = "CLOSED",
                EventByUserId = explicitUser,
                EventAt = now.AddDays(-2),
                EventNote = "Case closed after confirmation from participant.",
                OldValue = null,
                NewValue = null
            },
            new AppealEvent
            {
                AppealEventId = appealEventRejected1_Submitted,
                AppealCaseId = appealCaseRejected1,
                EventTypeCode = "SUBMITTED",
                EventByUserId = memberUser3,
                EventAt = now.AddDays(-4),
                EventNote = "Appeal submitted for AI model technical score.",
                OldValue = "73.40",
                NewValue = null
            },
            new AppealEvent
            {
                AppealEventId = appealEventRejected1_Reviewed,
                AppealCaseId = appealCaseRejected1,
                EventTypeCode = "REVIEWED",
                EventByUserId = explicitUser,
                EventAt = now.AddDays(-3),
                EventNote = "Judge confirmed the original score matches the criteria.",
                OldValue = null,
                NewValue = null
            },
            new AppealEvent
            {
                AppealEventId = appealEventRejected1_Rejected,
                AppealCaseId = appealCaseRejected1,
                EventTypeCode = "REJECTED",
                EventByUserId = explicitUser,
                EventAt = now.AddDays(-2),
                EventNote = "Appeal rejected by organizer.",
                OldValue = "73.40",
                NewValue = "73.40"
            }
        ];

        private static List<PrizeReward> GetPrizeRewards() =>
        [
            new PrizeReward { PrizeRewardId = Guid.NewGuid(), PrizeId = prizeGrand, RewardName = "Gold Trophy", Description = "Champion trophy and plaque", Quantity = 1, Value = 5_000_000m, ImageId = mediaRewardImage },
            new PrizeReward { PrizeRewardId = Guid.NewGuid(), PrizeId = prizeRunnerUp, RewardName = "Silver Trophy", Description = "Runner-up trophy", Quantity = 1, Value = 2_000_000m, ImageId = mediaRewardImage }
        ];

        private static List<PrizeAward> GetPrizeAwards(DateTime now) =>
        [
            new PrizeAward
            {
                PrizeAwardId = prizeAward1,
                CompetitionId = compFinalized,
                PrizeId = prizeGrand,
                UserId = memberUser1,
                SubmissionId = subFinalized1,
                TeamId = null,
                AwardNote = "Winner",
                AwardedByUserId = organizerUser,
                AwardedAt = now.AddDays(-1),
                IsAwarded = true,
                MediaId = null
            },
            new PrizeAward
            {
                PrizeAwardId = prizeAward2,
                CompetitionId = compFinalized,
                PrizeId = prizeRunnerUp,
                UserId = memberUser3,
                SubmissionId = subFinalized2,
                TeamId = null,
                AwardNote = "Runner up",
                AwardedByUserId = organizerUser,
                AwardedAt = now.AddDays(-1),
                IsAwarded = true,
                MediaId = null
            }
        ];

        private static List<IssuedCertificate> GetIssuedCertificates(DateTime now) =>
        [
            new IssuedCertificate
            {
                IssuedCertificateId = Guid.NewGuid(),
                CertificateCode = "CERT-2026-0001",
                FileUrl = "https://res.cloudinary.com/dde0yrjar/image/upload/v1775274471/gijhtrsny4pnpudht9i9.png",
                IssuedToName = "Member Alpha",
                RecipientTypeCode = "USER",
                CompetitionId = compFinalized,
                CertificateTemplateId = certTemplateId1,
                UserId = memberUser1,
                SubmissionId = subFinalized1,
                PrizeAwardId = prizeAward1,
                IssuedByUserId = organizerUser,
                IssuedAt = now.AddDays(-1)
            },
            new IssuedCertificate
            {
                IssuedCertificateId = Guid.NewGuid(),
                CertificateCode = "CERT-2026-0002",
                FileUrl = "https://res.cloudinary.com/demo/raw/upload/v1/licos/certificates/CERT-2026-0002.pdf",
                IssuedToName = "Member Gamma",
                RecipientTypeCode = "USER",
                CompetitionId = compFinalized,
                CertificateTemplateId = certTemplateId1,
                UserId = memberUser3,
                SubmissionId = subFinalized2,
                PrizeAwardId = prizeAward2,
                IssuedByUserId = organizerUser,
                IssuedAt = now.AddDays(-1)
            },
            new IssuedCertificate
            {
                IssuedCertificateId = issuedCert1,
                CertificateCode = "CERT-2026-REAL",
                FileUrl = "https://res.cloudinary.com/dde0yrjar/image/upload/v1775274471/gijhtrsny4pnpudht9i9.png",
                IssuedToName = "Real Cert Test",
                RecipientTypeCode = "USER",
                CompetitionId = compFinalized,
                CertificateTemplateId = certTemplateId1,
                UserId = randomUser1,
                SubmissionId = subFinalized1,
                IssuedByUserId = organizerUser,
                IssuedAt = now.AddDays(-1)
            }
        ];

        private static List<Notification> GetNotifications(DateTime now) =>
        [
            new Notification { NotificationId = Guid.NewGuid(), ReceiverId = memberUser1, Title = "Competition Starts Soon", Message = "COMP01 registration is currently open.", Type = NotificationTypes.CompetitionReminder, IsRead = false, CreatedAt = now.AddHours(-3) },
            new Notification { NotificationId = Guid.NewGuid(), ReceiverId = memberUser4, Title = "Team Invitation", Message = "Tiny Team invited you to join COMP01.", Type = NotificationTypes.TeamInvitation, IsRead = false, CreatedAt = now.AddHours(-2) },
            new Notification { NotificationId = Guid.NewGuid(), ReceiverId = memberUser3, Title = "Result Published", Message = "Results for COMP04 are available.", Type = NotificationTypes.CompetitionResult, IsRead = true, CreatedAt = now.AddDays(-2) },
            new Notification { NotificationId = Guid.NewGuid(), ReceiverId = explicitUser, Title = "System Maintenance", Message = "Nightly maintenance will start at 02:00 UTC.", Type = NotificationTypes.SystemAlert, IsRead = true, CreatedAt = now.AddHours(-8) }
        ];

        private static List<PublicPost> GetPublicPosts(DateTime now) =>
        [
            new PublicPost
            {
                PublicPostId = Guid.NewGuid(),
                PostCode = "POST_01",
                Title = "Welcome to LICOS",
                Slug = "welcome-to-licos",
                Excerpt = "Kick-off announcement for this season.",
                ContentHtml = "<h1>Welcome to LICOS</h1><p>We are excited to launch the 2026 season.</p>",
                StatusCode = "PUBLISHED",
                PublishedAt = now.AddDays(-5),
                CreatedByUserId = organizerUser,
                UpdatedByUserId = organizerUser,
                CreatedAt = now.AddDays(-6),
                UpdatedAt = now.AddDays(-5)
            },
            new PublicPost
            {
                PublicPostId = Guid.NewGuid(),
                PostCode = "POST_02",
                Title = "Upcoming Events Draft",
                Slug = "upcoming-events-draft",
                Excerpt = "Working draft for next month calendar.",
                ContentHtml = "<p>Draft content for event calendar.</p>",
                StatusCode = "DRAFT",
                PublishedAt = null,
                CreatedByUserId = organizerUser,
                UpdatedByUserId = organizerUser,
                CreatedAt = now.AddDays(-1),
                UpdatedAt = now.AddHours(-4)
            }
        ];

        private static List<AuditLog> GetAuditLogs(DateTime now) =>
        [
            new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = organizerUser,
                ActionCode = "COMPETITION_CREATED",
                EntityTypeCode = "COMPETITION",
                EntityId = compOpenTeam,
                CompetitionId = compOpenTeam,
                CorrelationId = Guid.NewGuid(),
                DetailsJson = "{\"CompetitionCode\":\"COMP01\",\"Status\":\"REGISTRATION_OPEN\"}",
                OccurredAt = now.AddDays(-8)
            },
            new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = explicitUser,
                ActionCode = "SCORE_FINALIZED",
                EntityTypeCode = "SUBMISSION",
                EntityId = subFinalized1,
                CompetitionId = compFinalized,
                CorrelationId = Guid.NewGuid(),
                DetailsJson = "{\"FinalScore\":89.92,\"Rank\":1}",
                OccurredAt = now.AddDays(-2)
            },
            new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = memberUser3,
                ActionCode = "APPEAL_SUBMITTED",
                EntityTypeCode = "APPEAL_CASE",
                EntityId = appealCaseFinalized1,
                CompetitionId = compFinalized,
                CorrelationId = Guid.NewGuid(),
                DetailsJson = "{\"Reason\":\"Presentation score review\"}",
                OccurredAt = now.AddDays(-1)
            }
        ];
    }
}