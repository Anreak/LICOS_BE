using FluentAssertions;
using licos_be.DTOs;
using licos_be.Interfaces.Services;
using licos_be.Models;

namespace Licos_BE_Test.Services;

internal static class P0TestHelpers
{
    internal static DateTime UtcNowRounded() => DateTime.UtcNow.AddMilliseconds(-(DateTime.UtcNow.Millisecond));

    internal static CompetitionUpsertRequest BuildValidUpsertRequest(
        DateTime nowUtc,
        string? competitionCode = null,
        string participationModeCode = "TEAM",
        string evaluationModeCode = "WEIGHTED",
        string fundingSourceCode = "LAB",
        int? maxTeams = 10,
        int? appealReceptionDays = 5)
    {
        var registrationOpen = nowUtc.AddDays(1);
        var registrationClose = nowUtc.AddDays(5);
        var submissionOpen = nowUtc.AddDays(6);
        var submissionClose = nowUtc.AddDays(10);
        var votingOpen = nowUtc.AddDays(10);
        var votingClose = nowUtc.AddDays(12);
        var expectedResults = nowUtc.AddDays(13);

        var normalizedEvaluation = evaluationModeCode.ToUpperInvariant();
        var isOrganizerOnly = normalizedEvaluation == "ORGANIZER_ONLY";
        var isLikeOnly = normalizedEvaluation == "LIKE_ONLY";

        return new CompetitionUpsertRequest
        {
            CompetitionCode = competitionCode ?? $"COMP-{Guid.NewGuid():N}"[..20].ToUpperInvariant(),
            Title = "Cuoc thi test",
            Summary = "Tom tat",
            Description = "Mo ta",
            RulesText = "Noi dung the le",
            SubmissionDriveUrl = "https://drive.example.com/submission",
            BannerId = null,
            OrganizerJudgeUserIds = [],
            ParticipationModeCode = participationModeCode,
            EvaluationModeCode = evaluationModeCode,
            FundingSourceCode = fundingSourceCode,
            TotalBudgetVnd = 1_000_000m,
            OrganizerWeightPct = isOrganizerOnly ? 100m : (isLikeOnly ? 0m : 60m),
            LikeWeightPct = isOrganizerOnly ? 0m : (isLikeOnly ? 100m : 40m),
            MinTeamMembers = participationModeCode == "TEAM" ? (byte)2 : null,
            MaxTeamMembers = participationModeCode == "TEAM" ? (byte)5 : null,
            MaxTeams = participationModeCode == "TEAM" ? maxTeams : null,
            RegistrationOpenAt = registrationOpen,
            RegistrationCloseAt = registrationClose,
            SubmissionOpenAt = submissionOpen,
            SubmissionCloseAt = submissionClose,
            VotingOpenAt = isOrganizerOnly ? null : votingOpen,
            VotingCloseAt = isOrganizerOnly ? null : votingClose,
            ExpectedResultsPublishedAt = expectedResults,
            AppealReceptionDays = appealReceptionDays
        };
    }

    internal static Competition BuildCompetitionEntity(
        Guid competitionId,
        Guid createdByUserId,
        DateTime nowUtc,
        string statusCode = "DRAFT",
        string mentorReviewStatusCode = "NOT_REQUESTED",
        string participationModeCode = "TEAM",
        string evaluationModeCode = "WEIGHTED",
        string fundingSourceCode = "LAB",
        int? maxTeams = 10)
    {
        var request = BuildValidUpsertRequest(
            nowUtc,
            participationModeCode: participationModeCode,
            evaluationModeCode: evaluationModeCode,
            fundingSourceCode: fundingSourceCode,
            maxTeams: maxTeams);

        return new Competition
        {
            CompetitionId = competitionId,
            CompetitionCode = request.CompetitionCode,
            Title = request.Title,
            Summary = request.Summary,
            Description = request.Description,
            RulesText = request.RulesText,
            SubmissionDriveUrl = request.SubmissionDriveUrl,
            BannerId = request.BannerId,
            StatusCode = statusCode,
            PreviousStatusCode = null,
            ParticipationModeCode = request.ParticipationModeCode,
            EvaluationModeCode = request.EvaluationModeCode,
            FundingSourceCode = request.FundingSourceCode,
            TotalBudgetVnd = request.TotalBudgetVnd,
            OrganizerWeightPct = request.OrganizerWeightPct,
            LikeWeightPct = request.LikeWeightPct,
            MinTeamMembers = request.MinTeamMembers,
            MaxTeamMembers = request.MaxTeamMembers,
            MaxTeams = request.MaxTeams,
            RegistrationOpenAt = request.RegistrationOpenAt,
            RegistrationCloseAt = request.RegistrationCloseAt,
            SubmissionOpenAt = request.SubmissionOpenAt,
            SubmissionCloseAt = request.SubmissionCloseAt,
            VotingOpenAt = request.VotingOpenAt,
            VotingCloseAt = request.VotingCloseAt,
            ExpectedResultsPublishedAt = request.ExpectedResultsPublishedAt,
            AppealReceptionDays = request.AppealReceptionDays,
            ResultsPublishedAt = null,
            AppealCloseAt = null,
            AwardedAt = null,
            ClosedAt = null,
            ApprovedAt = null,
            ApprovedByUserId = null,
            MentorReviewStatusCode = mentorReviewStatusCode,
            MentorReviewRequestedAt = null,
            MentorReviewRequestedByUserId = null,
            MentorReviewedAt = null,
            MentorReviewedByUserId = null,
            MentorReviewNote = null,
            CreatedByUserId = createdByUserId,
            UpdatedByUserId = createdByUserId,
            PausedAt = null,
            PausedByUserId = null,
            PauseReason = null,
            CreatedAt = nowUtc.AddDays(-5),
            UpdatedAt = nowUtc.AddDays(-1),
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8],
            CompetitionOrganizerJudges = []
        };
    }
}

internal static class ServiceExceptionAssertions
{
    internal static async Task<CompetitionServiceException> ShouldBeServiceExceptionAsync(
        Func<Task> action,
        int expectedStatusCode,
        string? expectedKeyword = null)
    {
        var ex = await action.Should().ThrowAsync<CompetitionServiceException>();
        ex.Which.StatusCode.Should().Be(expectedStatusCode);
        if (!string.IsNullOrWhiteSpace(expectedKeyword))
        {
            ex.Which.Message.Should().Contain(expectedKeyword);
        }

        return ex.Which;
    }
}
