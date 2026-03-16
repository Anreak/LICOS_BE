using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class SubmissionVersion
{
    public Guid SubmissionVersionId { get; set; }

    public Guid SubmissionId { get; set; }

    public int VersionNumber { get; set; }

    public Guid SubmittedByUserId { get; set; }

    public DateTime SubmittedAt { get; set; }

    public string? VersionLabel { get; set; }

    public string Title { get; set; } = null!;

    public string? Summary { get; set; }

    public string? ArtifactPath { get; set; }

    public string? SourceCodeUrl { get; set; }

    public string? DemoUrl { get; set; }

    public string? ReleaseNotes { get; set; }

    public string? ChecksumSha256 { get; set; }

    public bool IsValid { get; set; }

    public string? InvalidReason { get; set; }

    public bool IsLate { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<JudgeScoreSheet> JudgeScoreSheets { get; set; } = new List<JudgeScoreSheet>();

    public virtual ICollection<OfficialScore> OfficialScores { get; set; } = new List<OfficialScore>();

    public virtual Submission Submission { get; set; } = null!;

    public virtual User SubmittedByUser { get; set; } = null!;
}
