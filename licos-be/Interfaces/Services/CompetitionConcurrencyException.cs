namespace licos_be.Interfaces.Services;

public sealed class CompetitionConcurrencyException(
    string message,
    DateTime? currentUpdatedAt,
    string? currentVersionToken) : Exception(message)
{
    public DateTime? CurrentUpdatedAt { get; } = currentUpdatedAt;

    public string? CurrentVersionToken { get; } = currentVersionToken;
}
