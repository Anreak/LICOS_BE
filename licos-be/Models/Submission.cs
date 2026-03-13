using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class Submission
{
    public Guid SubmissionId { get; set; }

    public Guid CompetitionId { get; set; }

    public Guid? ParticipantId { get; set; }

    public Guid? TeamId { get; set; }

    public string OwnerTypeCode { get; set; } = null!;

    public string Title { get; set; } = null!;

    public string StatusCode { get; set; } = null!;

    public DateTime? LatestSubmittedAt { get; set; }

    public int LastVersionNumber { get; set; }

    public Guid CreatedByUserId { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public string? DisqualifiedReason { get; set; }

    public DateTime? WithdrawnAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<AppealCase> AppealCases { get; set; } = new List<AppealCase>();

    public virtual Competition Competition { get; set; } = null!;

    public virtual CompetitionParticipant? CompetitionParticipant { get; set; }

    public virtual User CreatedByUser { get; set; } = null!;

    public virtual ICollection<IssuedCertificate> IssuedCertificates { get; set; } = new List<IssuedCertificate>();

    public virtual ICollection<JudgeScoreSheet> JudgeScoreSheets { get; set; } = new List<JudgeScoreSheet>();

    public virtual ICollection<OfficialScore> OfficialScores { get; set; } = new List<OfficialScore>();

    public virtual ICollection<PrizeAward> PrizeAwards { get; set; } = new List<PrizeAward>();

    public virtual ICollection<SubmissionLike> SubmissionLikes { get; set; } = new List<SubmissionLike>();

    public virtual ICollection<SubmissionVersion> SubmissionVersions { get; set; } = new List<SubmissionVersion>();

    public virtual Team? Team { get; set; }

    public virtual User? UpdatedByUser { get; set; }
}
