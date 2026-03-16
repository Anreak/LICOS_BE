using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class AppealEvent
{
    public Guid AppealEventId { get; set; }

    public Guid AppealCaseId { get; set; }

    public string EventTypeCode { get; set; } = null!;

    public Guid? EventByUserId { get; set; }

    public DateTime EventAt { get; set; }

    public string? EventNote { get; set; }

    public string? OldValue { get; set; }

    public string? NewValue { get; set; }

    public virtual AppealCase AppealCase { get; set; } = null!;

    public virtual User? EventByUser { get; set; }
}
