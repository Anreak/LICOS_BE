using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class CompetitionStaff
{
    public Guid CompetitionId { get; set; }

    public Guid UserId { get; set; }

    public int? StaffRoleId { get; set; }

    public virtual Competition Competition { get; set; } = null!;

    public virtual CompetitionStaffRole? StaffRole { get; set; }

    public virtual User User { get; set; } = null!;
}
