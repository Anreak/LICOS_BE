using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class Notification
{
    public Guid NotificationId { get; set; }

    public Guid? ReceiverId { get; set; }

    public string? Title { get; set; }

    public string? Message { get; set; }

    public bool? IsRead { get; set; }

    public string? Type { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual User? Receiver { get; set; }
}
