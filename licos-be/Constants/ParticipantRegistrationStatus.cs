namespace licos_be.Constants;

/// <summary>
/// Registration status codes for participants in a competition.
/// </summary>
public static class ParticipantRegistrationStatus
{
    /// <summary>
    /// Initial status when joining a competition (e.g., as part of a team in Draft mode).
    /// </summary>
    public const string Registered = "REGISTERED";

    /// <summary>
    /// Active status. Participant is eligible for submissions and grading.
    /// </summary>
    public const string Approved = "APPROVED";

    /// <summary>
    /// Disqualified from the competition due to rule violations.
    /// </summary>
    public const string Disqualified = "DISQUALIFIED";

    /// <summary>
    /// Voluntarily withdrawn from the competition.
    /// </summary>
    public const string Withdrawn = "WITHDRAWN";
}
