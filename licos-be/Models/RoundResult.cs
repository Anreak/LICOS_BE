using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class RoundResult
{
    public Guid ResultId { get; set; }

    public Guid? RoundId { get; set; }

    public Guid? TeamId { get; set; }

    public string? SubmissionUrl { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public decimal? Score { get; set; }

    public string? Feedback { get; set; }

    public int? RankInRound { get; set; }

    public bool? IsQualified { get; set; }

    public Guid? GradedBy { get; set; }

    public DateTime? GradedAt { get; set; }

    public virtual User? GradedByNavigation { get; set; }

    public virtual ICollection<ResultReport> ResultReports { get; set; } = new List<ResultReport>();

    public virtual ICollection<RewardClaim> RewardClaims { get; set; } = new List<RewardClaim>();

    public virtual CompetitionRound? Round { get; set; }

    public virtual Team? Team { get; set; }
}
