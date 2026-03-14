using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class MessageRead
{
    public Guid MessageReadId { get; set; }

    public Guid MessageId { get; set; }

    public Guid UserId { get; set; }

    public DateTime ReadAt { get; set; }

    public virtual Message Message { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
