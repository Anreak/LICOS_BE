namespace licos_be.Constants;

/// <summary>
/// Competition status codes stored in the database.
/// </summary>
public static class CompetitionStatusCode
{
    public const string Draft = "DRAFT";
    public const string Open = "OPEN";
    public const string Paused = "PAUSED";

    public const string Grading = "GRADING";

    public const string Voting = "VOTING";
    public const string VotingClosed = "VOTING_CLOSED";

    public const string Finalized = "FINALIZED";
    public const string Result_Published = "RESULTS_PUBLISHED";

    public const string Awarding = "AWARDING";

    public const string Closed = "CLOSED";
    public const string Cancelled = "CANCELLED";

    public const string Archived = "ARCHIVED";
}
