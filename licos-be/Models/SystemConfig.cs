using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class SystemConfig
{
    public string ConfigKey { get; set; } = null!;

    public string? ConfigValue { get; set; }

    public Guid? UpdatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual User? UpdatedByNavigation { get; set; }
}
