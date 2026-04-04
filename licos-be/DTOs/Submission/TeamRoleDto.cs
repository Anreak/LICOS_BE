namespace licos_be.DTOs.Submission;

public sealed class TeamRoleDto
{
    public bool IsTeamCompetition { get; init; }
    public bool IsInTeam { get; init; }
    public bool IsLeader { get; init; }
    public Guid? TeamId { get; init; }
}
