using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class CompetitionComment
{
    public Guid CommentId { get; set; }

    public Guid CompetitionId { get; set; }

    public Guid UserId { get; set; }

    public string Body { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime? EditedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    public virtual Competition Competition { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
