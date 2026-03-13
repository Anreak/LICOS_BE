using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class Team
{
    public Guid TeamId { get; set; }

    public Guid CompetitionId { get; set; }

    public string TeamName { get; set; } = null!;

    public string? TeamDescription { get; set; }

    public Guid CaptainParticipantId { get; set; }

    public string StatusCode { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual Competition Competition { get; set; } = null!;

    public virtual CompetitionParticipant CompetitionParticipant { get; set; } = null!;

    public virtual ICollection<IssuedCertificate> IssuedCertificates { get; set; } = new List<IssuedCertificate>();

    public virtual ICollection<PrizeAward> PrizeAwards { get; set; } = new List<PrizeAward>();

    public virtual Submission? Submission { get; set; }

    public virtual ICollection<TeamInvitation> TeamInvitations { get; set; } = new List<TeamInvitation>();

    public virtual ICollection<TeamMember> TeamMembers { get; set; } = new List<TeamMember>();
}
