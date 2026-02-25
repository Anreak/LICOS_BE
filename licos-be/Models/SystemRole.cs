using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class SystemRole
{
    public int RoleId { get; set; }

    public string RoleName { get; set; } = null!;

    public string? Description { get; set; }

    public virtual ICollection<UserSystemRole> UserSystemRoles { get; set; } = new List<UserSystemRole>();
}
