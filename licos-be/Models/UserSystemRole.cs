using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class UserSystemRole
{
    public Guid UserId { get; set; }

    public int RoleId { get; set; }

    public DateTime? AssignedAt { get; set; }

    public virtual SystemRole Role { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
