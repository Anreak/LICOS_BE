using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class SystemRole
{
    public Guid RoleId { get; set; }

    public string RoleCode { get; set; } = null!;

    public string RoleName { get; set; } = null!;

    public bool IsAssignable { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<UserSystemRole> UserSystemRoles { get; set; } = new List<UserSystemRole>();
}
