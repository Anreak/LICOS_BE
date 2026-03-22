namespace licos_be.Constants;

/// <summary>
/// Byte status codes for the Team entity.
/// </summary>
public static class UserStatus
{
    /// <summary>User is banned.</summary>
    public const string Pending = "PENDING";

    /// <summary>User is banned from joining competition.</summary>
    public const string Prohibited = "PROHIBITED";

    /// <summary>Team has been soft-deleted.</summary>
    public const byte Deleted = 255;
}
