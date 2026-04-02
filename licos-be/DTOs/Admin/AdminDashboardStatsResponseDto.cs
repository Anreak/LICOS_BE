namespace licos_be.DTOs.Admin;

public sealed class AdminDashboardStatsResponseDto
{
    public DateTime GeneratedAtUtc { get; init; }

    public required AdminDashboardSummaryDto Summary { get; init; }

    public IReadOnlyCollection<AdminDashboardStatusCountDto> UserStatusBreakdown { get; init; } = [];

    public IReadOnlyCollection<AdminDashboardStatusCountDto> CompetitionStatusBreakdown { get; init; } = [];

    public IReadOnlyCollection<AdminDashboardWeeklyTrendDto> WeeklyTrend { get; init; } = [];

    public IReadOnlyCollection<AdminDashboardTopCompetitionDto> TopCompetitions { get; init; } = [];
}

public sealed class AdminDashboardSummaryDto
{
    public int TotalUsers { get; init; }

    public int ActiveUsers { get; init; }

    public int PendingUsers { get; init; }

    public int ProhibitedUsers { get; init; }

    public int TotalCompetitions { get; init; }

    public int TotalSubmissions { get; init; }

    public int OpenAppeals { get; init; }

    public int PendingMentorReviews { get; init; }
}

public sealed class AdminDashboardStatusCountDto
{
    public required string Status { get; init; }

    public int Count { get; init; }
}

public sealed class AdminDashboardWeeklyTrendDto
{
    public DateTime WeekStartUtc { get; init; }

    public DateTime WeekEndUtc { get; init; }

    public int NewUsers { get; init; }

    public int NewCompetitions { get; init; }
}

public sealed class AdminDashboardTopCompetitionDto
{
    public Guid CompetitionId { get; init; }

    public required string CompetitionCode { get; init; }

    public required string Title { get; init; }

    public required string StatusCode { get; init; }

    public int SubmissionCount { get; init; }

    public int ParticipantCount { get; init; }
}
