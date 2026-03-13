using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class CompetitionParticipant
{
    public Guid ParticipantId { get; set; }

    public Guid CompetitionId { get; set; }

    public Guid UserId { get; set; }

    public string RegistrationStatusCode { get; set; } = null!;

    public DateTime RegisteredAt { get; set; }

    public DateTime? WithdrawnAt { get; set; }

    public DateTime? DisqualifiedAt { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual Competition Competition { get; set; } = null!;

    public virtual Submission? Submission { get; set; }

    public virtual User User { get; set; } = null!;
}
