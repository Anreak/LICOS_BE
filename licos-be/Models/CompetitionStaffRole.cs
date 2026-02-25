using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class CompetitionStaffRole
{
    public int StaffRoleId { get; set; }

    public string? RoleName { get; set; }

    public virtual ICollection<CompetitionStaff> CompetitionStaffs { get; set; } = new List<CompetitionStaff>();
}
