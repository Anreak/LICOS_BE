using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class VwSubmissionRanking
{
    public Guid CompetitionId { get; set; }

    public string CompetitionCode { get; set; } = null!;

    public Guid SubmissionId { get; set; }

    public string OwnerTypeCode { get; set; } = null!;

    public Guid? ParticipantId { get; set; }

    public Guid? TeamId { get; set; }

    public string? OwnerDisplayName { get; set; }

    public Guid? OfficialScoreId { get; set; }

    public decimal? StoredOrganizerNormalizedScore { get; set; }

    public int? StoredLikeCount { get; set; }

    public decimal? StoredLikeNormalizedScore { get; set; }

    public decimal? StoredFinalScore { get; set; }

    public long? ActiveLikeCount { get; set; }

    public decimal? CalculatedLikeNormalizedScore { get; set; }

    public decimal? CalculatedFinalScore { get; set; }

    public DateTime? LatestSubmittedAt { get; set; }

    public long? CalculatedRank { get; set; }
}
