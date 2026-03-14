using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class Competition
{
    public Guid CompetitionId { get; set; }

    public string CompetitionCode { get; set; } = null!;

    public string Title { get; set; } = null!;

    public string Slug { get; set; } = null!;

    public string? Summary { get; set; }

    public string? Description { get; set; }

    public string? RulesText { get; set; }

    public string StatusCode { get; set; } = null!;

    public string? PreviousStatusCode { get; set; }

    public string ParticipationModeCode { get; set; } = null!;

    public string EvaluationModeCode { get; set; } = null!;

    public decimal OrganizerWeightPct { get; set; }

    public decimal LikeWeightPct { get; set; }

    public byte? MinTeamMembers { get; set; }

    public byte? MaxTeamMembers { get; set; }

    public DateTime RegistrationOpenAt { get; set; }

    public DateTime RegistrationCloseAt { get; set; }

    public DateTime SubmissionOpenAt { get; set; }

    public DateTime SubmissionCloseAt { get; set; }

    public DateTime? VotingOpenAt { get; set; }

    public DateTime? VotingCloseAt { get; set; }

    public DateTime? ResultsPublishedAt { get; set; }

    public DateTime? AppealCloseAt { get; set; }

    public DateTime? AwardedAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public Guid? ApprovedByUserId { get; set; }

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

    public virtual ICollection<CompetitionComment> CompetitionComments { get; set; } = new List<CompetitionComment>();

    public virtual ICollection<CompetitionParticipant> CompetitionParticipants { get; set; } = new List<CompetitionParticipant>();

    public virtual ICollection<Conversation> Conversations { get; set; } = new List<Conversation>();

    public virtual User CreatedByUser { get; set; } = null!;

    public virtual ICollection<IssuedCertificate> IssuedCertificates { get; set; } = new List<IssuedCertificate>();

    public virtual User? PausedByUser { get; set; }

    public virtual ICollection<PrizeAward> PrizeAwards { get; set; } = new List<PrizeAward>();

    public virtual ICollection<Prize> Prizes { get; set; } = new List<Prize>();

    public virtual ICollection<ScoringCriterion> ScoringCriteria { get; set; } = new List<ScoringCriterion>();

    public virtual ICollection<Submission> Submissions { get; set; } = new List<Submission>();

    public virtual ICollection<Team> Teams { get; set; } = new List<Team>();

    public virtual User? UpdatedByUser { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool IsTeamOnly { get => ParticipationModeCode == "TEAM"; set => ParticipationModeCode = value ? "TEAM" : "ANY"; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public DateTime? RegistrationDeadline { get => RegistrationCloseAt; set { if (value.HasValue) RegistrationCloseAt = value.Value; } }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public int? MinTeamSize { get => MinTeamMembers; set => MinTeamMembers = (byte?)value; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public int? MaxTeamSize { get => MaxTeamMembers; set => MaxTeamMembers = (byte?)value; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public Guid? OrganizerId { get => CreatedByUserId; set { if (value.HasValue) CreatedByUserId = value.Value; } }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public int? MaxTeams { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string? Status { get => StatusCode; set => StatusCode = value ?? "DRAFT"; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public DateTime? StartDate { get => RegistrationOpenAt; set { if (value.HasValue) RegistrationOpenAt = value.Value; } }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public DateTime? EndDate { get => SubmissionCloseAt; set { if (value.HasValue) SubmissionCloseAt = value.Value; } }
}
