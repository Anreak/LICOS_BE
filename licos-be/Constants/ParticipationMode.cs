namespace licos_be.Constants;

/// <summary>
/// Competition participation mode codes stored in the database.
/// </summary>
public static class ParticipationMode
{
    /// <summary>Teams only — each entry must belong to a team.</summary>
    public const string Team = "TEAM";

    /// <summary>Open to anyone — solo or team entries allowed.</summary>
    public const string Any = "ANY";
}
