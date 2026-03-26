namespace licos_be.Configuration;

public sealed class CompetitionStatusUpdateOptions
{
    public bool Enabled { get; set; } = true;

    public int IntervalSeconds { get; set; } = 60;
}
