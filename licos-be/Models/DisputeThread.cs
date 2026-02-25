using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class DisputeThread
{
    public Guid ThreadId { get; set; }

    public Guid? CompetitionId { get; set; }

    public string? Status { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual Competition? Competition { get; set; }

    public virtual ICollection<DisputeMessage> DisputeMessages { get; set; } = new List<DisputeMessage>();
}
