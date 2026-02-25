namespace licos_be.DTOs;

public class TeamDto
{
    public Guid TeamId { get; set; }
    public Guid CompetitionId { get; set; }
    public string? TeamName { get; set; }
    public string? Description { get; set; }
    public byte Status { get; set; }
    public List<TeamMemberDto> Members { get; set; } = new();
}

public class TeamMemberDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = null!;
    public string? AvatarUrl { get; set; }
    public bool IsLeader { get; set; }
    public byte State { get; set; }
    public DateTime? JoinedAt { get; set; }
}

public class TeamCreateDto
{
    public Guid CompetitionId { get; set; }
    public string TeamName { get; set; } = null!;
    public string? Description { get; set; }
}

public class TeamUpdateDto
{
    public string? TeamName { get; set; }
    public string? Description { get; set; }
}

public class InviteMemberDto
{
    public Guid UserId { get; set; }
    public bool Force { get; set; }
}

public class RespondInviteDto
{
    public byte State { get; set; } // 1: Accept, 2: Decline
}

public class UserSearchDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = null!;
    public string? AvatarUrl { get; set; }
    public string Status { get; set; } = null!; // Available, Invited, Joined, Declined
}

public class TransferLeadershipDto
{
    public Guid NewUserId { get; set; }
}
