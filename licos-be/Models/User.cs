using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class User
{
    public Guid UserId { get; set; }

    public string PrimaryEmail { get; set; } = null!;

    public string? DisplayName { get; set; }

    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public string? AvatarUrl { get; set; }

    public bool IsApproved { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public Guid? ApprovedByUserId { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<AccessRequest> AccessRequestReviewedByUsers { get; set; } = new List<AccessRequest>();

    public virtual ICollection<AccessRequest> AccessRequestUsers { get; set; } = new List<AccessRequest>();

    public virtual ICollection<AppealCase> AppealCaseAssignedOrganizerUsers { get; set; } = new List<AppealCase>();

    public virtual ICollection<AppealCase> AppealCaseRequesterUsers { get; set; } = new List<AppealCase>();

    public virtual ICollection<AppealEvent> AppealEvents { get; set; } = new List<AppealEvent>();

    public virtual ICollection<ApprovedAccount> ApprovedAccountApprovedByUsers { get; set; } = new List<ApprovedAccount>();

    public virtual ApprovedAccount? ApprovedAccountLinkedUser { get; set; }

    public virtual User? ApprovedByUser { get; set; }

    public virtual ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

    public virtual ICollection<CertificateTemplate> CertificateTemplates { get; set; } = new List<CertificateTemplate>();

    public virtual ICollection<Competition> CompetitionApprovedByUsers { get; set; } = new List<Competition>();

    public virtual ICollection<CompetitionComment> CompetitionComments { get; set; } = new List<CompetitionComment>();

    public virtual ICollection<Competition> CompetitionCreatedByUsers { get; set; } = new List<Competition>();

    public virtual ICollection<CompetitionParticipant> CompetitionParticipants { get; set; } = new List<CompetitionParticipant>();

    public virtual ICollection<Competition> CompetitionPausedByUsers { get; set; } = new List<Competition>();

    public virtual ICollection<Competition> CompetitionUpdatedByUsers { get; set; } = new List<Competition>();

    public virtual ICollection<Conversation> ConversationCreatedByUsers { get; set; } = new List<Conversation>();

    public virtual ICollection<Conversation> ConversationInitiatorUsers { get; set; } = new List<Conversation>();

    public virtual ICollection<ConversationParticipant> ConversationParticipants { get; set; } = new List<ConversationParticipant>();

    public virtual GoogleIdentity? GoogleIdentity { get; set; }

    public virtual ICollection<User> InverseApprovedByUser { get; set; } = new List<User>();

    public virtual ICollection<IssuedCertificate> IssuedCertificateIssuedByUsers { get; set; } = new List<IssuedCertificate>();

    public virtual ICollection<IssuedCertificate> IssuedCertificateUsers { get; set; } = new List<IssuedCertificate>();

    public virtual ICollection<JudgeScoreSheet> JudgeScoreSheets { get; set; } = new List<JudgeScoreSheet>();

    public virtual ICollection<MediaAsset> MediaAssets { get; set; } = new List<MediaAsset>();

    public virtual ICollection<MessageRead> MessageReads { get; set; } = new List<MessageRead>();

    public virtual ICollection<Message> Messages { get; set; } = new List<Message>();

    public virtual ICollection<NotificationRecipient> NotificationRecipients { get; set; } = new List<NotificationRecipient>();

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual ICollection<OfficialScore> OfficialScoreFinalizedByUsers { get; set; } = new List<OfficialScore>();

    public virtual ICollection<OfficialScore> OfficialScoreUpdatedByUsers { get; set; } = new List<OfficialScore>();

    public virtual ICollection<PrizeAward> PrizeAwardAwardedByUsers { get; set; } = new List<PrizeAward>();

    public virtual ICollection<PrizeAward> PrizeAwardUsers { get; set; } = new List<PrizeAward>();

    public virtual ICollection<PublicPage> PublicPageCreatedByUsers { get; set; } = new List<PublicPage>();

    public virtual ICollection<PublicPage> PublicPageUpdatedByUsers { get; set; } = new List<PublicPage>();

    public virtual ICollection<PublicPost> PublicPostCreatedByUsers { get; set; } = new List<PublicPost>();

    public virtual ICollection<PublicPost> PublicPostUpdatedByUsers { get; set; } = new List<PublicPost>();

    public virtual ICollection<Session> Sessions { get; set; } = new List<Session>();

    public virtual ICollection<Submission> SubmissionCreatedByUsers { get; set; } = new List<Submission>();

    public virtual ICollection<SubmissionLike> SubmissionLikes { get; set; } = new List<SubmissionLike>();

    public virtual ICollection<Submission> SubmissionUpdatedByUsers { get; set; } = new List<Submission>();

    public virtual ICollection<SubmissionVersion> SubmissionVersions { get; set; } = new List<SubmissionVersion>();

    public virtual ICollection<TeamInvitation> TeamInvitationInvitedByUsers { get; set; } = new List<TeamInvitation>();

    public virtual ICollection<TeamInvitation> TeamInvitationInvitedUsers { get; set; } = new List<TeamInvitation>();

    public virtual ICollection<UserSystemRole> UserSystemRoleGrantedByUsers { get; set; } = new List<UserSystemRole>();

    public virtual ICollection<UserSystemRole> UserSystemRoleUsers { get; set; } = new List<UserSystemRole>();
}
