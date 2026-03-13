using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class NotificationRecipient
{
    public Guid NotificationRecipientId { get; set; }

    public Guid NotificationId { get; set; }

    public Guid UserId { get; set; }

    public string ChannelCode { get; set; } = null!;

    public string DeliveryStatusCode { get; set; } = null!;

    public DateTime? SentAt { get; set; }

    public DateTime? ReadAt { get; set; }

    public string? ErrorMessage { get; set; }

    public virtual Notification Notification { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
