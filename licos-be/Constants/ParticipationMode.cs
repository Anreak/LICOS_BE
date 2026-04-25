namespace licos_be.Constants;

/// <summary>
/// Competition participation mode codes stored in the database.
/// </summary>
public static class ParticipationMode
{
    /// <summary>Individual-only participation.</summary>
    public const string Individual = "INDIVIDUAL";

    /// <summary>Teams only — each entry must belong to a team.</summary>
    public const string Team = "TEAM";

    /// <summary>Legacy alias retained for backward compatibility.</summary>
    public const string Any = Individual;
}
