using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class Notification
{
    public Guid NotificationId { get; set; }

    public string NotificationTypeCode { get; set; } = null!;

    public Guid? CompetitionId { get; set; }

    public string Title { get; set; } = null!;

    public string Body { get; set; } = null!;

    public string? LinkUrl { get; set; }

    public string? PayloadJson { get; set; }

    public Guid? TriggeredByUserId { get; set; }

    public DateTime TriggeredAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual Competition? Competition { get; set; }

    public virtual ICollection<NotificationRecipient> NotificationRecipients { get; set; } = new List<NotificationRecipient>();

    public virtual User? TriggeredByUser { get; set; }
}
