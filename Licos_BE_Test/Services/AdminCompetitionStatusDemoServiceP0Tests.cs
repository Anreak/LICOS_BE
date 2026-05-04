using System.Reflection;
using FluentAssertions;
using licos_be.Services;

namespace Licos_BE_Test.Services;

public sealed class AdminCompetitionStatusDemoServiceP0Tests
{
    [Fact]
    public void BuildTransitionPlan_JudgingBeforeVotingOpen_UsesVotingOpenThreshold()
    {
        var nowUtc = DateTime.UtcNow;
        var votingOpenAt = nowUtc.AddHours(2);
        var votingCloseAt = nowUtc.AddHours(5);

        var plan = BuildTransitionPlan(
            statusCode: "JUDGING",
            nowUtc: nowUtc,
            votingOpenAt: votingOpenAt,
            votingCloseAt: votingCloseAt,
            resultsPublishedAt: null,
            appealCloseAt: null);

        GetBool(plan, "IsSupported").Should().BeTrue();
        GetString(plan, "NextStatusCode").Should().Be("JUDGING");
        GetDateTimeNullable(plan, "ThresholdUtc").Should().Be(votingOpenAt);
        GetLong(plan, "ShiftSeconds").Should().BeGreaterThan(0);
    }

    [Fact]
    public void BuildTransitionPlan_JudgingBetweenVotingWindow_UsesVotingCloseThreshold()
    {
        var nowUtc = DateTime.UtcNow;
        var votingOpenAt = nowUtc.AddHours(-1);
        var votingCloseAt = nowUtc.AddHours(3);

        var plan = BuildTransitionPlan(
            statusCode: "JUDGING",
            nowUtc: nowUtc,
            votingOpenAt: votingOpenAt,
            votingCloseAt: votingCloseAt,
            resultsPublishedAt: null,
            appealCloseAt: null);

        GetBool(plan, "IsSupported").Should().BeTrue();
        GetString(plan, "NextStatusCode").Should().Be("JUDGING");
        GetDateTimeNullable(plan, "ThresholdUtc").Should().Be(votingCloseAt);
        GetLong(plan, "ShiftSeconds").Should().BeGreaterThan(0);
    }

    [Fact]
    public void BuildTransitionPlan_JudgingAfterVotingClose_ShiftZero()
    {
        var nowUtc = DateTime.UtcNow;
        var votingOpenAt = nowUtc.AddHours(-5);
        var votingCloseAt = nowUtc.AddHours(-1);

        var plan = BuildTransitionPlan(
            statusCode: "JUDGING",
            nowUtc: nowUtc,
            votingOpenAt: votingOpenAt,
            votingCloseAt: votingCloseAt,
            resultsPublishedAt: null,
            appealCloseAt: null);

        GetBool(plan, "IsSupported").Should().BeTrue();
        GetString(plan, "NextStatusCode").Should().Be("JUDGING");
        GetLong(plan, "ShiftSeconds").Should().Be(0);
    }

    [Fact]
    public void BuildTransitionPlan_JudgingInvalidVotingWindow_IsUnsupported()
    {
        var nowUtc = DateTime.UtcNow;
        var plan = BuildTransitionPlan(
            statusCode: "JUDGING",
            nowUtc: nowUtc,
            votingOpenAt: nowUtc.AddHours(2),
            votingCloseAt: nowUtc.AddHours(1),
            resultsPublishedAt: null,
            appealCloseAt: null);

        GetBool(plan, "IsSupported").Should().BeFalse();
        GetString(plan, "NextStatusCode").Should().BeNull();
    }

    [Fact]
    public void BuildTransitionPlan_ResultsPublishedNoAppeal_TransitionsToAwarding()
    {
        var nowUtc = DateTime.UtcNow;
        var plan = BuildTransitionPlan(
            statusCode: "RESULTS_PUBLISHED",
            nowUtc: nowUtc,
            votingOpenAt: null,
            votingCloseAt: null,
            resultsPublishedAt: nowUtc.AddHours(-1),
            appealCloseAt: null);

        GetBool(plan, "IsSupported").Should().BeTrue();
        GetString(plan, "NextStatusCode").Should().Be("AWARDING");
        GetString(plan, "RuleCode").Should().Be("R5A_RESULTS_PUBLISHED_TO_AWARDING_NO_APPEAL_WINDOW");
    }

    [Fact]
    public void BuildTransitionPlan_AppealOpenReachedDeadline_TransitionsToAwarding()
    {
        var nowUtc = DateTime.UtcNow;
        var plan = BuildTransitionPlan(
            statusCode: "APPEAL_OPEN",
            nowUtc: nowUtc,
            votingOpenAt: null,
            votingCloseAt: null,
            resultsPublishedAt: nowUtc.AddDays(-3),
            appealCloseAt: nowUtc.AddHours(-1));

        GetBool(plan, "IsSupported").Should().BeTrue();
        GetString(plan, "NextStatusCode").Should().Be("AWARDING");
        GetString(plan, "RuleCode").Should().Be("R6_APPEAL_OPEN_TO_AWARDING");
    }

    [Fact]
    public void BuildTransitionPlan_AppealOpenReachedDeadline_WithUnresolvedAppeals_BlocksTransition()
    {
        var nowUtc = DateTime.UtcNow;
        var plan = BuildTransitionPlan(
            statusCode: "APPEAL_OPEN",
            nowUtc: nowUtc,
            votingOpenAt: null,
            votingCloseAt: null,
            resultsPublishedAt: nowUtc.AddDays(-3),
            appealCloseAt: nowUtc.AddHours(-1),
            unresolvedAppealCount: 3);

        GetBool(plan, "IsSupported").Should().BeTrue();
        GetString(plan, "NextStatusCode").Should().BeNull();
        GetString(plan, "RuleCode").Should().Be("R6_APPEAL_OPEN_TO_AWARDING");
        GetString(plan, "BlockingMessage").Should().NotBeNullOrWhiteSpace();
    }

    private static object BuildTransitionPlan(
        string statusCode,
        DateTime nowUtc,
        DateTime? votingOpenAt,
        DateTime? votingCloseAt,
        DateTime? resultsPublishedAt,
        DateTime? appealCloseAt,
        int unresolvedAppealCount = 0)
    {
        var method = typeof(AdminCompetitionStatusDemoService)
            .GetMethod("BuildTransitionPlan", BindingFlags.NonPublic | BindingFlags.Static)!;

        return method.Invoke(
            null,
            [
                statusCode,
                nowUtc.AddDays(-10),   // registrationOpenAt
                nowUtc.AddDays(-8),    // submissionOpenAt
                nowUtc.AddDays(-6),    // submissionCloseAt
                votingOpenAt,
                votingCloseAt,
                resultsPublishedAt,
                appealCloseAt,
                3,                     // appealReceptionDays
                unresolvedAppealCount,
                nowUtc
            ])!;
    }

    private static bool GetBool(object value, string propertyName)
    {
        return (bool)value.GetType()
            .GetProperty(propertyName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(value)!;
    }

    private static long GetLong(object value, string propertyName)
    {
        return (long)value.GetType()
            .GetProperty(propertyName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(value)!;
    }

    private static string? GetString(object value, string propertyName)
    {
        return value.GetType()
            .GetProperty(propertyName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(value) as string;
    }

    private static DateTime? GetDateTimeNullable(object value, string propertyName)
    {
        return (DateTime?)value.GetType()
            .GetProperty(propertyName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(value);
    }
}
