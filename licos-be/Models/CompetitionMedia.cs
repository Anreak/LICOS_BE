using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class CompetitionMedia
{
    public Guid MediaId { get; set; }

    public Guid? CompetitionId { get; set; }

    public string Url { get; set; } = null!;

    public string Type { get; set; } = null!;

    public string? CloudinaryPublicId { get; set; }

    public DateTime? UploadedAt { get; set; }

    public virtual Competition? Competition { get; set; }
}
