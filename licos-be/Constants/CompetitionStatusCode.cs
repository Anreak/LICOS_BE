namespace licos_be.Constants;

/// <summary>
/// Competition status codes stored in the database.
/// </summary>
public static class CompetitionStatusCode
{
    public const string Draft = "DRAFT";
    public const string Open = "OPEN";
    public const string Paused = "PAUSED";
    public const string Voting = "VOTING";
    public const string StatusSubmissionOpen = "SUBMISSION_OPEN";
    public const string VotingClosed = "VOTING_CLOSED";
    public const string StatusScored = "SCORED";
    public const string StatusResultsPublished = "RESULTS_PUBLISHED";
    public const string Finalized = "FINALIZE";
    public const string Judging = "JUDGING";

    public const string Awarding = "AWARDING";

    public const string Closed = "CLOSED";
    public const string Cancelled = "CANCELLED";

    public const string Archived = "ARCHIVED";
}
