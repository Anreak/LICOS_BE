using System.Reflection;
using FluentAssertions;
using licos_be.Services;

namespace Licos_BE_Test.Services;

public class CompetitionStatusUpdateServiceP0Tests
{
    [Fact]
    public void EvaluateTransition_PendingMentorReviewLabExpired_TransitionsToDraft()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "PENDING_MENTOR_REVIEW",
            nowUtc: nowUtc,
            resultsPublishedAt: null,
            appealCloseAt: null,
            fundingSourceCode: "LAB",
            mentorReviewStatusCode: "PENDING",
            registrationOpenAt: nowUtc.AddMinutes(-1));

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().Be("DRAFT");
        GetDecisionValue(decision, "RuleCode").Should().Be("R0_PENDING_MENTOR_REVIEW_EXPIRED_TO_DRAFT");
    }

    [Fact]
    public void EvaluateTransition_PendingMentorReviewLabNotExpired_NoTransition()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "PENDING_MENTOR_REVIEW",
            nowUtc: nowUtc,
            resultsPublishedAt: null,
            appealCloseAt: null,
            fundingSourceCode: "LAB",
            mentorReviewStatusCode: "PENDING",
            registrationOpenAt: nowUtc.AddMinutes(5));

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().BeNull();
        GetDecisionValue(decision, "WarningCode").Should().BeNull();
    }

    [Fact]
    public void EvaluateTransition_PendingMentorReviewSelfRaised_NoTransition()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "PENDING_MENTOR_REVIEW",
            nowUtc: nowUtc,
            resultsPublishedAt: null,
            appealCloseAt: null,
            fundingSourceCode: "SELF_RAISED",
            mentorReviewStatusCode: "PENDING",
            registrationOpenAt: nowUtc.AddMinutes(-1));

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().BeNull();
        GetDecisionValue(decision, "WarningCode").Should().BeNull();
    }

    [Fact]
    public void EvaluateTransition_Judging_NoAutomaticTransition()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "JUDGING",
            nowUtc: nowUtc,
            resultsPublishedAt: null,
            appealCloseAt: null);

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().BeNull();
        GetDecisionValue(decision, "WarningCode").Should().BeNull();
    }

    [Fact]
    public void EvaluateTransition_ResultsPublishedWithAppealClose_TransitionsToAppealOpen()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "RESULTS_PUBLISHED",
            nowUtc: nowUtc,
            resultsPublishedAt: nowUtc.AddHours(-1),
            appealCloseAt: nowUtc.AddDays(2));

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().Be("APPEAL_OPEN");
        GetDecisionValue(decision, "RuleCode").Should().Be("R4_RESULTS_PUBLISHED_TO_APPEAL_OPEN");
    }

    [Fact]
    public void EvaluateTransition_ResultsPublishedNoAppeal_TransitionsToAwarding()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "RESULTS_PUBLISHED",
            nowUtc: nowUtc,
            resultsPublishedAt: nowUtc.AddHours(-1),
            appealCloseAt: null);

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().Be("AWARDING");
        GetDecisionValue(decision, "RuleCode").Should().Be("R5A_RESULTS_PUBLISHED_TO_AWARDING_NO_APPEAL_WINDOW");
    }

    [Fact]
    public void EvaluateTransition_ResultsPublishedNoAppeal_UsesR5A()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "RESULTS_PUBLISHED",
            nowUtc: nowUtc,
            resultsPublishedAt: nowUtc.AddHours(-1),
            appealCloseAt: null);

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().Be("AWARDING");
        GetDecisionValue(decision, "RuleCode").Should().Be("R5A_RESULTS_PUBLISHED_TO_AWARDING_NO_APPEAL_WINDOW");
    }

    [Fact]
    public void EvaluateTransition_ResultsPublishedMissingRuntimeTimestamp_ReturnsWarning()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "RESULTS_PUBLISHED",
            nowUtc: nowUtc,
            resultsPublishedAt: null,
            appealCloseAt: null);

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().BeNull();
        GetDecisionValue(decision, "WarningCode").Should().Be("MISSING_RESULTS_PUBLISHED_AT");
    }

    [Fact]
    public void EvaluateTransition_ResultsPublishedInvalidAppealTimeline_ReturnsWarning()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "RESULTS_PUBLISHED",
            nowUtc: nowUtc,
            resultsPublishedAt: nowUtc.AddHours(-1),
            appealCloseAt: nowUtc.AddHours(-1));

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().BeNull();
        GetDecisionValue(decision, "WarningCode").Should().Be("INVALID_RESULTS_APPEAL_TIMELINE");
    }

    [Fact]
    public void EvaluateTransition_AppealOpenDeadlineReached_TransitionsToAwarding()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "APPEAL_OPEN",
            nowUtc: nowUtc,
            resultsPublishedAt: nowUtc.AddDays(-2),
            appealCloseAt: nowUtc.AddHours(-1));

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().Be("AWARDING");
        GetDecisionValue(decision, "RuleCode").Should().Be("R6_APPEAL_OPEN_TO_AWARDING");
    }

    [Fact]
    public void EvaluateTransition_AppealOpenDeadlineReached_UsesR6()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "APPEAL_OPEN",
            nowUtc: nowUtc,
            resultsPublishedAt: nowUtc.AddDays(-2),
            appealCloseAt: nowUtc.AddHours(-1));

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().Be("AWARDING");
        GetDecisionValue(decision, "RuleCode").Should().Be("R6_APPEAL_OPEN_TO_AWARDING");
    }

    [Fact]
    public void EvaluateTransition_AppealOpenDeadlineReached_WithUnresolvedAppeals_NoTransition()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "APPEAL_OPEN",
            nowUtc: nowUtc,
            resultsPublishedAt: nowUtc.AddDays(-2),
            appealCloseAt: nowUtc.AddHours(-1),
            unresolvedAppealCount: 2);

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().BeNull();
        GetDecisionValue(decision, "WarningCode").Should().BeNull();
    }

    private static object CreateCandidate(
        string statusCode,
        DateTime nowUtc,
        DateTime? resultsPublishedAt,
        DateTime? appealCloseAt,
        string fundingSourceCode = "LAB",
        string mentorReviewStatusCode = "PENDING",
        DateTime? registrationOpenAt = null,
        int unresolvedAppealCount = 0)
    {
        var candidateType = typeof(CompetitionStatusUpdateService)
            .GetNestedType("CompetitionStatusCandidate", BindingFlags.NonPublic)!;

        return Activator.CreateInstance(
            candidateType,
            Guid.NewGuid(),
            statusCode,
            fundingSourceCode,
            mentorReviewStatusCode,
            registrationOpenAt ?? nowUtc.AddDays(-20),
            nowUtc.AddDays(-10), // SubmissionOpenAt
            nowUtc.AddDays(-5),  // SubmissionCloseAt
            resultsPublishedAt,
            appealCloseAt,
            unresolvedAppealCount,
            Guid.NewGuid(),
            "COMP-TEST",
            "Competition Test")!;
    }

    private static object EvaluateTransition(object candidate, DateTime nowUtc)
    {
        var evaluateMethod = typeof(CompetitionStatusUpdateService)
            .GetMethod("EvaluateTransition", BindingFlags.NonPublic | BindingFlags.Static)!;

        return evaluateMethod.Invoke(null, [candidate, nowUtc])!;
    }

    private static string? GetDecisionValue(object decision, string propertyName)
    {
        var property = decision.GetType().GetProperty(
            propertyName,
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!;

        return property.GetValue(decision) as string;
    }
}
