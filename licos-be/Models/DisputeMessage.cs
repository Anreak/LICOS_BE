using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class DisputeMessage
{
    public Guid MessageId { get; set; }

    public Guid? ThreadId { get; set; }

    public Guid? SenderId { get; set; }

    public string? Content { get; set; }

    public DateTime? SentAt { get; set; }

    public virtual User? Sender { get; set; }

    public virtual DisputeThread? Thread { get; set; }
}
