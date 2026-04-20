using System.Reflection;
using FluentAssertions;
using licos_be.Services;

namespace Licos_BE_Test.Services;

public class CompetitionStatusUpdateServiceP0Tests
{
    [Fact]
    public void EvaluateTransition_Judging_NoAutomaticTransition()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "JUDGING",
            nowUtc: nowUtc,
            resultsPublishedAt: null,
            appealCloseAt: null,
            hasPrizeRewards: false);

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
            appealCloseAt: nowUtc.AddDays(2),
            hasPrizeRewards: false);

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().Be("APPEAL_OPEN");
        GetDecisionValue(decision, "RuleCode").Should().Be("R4_RESULTS_PUBLISHED_TO_APPEAL_OPEN");
    }

    [Fact]
    public void EvaluateTransition_ResultsPublishedNoAppealWithRewards_TransitionsToAwarding()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "RESULTS_PUBLISHED",
            nowUtc: nowUtc,
            resultsPublishedAt: nowUtc.AddHours(-1),
            appealCloseAt: null,
            hasPrizeRewards: true);

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().Be("AWARDING");
        GetDecisionValue(decision, "RuleCode").Should().Be("R5A_RESULTS_PUBLISHED_TO_AWARDING_NO_APPEAL_WINDOW");
    }

    [Fact]
    public void EvaluateTransition_ResultsPublishedNoAppealWithPositiveMonetary_TransitionsToAwarding()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "RESULTS_PUBLISHED",
            nowUtc: nowUtc,
            resultsPublishedAt: nowUtc.AddHours(-1),
            appealCloseAt: null,
            hasPrizeRewards: false,
            hasPositiveMonetaryValue: true);

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().Be("AWARDING");
        GetDecisionValue(decision, "RuleCode").Should().Be("R5A_RESULTS_PUBLISHED_TO_AWARDING_NO_APPEAL_WINDOW");
    }

    [Fact]
    public void EvaluateTransition_ResultsPublishedNoAppealNoRewards_TransitionsToClosed()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "RESULTS_PUBLISHED",
            nowUtc: nowUtc,
            resultsPublishedAt: nowUtc.AddHours(-1),
            appealCloseAt: null,
            hasPrizeRewards: false);

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().Be("CLOSED");
        GetDecisionValue(decision, "RuleCode").Should().Be("R5B_RESULTS_PUBLISHED_TO_CLOSED_NO_REWARDS_NO_APPEAL_WINDOW");
    }

    [Fact]
    public void EvaluateTransition_ResultsPublishedMissingRuntimeTimestamp_ReturnsWarning()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "RESULTS_PUBLISHED",
            nowUtc: nowUtc,
            resultsPublishedAt: null,
            appealCloseAt: null,
            hasPrizeRewards: false);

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
            appealCloseAt: nowUtc.AddHours(-1),
            hasPrizeRewards: true);

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().BeNull();
        GetDecisionValue(decision, "WarningCode").Should().Be("INVALID_RESULTS_APPEAL_TIMELINE");
    }

    [Fact]
    public void EvaluateTransition_AppealOpenDeadlineReachedWithRewards_TransitionsToAwarding()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "APPEAL_OPEN",
            nowUtc: nowUtc,
            resultsPublishedAt: nowUtc.AddDays(-2),
            appealCloseAt: nowUtc.AddHours(-1),
            hasPrizeRewards: true);

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().Be("AWARDING");
        GetDecisionValue(decision, "RuleCode").Should().Be("R6_APPEAL_OPEN_TO_AWARDING");
    }

    [Fact]
    public void EvaluateTransition_AppealOpenDeadlineReachedWithPositiveMonetary_TransitionsToAwarding()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "APPEAL_OPEN",
            nowUtc: nowUtc,
            resultsPublishedAt: nowUtc.AddDays(-2),
            appealCloseAt: nowUtc.AddHours(-1),
            hasPrizeRewards: false,
            hasPositiveMonetaryValue: true);

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().Be("AWARDING");
        GetDecisionValue(decision, "RuleCode").Should().Be("R6_APPEAL_OPEN_TO_AWARDING");
    }

    [Fact]
    public void EvaluateTransition_AppealOpenDeadlineReachedNoRewards_TransitionsToClosed()
    {
        var nowUtc = DateTime.UtcNow;
        var candidate = CreateCandidate(
            statusCode: "APPEAL_OPEN",
            nowUtc: nowUtc,
            resultsPublishedAt: nowUtc.AddDays(-2),
            appealCloseAt: nowUtc.AddHours(-1),
            hasPrizeRewards: false);

        var decision = EvaluateTransition(candidate, nowUtc);

        GetDecisionValue(decision, "NextStatusCode").Should().Be("CLOSED");
        GetDecisionValue(decision, "RuleCode").Should().Be("R6B_APPEAL_OPEN_TO_CLOSED_NO_REWARDS");
    }

    private static object CreateCandidate(
        string statusCode,
        DateTime nowUtc,
        DateTime? resultsPublishedAt,
        DateTime? appealCloseAt,
        bool hasPrizeRewards,
        bool hasPositiveMonetaryValue = false)
    {
        var candidateType = typeof(CompetitionStatusUpdateService)
            .GetNestedType("CompetitionStatusCandidate", BindingFlags.NonPublic)!;

        return Activator.CreateInstance(
            candidateType,
            Guid.NewGuid(),
            statusCode,
            nowUtc.AddDays(-10), // SubmissionOpenAt
            nowUtc.AddDays(-5),  // SubmissionCloseAt
            resultsPublishedAt,
            appealCloseAt,
            hasPrizeRewards,
            hasPositiveMonetaryValue)!;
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
