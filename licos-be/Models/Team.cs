using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class Team
{
    public Guid TeamId { get; set; }

    public Guid? CompetitionId { get; set; }

    public string TeamName { get; set; } = null!;

    public string? JoinCode { get; set; }

    public string? Description { get; set; }

    public byte? Status { get; set; }

    public DateTime? CreatedAt { get; set; }

    public bool IsDeleted { get; set; }

    [System.ComponentModel.DataAnnotations.Timestamp]
    public byte[] RowVersion { get; set; } = new byte[8];

    public virtual Competition? Competition { get; set; }

    public virtual ICollection<RewardClaim> RewardClaims { get; set; } = new List<RewardClaim>();

    public virtual ICollection<RoundResult> RoundResults { get; set; } = new List<RoundResult>();

    public virtual ICollection<TeamMember> TeamMembers { get; set; } = new List<TeamMember>();

    public virtual ICollection<TeamInvite> TeamInvites { get; set; } = new List<TeamInvite>();
}
