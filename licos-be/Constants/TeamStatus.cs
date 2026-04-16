namespace licos_be.Constants;

/// <summary>
/// Byte status codes for the Team entity.
/// </summary>
public static class TeamStatusCode
{
    /// <summary>Team is formed but not yet meeting participation requirements.</summary>
    public const byte Draft = 0;

    /// <summary>Team meets minimum size and is actively participating.</summary>
    public const byte Participating = 1;

    /// <summary>team reach minium size, but the competition team cap reached.</summary>
    public const byte Waitlisted = 2;

    /// <summary>Team has been soft-deleted.</summary>
    public const byte Deleted = 255;
}
