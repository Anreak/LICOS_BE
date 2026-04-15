using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class Competition
{
    public Guid CompetitionId { get; set; }

    public string CompetitionCode { get; set; } = null!;

    public string Title { get; set; } = null!;

    public string? Summary { get; set; }

    public string? Description { get; set; }

    public string? RulesText { get; set; }

    public string SubmissionDriveUrl { get; set; } = null!;

    public Guid? BannerId { get; set; }

    public string StatusCode { get; set; } = null!;

    public string? PreviousStatusCode { get; set; }

    public string ParticipationModeCode { get; set; } = null!;

    public string EvaluationModeCode { get; set; } = null!;

    public string FundingSourceCode { get; set; } = null!;

    public decimal TotalBudgetVnd { get; set; }

    public decimal OrganizerWeightPct { get; set; }

    public decimal LikeWeightPct { get; set; }

    public byte? MinTeamMembers { get; set; }

    public byte? MaxTeamMembers { get; set; }

    public DateTime RegistrationOpenAt { get; set; }

    public DateTime RegistrationCloseAt { get; set; }

    public DateTime SubmissionOpenAt { get; set; }

    public DateTime SubmissionCloseAt { get; set; }

    public DateTime ExpectedResultsPublishedAt { get; set; }

    public DateTime? VotingOpenAt { get; set; }

    public DateTime? VotingCloseAt { get; set; }

    public DateTime? ResultsPublishedAt { get; set; }
    public DateTime ExpectedResultsPublishedAt { get; set; }

    public int? AppealReceptionDays { get; set; }

    public DateTime? AppealCloseAt { get; set; }

    public int? AppealReceptionDays { get; set; }

    public DateTime? AwardedAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public Guid? ApprovedByUserId { get; set; }

    public string MentorReviewStatusCode { get; set; } = null!;

    public DateTime? MentorReviewRequestedAt { get; set; }

    public Guid? MentorReviewRequestedByUserId { get; set; }

    public DateTime? MentorReviewedAt { get; set; }

    public Guid? MentorReviewedByUserId { get; set; }

    public string? MentorReviewNote { get; set; }

    public Guid CreatedByUserId { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public DateTime? PausedAt { get; set; }

    public Guid? PausedByUserId { get; set; }

    public string? PauseReason { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual User? ApprovedByUser { get; set; }

    public virtual ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

    public virtual Media? Banner { get; set; }

    public virtual ICollection<CompetitionComment> CompetitionComments { get; set; } = new List<CompetitionComment>();

    public virtual ICollection<CompetitionOrganizerJudge> CompetitionOrganizerJudges { get; set; } = new List<CompetitionOrganizerJudge>();

    public virtual ICollection<CompetitionParticipant> CompetitionParticipants { get; set; } = new List<CompetitionParticipant>();

    public virtual ICollection<Conversation> Conversations { get; set; } = new List<Conversation>();

    public virtual User CreatedByUser { get; set; } = null!;

    public virtual ICollection<IssuedCertificate> IssuedCertificates { get; set; } = new List<IssuedCertificate>();

    public virtual ICollection<Media> Media { get; set; } = new List<Media>();

    public virtual User? MentorReviewRequestedByUser { get; set; }

    public virtual User? MentorReviewedByUser { get; set; }

    public virtual User? PausedByUser { get; set; }

    public virtual ICollection<PrizeAward> PrizeAwards { get; set; } = new List<PrizeAward>();

    public virtual ICollection<Prize> Prizes { get; set; } = new List<Prize>();

    public virtual ICollection<ScoringCriterion> ScoringCriteria { get; set; } = new List<ScoringCriterion>();

    public virtual ICollection<Submission> Submissions { get; set; } = new List<Submission>();

    public virtual ICollection<Team> Teams { get; set; } = new List<Team>();

    public virtual User? UpdatedByUser { get; set; }
}
