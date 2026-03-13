using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class SubmissionLike
{
    public Guid SubmissionLikeId { get; set; }

    public Guid SubmissionId { get; set; }

    public Guid CompetitionId { get; set; }

    public Guid LikedByUserId { get; set; }

    public bool IsActive { get; set; }

    public DateTime LikedAt { get; set; }

    public DateTime? UnlikedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual User LikedByUser { get; set; } = null!;

    public virtual Submission Submission { get; set; } = null!;
}
