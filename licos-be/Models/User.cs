using DocumentFormat.OpenXml.Bibliography;
using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class User
{
    public Guid UserId { get; set; }

    public string Email { get; set; } = null!;

    public string? FullName { get; set; }

    public string? AvatarUrl { get; set; }

    public Guid? AvatarMediaId { get; set; }

    public string Status { get; set; } = null!;

    public string? Contact { get; set; }

    public bool IsContactPublic { get; set; }

    public string? GoogleSub { get; set; }

    public string? TimeZoneId { get; set; }

    public DateTime? TimeZoneUpdatedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    [System.ComponentModel.DataAnnotations.Timestamp]
    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<AppealCase> AppealCaseAssignedOrganizerUsers { get; set; } = new List<AppealCase>();

    public virtual ICollection<AppealCase> AppealCaseRequesterUsers { get; set; } = new List<AppealCase>();

    public virtual ICollection<AppealEvent> AppealEvents { get; set; } = new List<AppealEvent>();

    public virtual ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

    public virtual Media? AvatarMedia { get; set; }

    public virtual ICollection<CertificateTemplate> CertificateTemplates { get; set; } = new List<CertificateTemplate>();

    public virtual ICollection<Competition> CompetitionApprovedByUsers { get; set; } = new List<Competition>();

    public virtual ICollection<CompetitionComment> CompetitionComments { get; set; } = new List<CompetitionComment>();

    public virtual ICollection<Competition> CompetitionCreatedByUsers { get; set; } = new List<Competition>();

    public virtual ICollection<Competition> CompetitionMentorReviewRequestedByUsers { get; set; } = new List<Competition>();

    public virtual ICollection<Competition> CompetitionMentorReviewedByUsers { get; set; } = new List<Competition>();

    public virtual ICollection<CompetitionOrganizerJudge> CompetitionOrganizerJudgeAssignedByUsers { get; set; } = new List<CompetitionOrganizerJudge>();

    public virtual ICollection<CompetitionOrganizerJudge> CompetitionOrganizerJudgeOrganizerUsers { get; set; } = new List<CompetitionOrganizerJudge>();

    public virtual ICollection<CompetitionParticipant> CompetitionParticipants { get; set; } = new List<CompetitionParticipant>();

    public virtual ICollection<Competition> CompetitionPausedByUsers { get; set; } = new List<Competition>();

    public virtual ICollection<Competition> CompetitionUpdatedByUsers { get; set; } = new List<Competition>();

    public virtual ICollection<Conversation> ConversationCreatedByUsers { get; set; } = new List<Conversation>();

    public virtual ICollection<Conversation> ConversationInitiatorUsers { get; set; } = new List<Conversation>();

    public virtual ICollection<ConversationParticipant> ConversationParticipants { get; set; } = new List<ConversationParticipant>();

    public virtual ICollection<IssuedCertificate> IssuedCertificateIssuedByUsers { get; set; } = new List<IssuedCertificate>();

    public virtual ICollection<IssuedCertificate> IssuedCertificateUsers { get; set; } = new List<IssuedCertificate>();

    public virtual ICollection<JudgeScoreSheet> JudgeScoreSheets { get; set; } = new List<JudgeScoreSheet>();

    public virtual ICollection<MessageRead> MessageReads { get; set; } = new List<MessageRead>();

    public virtual ICollection<Message> Messages { get; set; } = new List<Message>();

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual ICollection<OfficialScore> OfficialScoreFinalizedByUsers { get; set; } = new List<OfficialScore>();

    public virtual ICollection<OfficialScore> OfficialScoreUpdatedByUsers { get; set; } = new List<OfficialScore>();

    public virtual ICollection<PrizeAward> PrizeAwardAwardedByUsers { get; set; } = new List<PrizeAward>();

    public virtual ICollection<PrizeAward> PrizeAwardUsers { get; set; } = new List<PrizeAward>();

    public virtual ICollection<PublicPost> PublicPostCreatedByUsers { get; set; } = new List<PublicPost>();

    public virtual ICollection<PublicPost> PublicPostUpdatedByUsers { get; set; } = new List<PublicPost>();

    public virtual ICollection<Session> Sessions { get; set; } = new List<Session>();

    public virtual ICollection<Submission> SubmissionCreatedByUsers { get; set; } = new List<Submission>();

    public virtual ICollection<SubmissionLike> SubmissionLikes { get; set; } = new List<SubmissionLike>();

    public virtual ICollection<Submission> SubmissionUpdatedByUsers { get; set; } = new List<Submission>();

    public virtual ICollection<SubmissionVersion> SubmissionVersions { get; set; } = new List<SubmissionVersion>();

    public virtual ICollection<TeamInvite> TeamInvites { get; set; } = new List<TeamInvite>();

    public virtual ICollection<TeamMember> TeamMembers { get; set; } = new List<TeamMember>();

    public virtual ICollection<UserAccessAudit> UserAccessAuditActionByUsers { get; set; } = new List<UserAccessAudit>();

    public virtual ICollection<UserAccessAudit> UserAccessAuditUsers { get; set; } = new List<UserAccessAudit>();

    public virtual ICollection<UserSystemRole> UserSystemRoleGrantedByUsers { get; set; } = new List<UserSystemRole>();

    public virtual ICollection<UserSystemRole> UserSystemRoleUsers { get; set; } = new List<UserSystemRole>();
}
