using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class UserSystemRole
{
    public Guid UserSystemRoleId { get; set; }

    public Guid UserId { get; set; }

    public Guid RoleId { get; set; }

    public DateTime GrantedAt { get; set; }

    public Guid? GrantedByUserId { get; set; }

    public bool IsActive { get; set; }

    public virtual User? GrantedByUser { get; set; }

    public virtual SystemRole Role { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
