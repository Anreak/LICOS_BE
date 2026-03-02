using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class User
{
    public Guid UserId { get; set; }

    public string Email { get; set; } = null!;

    public string FullName { get; set; } = null!;

    public string? AvatarUrl { get; set; }

    public string? PhoneNumber { get; set; }

    public string? Status { get; set; }

    public DateTime? CreatedAt { get; set; }
    public string? GoogleSub { get; set; } 

    public string Role { get; set; } = null!;

    public virtual ICollection<CompetitionStaff> CompetitionStaffs { get; set; } = new List<CompetitionStaff>();

    public virtual ICollection<Competition> Competitions { get; set; } = new List<Competition>();

    public virtual ICollection<DisputeMessage> DisputeMessages { get; set; } = new List<DisputeMessage>();

    public virtual ICollection<IssuedCertificate> IssuedCertificates { get; set; } = new List<IssuedCertificate>();

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual ICollection<ResultReport> ResultReportReporters { get; set; } = new List<ResultReport>();

    public virtual ICollection<ResultReport> ResultReportResolvers { get; set; } = new List<ResultReport>();

    public virtual ICollection<RoundResult> RoundResults { get; set; } = new List<RoundResult>();

    public virtual ICollection<SystemConfig> SystemConfigs { get; set; } = new List<SystemConfig>();

    public virtual ICollection<TeamMember> TeamMembers { get; set; } = new List<TeamMember>();

    public virtual ICollection<UserSystemRole> UserSystemRoles { get; set; } = new List<UserSystemRole>();

    public virtual ICollection<TeamInvite> TeamInvites { get; set; } = new List<TeamInvite>();
}
