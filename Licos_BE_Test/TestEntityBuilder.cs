using System;
using licos_be.Constants;
using licos_be.Models;

namespace Licos_BE_Test
{
    /// <summary>
    /// Factory helpers for creating valid test entities.
    /// Ensures all required non-null fields are populated so in-memory DB won't reject them.
    /// </summary>
    public static class TestEntityBuilder
    {
        public static User MakeUser(Guid userId, string fullName = "Test User", string email = "test@test.com") =>
            new User
            {
                UserId = userId,
                FullName = fullName,
                Email = email,
                Status = "Active",
                CreatedAt = DateTime.UtcNow,
                RowVersion = new byte[8]
            };

        public static Competition MakeCompetition(
            Guid compId,
            string title = "Test Comp",
            bool teamOnly = true,
            DateTime? registrationCloseAt = null,
            int? minTeamMembers = null,
            int? maxTeamMembers = null) =>
            new Competition
            {
                CompetitionId = compId,
                Title = title,
                CompetitionCode = Guid.NewGuid().ToString("N")[..8].ToUpper(),
                Slug = title.ToLower().Replace(" ", "-"),
                CreatedByUserId = Guid.Empty,
                StatusCode = CompetitionStatusCode.Open,
                ParticipationModeCode = teamOnly ? ParticipationMode.Team : ParticipationMode.Any,
                EvaluationModeCode = EvaluationMode.Judge,
                OrganizerWeightPct = 50,
                LikeWeightPct = 50,
                MinTeamMembers = minTeamMembers.HasValue ? (byte?)minTeamMembers.Value : null,
                MaxTeamMembers = maxTeamMembers.HasValue ? (byte?)maxTeamMembers.Value : null,
                RegistrationOpenAt = DateTime.Now.AddDays(-1),
                RegistrationCloseAt = registrationCloseAt ?? DateTime.Now.AddDays(10),
                SubmissionOpenAt = (registrationCloseAt ?? DateTime.Now.AddDays(10)).AddDays(1),
                SubmissionCloseAt = (registrationCloseAt ?? DateTime.Now.AddDays(10)).AddDays(15),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                RowVersion = new byte[8]
            };

        public static Team MakeTeam(Guid teamId, Guid compId, string teamName = "Test Team", byte status = 0) =>
            new Team
            {
                TeamId = teamId,
                CompetitionId = compId,
                TeamName = teamName,
                Status = status,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
    }
}
