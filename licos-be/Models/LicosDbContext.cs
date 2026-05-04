using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Models;

public partial class LicosDbContext : DbContext
{
    public LicosDbContext()
    {
    }

    public LicosDbContext(DbContextOptions<LicosDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AppealCase> AppealCases { get; set; }

    public virtual DbSet<AppealEvent> AppealEvents { get; set; }

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    public virtual DbSet<UserAccessAudit> UserAccessAudits { get; set; }

    public virtual DbSet<CertificateTemplate> CertificateTemplates { get; set; }

    public virtual DbSet<Competition> Competitions { get; set; }

    public virtual DbSet<Media> Media { get; set; }

    public virtual DbSet<CertTemplateField> CertTemplateFields { get; set; }

    public virtual DbSet<CompetitionComment> CompetitionComments { get; set; }

    public virtual DbSet<CompetitionOrganizerJudge> CompetitionOrganizerJudges { get; set; }

    public virtual DbSet<CompetitionParticipant> CompetitionParticipants { get; set; }

    public virtual DbSet<Conversation> Conversations { get; set; }

    public virtual DbSet<ConversationParticipant> ConversationParticipants { get; set; }

    public virtual DbSet<IssuedCertificate> IssuedCertificates { get; set; }

    public virtual DbSet<JudgeScoreItem> JudgeScoreItems { get; set; }

    public virtual DbSet<JudgeScoreSheet> JudgeScoreSheets { get; set; }


    public virtual DbSet<Message> Messages { get; set; }

    public virtual DbSet<MessageRead> MessageReads { get; set; }

    public virtual DbSet<Notification> Notifications { get; set; }

    public virtual DbSet<OfficialScore> OfficialScores { get; set; }

    public virtual DbSet<Prize> Prizes { get; set; }

    public virtual DbSet<PrizeAward> PrizeAwards { get; set; }

    public virtual DbSet<PrizeReward> PrizeRewards { get; set; }


    public virtual DbSet<PublicPost> PublicPosts { get; set; }

    public virtual DbSet<ScoringCriterion> ScoringCriteria { get; set; }

    public virtual DbSet<Session> Sessions { get; set; }

    public virtual DbSet<Submission> Submissions { get; set; }

    public virtual DbSet<SubmissionLike> SubmissionLikes { get; set; }

    public virtual DbSet<SubmissionVersion> SubmissionVersions { get; set; }

    public virtual DbSet<SystemRole> SystemRoles { get; set; }

    public virtual DbSet<Team> Teams { get; set; }


    public virtual DbSet<TeamMember> TeamMembers { get; set; }

    public virtual DbSet<TeamInvite> TeamInvites { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserSystemRole> UserSystemRoles { get; set; }

    public virtual DbSet<VwSubmissionRanking> VwSubmissionRankings { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppealCase>(entity =>
        {
            entity.ToTable("AppealCases", "competition", tb => tb.HasTrigger("trg_AppealCases_ValidateWindow"));

            entity.Property(e => e.AppealCaseId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.AppealReason).HasMaxLength(2000);
            entity.Property(e => e.ClosedAt).HasPrecision(0);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.DueAt).HasPrecision(0);
            entity.Property(e => e.ResolutionSummary).HasMaxLength(2000);
            entity.Property(e => e.ResolvedAt).HasPrecision(0);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.StatusCode)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("OPEN");
            entity.Property(e => e.SubmittedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.OldFinalScore)
                .HasColumnType("decimal(9, 2)")
                .HasDefaultValue(0m);
            entity.Property(e => e.FinalResolvedScore)
                .HasColumnType("decimal(9, 2)");
            entity.Property(e => e.TotalJudgesRequired)
                .HasDefaultValue(0);
            entity.Property(e => e.TotalJudgesResponded)
                .HasDefaultValue(0);

            entity.HasOne(d => d.AssignedOrganizerUser).WithMany(p => p.AppealCaseAssignedOrganizerUsers)
                .HasForeignKey(d => d.AssignedOrganizerUserId)
                .HasConstraintName("FK_AppealCases_AssignedOrganizerUser");

            entity.HasOne(d => d.DirectConversation).WithMany(p => p.AppealCases)
                .HasForeignKey(d => d.DirectConversationId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AppealCases_DirectConversation");

            entity.HasOne(d => d.OfficialScore).WithMany(p => p.AppealCases)
                .HasForeignKey(d => d.OfficialScoreId)
                .HasConstraintName("FK_AppealCases_OfficialScore");

            entity.HasOne(d => d.RequesterUser).WithMany(p => p.AppealCaseRequesterUsers)
                .HasForeignKey(d => d.RequesterUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AppealCases_RequesterUser");

            entity.HasOne(d => d.Submission).WithMany(p => p.AppealCases)
                .HasPrincipalKey(p => new { p.CompetitionId, p.SubmissionId })
                .HasForeignKey(d => new { d.CompetitionId, d.SubmissionId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AppealCases_Submission");
        });

        modelBuilder.Entity<AppealEvent>(entity =>
        {
            entity.ToTable("AppealEvents", "competition");

            entity.Property(e => e.AppealEventId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.EventAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.EventNote).HasMaxLength(2000);
            entity.Property(e => e.EventTypeCode)
                .HasMaxLength(32)
                .IsUnicode(false);
            entity.Property(e => e.NewValue).HasMaxLength(1000);
            entity.Property(e => e.OldValue).HasMaxLength(1000);

            entity.HasOne(d => d.AppealCase).WithMany(p => p.AppealEvents)
                .HasForeignKey(d => d.AppealCaseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AppealEvents_AppealCase");

            entity.HasOne(d => d.EventByUser).WithMany(p => p.AppealEvents)
                .HasForeignKey(d => d.EventByUserId)
                .HasConstraintName("FK_AppealEvents_EventByUser");
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs", "core");

            entity.HasIndex(e => new { e.CompetitionId, e.OccurredAt }, "IX_AuditLogs_Competition").IsDescending(false, true);

            entity.HasIndex(e => new { e.EntityTypeCode, e.EntityId, e.OccurredAt }, "IX_AuditLogs_Entity").IsDescending(false, false, true);

            entity.Property(e => e.AuditLogId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.ActionCode)
                .HasMaxLength(64)
                .IsUnicode(false);
            entity.Property(e => e.EntityTypeCode)
                .HasMaxLength(64)
                .IsUnicode(false);
            entity.Property(e => e.IpAddress)
                .HasMaxLength(64)
                .IsUnicode(false);
            entity.Property(e => e.OccurredAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.UserAgent).HasMaxLength(512);

            entity.HasOne(d => d.ActorUser).WithMany(p => p.AuditLogs)
                .HasForeignKey(d => d.ActorUserId)
                .HasConstraintName("FK_AuditLogs_ActorUser");

            entity.HasOne(d => d.Competition).WithMany(p => p.AuditLogs)
                .HasForeignKey(d => d.CompetitionId)
                .HasConstraintName("FK_AuditLogs_Competition");
        });

        modelBuilder.Entity<CertificateTemplate>(entity =>
        {
            entity.ToTable("CertificateTemplates", "competition");

            entity.HasIndex(e => e.TemplateCode, "UQ_CertificateTemplates_TemplateCode").IsUnique();

            entity.Property(e => e.CertificateTemplateId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.TemplateCode)
                .HasMaxLength(40)
                .IsUnicode(false);
            entity.Property(e => e.TemplateName).HasMaxLength(200);
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.BackgroundMedia).WithMany(p => p.CertificateTemplates)
                .HasForeignKey(d => d.BackgroundMediaId)
                .HasConstraintName("FK_CertificateTemplates_BackgroundMedia");



            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.CertificateTemplates)
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CertificateTemplates_CreatedByUser");
        });

        modelBuilder.Entity<Competition>(entity =>
{
    entity.ToTable("Competitions", "competition", tb =>
        {
            tb.HasTrigger("trg_Competitions_EnforceStatusBasedEditPolicy");
            tb.HasTrigger("trg_Competitions_EnsureOrganizerJudges");
        });

    entity.HasIndex(e => new { e.StatusCode, e.RegistrationOpenAt, e.SubmissionCloseAt }, "IX_Competitions_StatusCode");

    entity.HasIndex(e => e.CompetitionCode, "UQ_Competitions_CompetitionCode").IsUnique();

    entity.Property(e => e.CompetitionId).HasDefaultValueSql("(newsequentialid())");
    entity.Property(e => e.AppealCloseAt).HasPrecision(0);
    entity.Property(e => e.ApprovedAt).HasPrecision(0);
    entity.Property(e => e.AwardedAt).HasPrecision(0);
    entity.Property(e => e.ClosedAt).HasPrecision(0);
    entity.Property(e => e.CompetitionCode)
        .HasMaxLength(40)
        .IsUnicode(false);
    entity.Property(e => e.CreatedAt)
        .HasPrecision(0)
        .HasDefaultValueSql("(sysutcdatetime())");
    entity.Property(e => e.EvaluationModeCode)
        .HasMaxLength(20)
        .IsUnicode(false);
    entity.Property(e => e.FundingSourceCode)
        .HasMaxLength(16)
        .IsUnicode(false)
        .HasDefaultValue("LAB");
    entity.Property(e => e.LikeWeightPct).HasColumnType("decimal(5, 2)");
    entity.Property(e => e.MentorReviewNote).HasMaxLength(1000);
    entity.Property(e => e.MentorReviewRequestedAt).HasPrecision(0);
    entity.Property(e => e.MentorReviewStatusCode)
        .HasMaxLength(16)
        .IsUnicode(false)
        .HasDefaultValue("NOT_REQUESTED");
    entity.Property(e => e.MentorReviewedAt).HasPrecision(0);
    entity.Property(e => e.OrganizerWeightPct)
        .HasDefaultValue(100.00m)
        .HasColumnType("decimal(5, 2)");
    entity.Property(e => e.ParticipationModeCode)
        .HasMaxLength(16)
        .IsUnicode(false);
    entity.Property(e => e.PauseReason).HasMaxLength(1000);
    entity.Property(e => e.PausedAt).HasPrecision(0);
    entity.Property(e => e.PreviousStatusCode)
        .HasMaxLength(32)
        .IsUnicode(false);
    entity.Property(e => e.RegistrationCloseAt).HasPrecision(0);
    entity.Property(e => e.RegistrationOpenAt).HasPrecision(0);
    entity.Property(e => e.ExpectedResultsPublishedAt).HasPrecision(0);
    entity.Property(e => e.ResultsPublishedAt).HasPrecision(0);
    entity.Property(e => e.AppealReceptionDays);
    entity.Property(e => e.MaxTeams);
    entity.Property(e => e.RowVersion)
        .IsRowVersion()
        .IsConcurrencyToken();
    entity.Property(e => e.StatusCode)
        .HasMaxLength(32)
        .IsUnicode(false)
        .HasDefaultValue("DRAFT");
    entity.Property(e => e.SubmissionCloseAt).HasPrecision(0);
    entity.Property(e => e.SubmissionDriveUrl).HasMaxLength(1000);
    entity.Property(e => e.SubmissionOpenAt).HasPrecision(0);
    entity.Property(e => e.Summary).HasMaxLength(1000);
    entity.Property(e => e.Title).HasMaxLength(200);
    entity.Property(e => e.TotalBudgetVnd).HasColumnType("decimal(18, 2)");
    entity.Property(e => e.UpdatedAt)
        .HasPrecision(0)
        .HasDefaultValueSql("(sysutcdatetime())");
    entity.Property(e => e.VotingCloseAt).HasPrecision(0);
    entity.Property(e => e.VotingOpenAt).HasPrecision(0);

    entity.HasOne(d => d.ApprovedByUser).WithMany(p => p.CompetitionApprovedByUsers)
        .HasForeignKey(d => d.ApprovedByUserId)
        .HasConstraintName("FK_Competitions_ApprovedByUser");

    entity.HasOne(d => d.Banner).WithMany(p => p.Competitions)
        .HasForeignKey(d => d.BannerId)
        .HasConstraintName("FK_Competitions_Banner");

    entity.HasOne(d => d.CreatedByUser).WithMany(p => p.CompetitionCreatedByUsers)
        .HasForeignKey(d => d.CreatedByUserId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_Competitions_CreatedByUser");

    entity.HasOne(d => d.MentorReviewRequestedByUser).WithMany(p => p.CompetitionMentorReviewRequestedByUsers)
        .HasForeignKey(d => d.MentorReviewRequestedByUserId)
        .HasConstraintName("FK_Competitions_MentorReviewRequestedByUser");

    entity.HasOne(d => d.MentorReviewedByUser).WithMany(p => p.CompetitionMentorReviewedByUsers)
        .HasForeignKey(d => d.MentorReviewedByUserId)
        .HasConstraintName("FK_Competitions_MentorReviewedByUser");

    entity.HasOne(d => d.PausedByUser).WithMany(p => p.CompetitionPausedByUsers)
        .HasForeignKey(d => d.PausedByUserId)
        .HasConstraintName("FK_Competitions_PausedByUser");

    entity.HasOne(d => d.UpdatedByUser).WithMany(p => p.CompetitionUpdatedByUsers)
        .HasForeignKey(d => d.UpdatedByUserId)
        .HasConstraintName("FK_Competitions_UpdatedByUser");
});

        modelBuilder.Entity<Media>(entity =>
        {
            entity.ToTable("Media", "content");

            entity.HasKey(e => e.MediaId);

            entity.Property(e => e.MediaId)
                .HasDefaultValueSql("(newsequentialid())");

            entity.Property(e => e.Type).HasMaxLength(50);
            entity.Property(e => e.CloudinaryPublicId).HasMaxLength(200);
            entity.Property(e => e.UploadedAt).HasPrecision(0);
            entity.Property(e => e.Url).HasMaxLength(1000);

            entity.HasOne(d => d.Competition).WithMany(p => p.Media)
                .HasForeignKey(d => d.CompetitionId)
                .HasConstraintName("FK_Media_Competition");
        });

        modelBuilder.Entity<CertTemplateField>(entity =>
        {
            entity.HasKey(e => e.FieldId).HasName("PK__CertTemp__C8B6FF275353C2E7");

            entity.ToTable("CertTemplateField");

            entity.Property(e => e.FieldId)
                .HasDefaultValueSql("(newsequentialid())")
                .HasColumnName("FieldID");
            entity.Property(e => e.FieldName).HasMaxLength(50);
            entity.Property(e => e.Style).HasMaxLength(500);
            entity.Property(e => e.TemplateId).HasColumnName("TemplateID");
            entity.Property(e => e.PosX).HasColumnType("float");
            entity.Property(e => e.PosY).HasColumnType("float");
            entity.Property(e => e.Width).HasColumnType("float");
            entity.Property(e => e.Height).HasColumnType("float");

            entity.HasOne(d => d.Template).WithMany(p => p.CertTemplateFields)
                .HasForeignKey(d => d.TemplateId)
                .HasConstraintName("FK__CertTempl__Templ__797309D9");
        });
        modelBuilder.Entity<CompetitionComment>(entity =>
        {
            entity.HasKey(e => e.CommentId);
            entity.ToTable("CompetitionComments", "engagement");

            entity.Property(e => e.CommentId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.Body).HasMaxLength(2000);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.DeletedAt).HasPrecision(0);
            entity.Property(e => e.EditedAt).HasPrecision(0);

            entity.HasOne(d => d.Competition).WithMany(p => p.CompetitionComments)
                .HasForeignKey(d => d.CompetitionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CompetitionComments_Competition");

            entity.HasOne(d => d.User).WithMany(p => p.CompetitionComments)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CompetitionComments_User");
        });

        modelBuilder.Entity<CompetitionOrganizerJudge>(entity =>
{
    entity.ToTable("CompetitionOrganizerJudges", "competition", tb => tb.HasTrigger("trg_CompetitionOrganizerJudges_EnforcePolicy"));

    entity.HasIndex(e => new { e.CompetitionId, e.OrganizerUserId }, "UQ_CompetitionOrganizerJudges_CompetitionOrganizer").IsUnique();

    entity.Property(e => e.CompetitionOrganizerJudgeId).HasDefaultValueSql("(newsequentialid())");
    entity.Property(e => e.AssignedAt)
        .HasPrecision(0)
        .HasDefaultValueSql("(sysutcdatetime())");

    entity.HasOne(d => d.AssignedByUser).WithMany(p => p.CompetitionOrganizerJudgeAssignedByUsers)
        .HasForeignKey(d => d.AssignedByUserId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_CompetitionOrganizerJudges_AssignedByUser");

    entity.HasOne(d => d.Competition).WithMany(p => p.CompetitionOrganizerJudges)
        .HasForeignKey(d => d.CompetitionId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_CompetitionOrganizerJudges_Competition");

    entity.HasOne(d => d.OrganizerUser).WithMany(p => p.CompetitionOrganizerJudgeOrganizerUsers)
        .HasForeignKey(d => d.OrganizerUserId)
        .OnDelete(DeleteBehavior.ClientSetNull)
        .HasConstraintName("FK_CompetitionOrganizerJudges_OrganizerUser");
});

        modelBuilder.Entity<CompetitionParticipant>(entity =>
        {
            entity.HasKey(e => e.ParticipantId);

            entity.ToTable("CompetitionParticipants", "competition");

            entity.HasIndex(e => new { e.UserId, e.CompetitionId }, "IX_CompetitionParticipants_UserId");

            entity.HasIndex(e => new { e.CompetitionId, e.ParticipantId }, "UQ_CompetitionParticipants_CompetitionParticipant").IsUnique();

            entity.HasIndex(e => new { e.CompetitionId, e.UserId }, "UQ_CompetitionParticipants_CompetitionUser").IsUnique();

            entity.Property(e => e.ParticipantId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.DisqualifiedAt).HasPrecision(0);
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.Property(e => e.RegisteredAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.RegistrationStatusCode)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("REGISTERED");
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.WithdrawnAt).HasPrecision(0);

            entity.HasOne(d => d.Competition).WithMany(p => p.CompetitionParticipants)
                .HasForeignKey(d => d.CompetitionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CompetitionParticipants_Competition");

            entity.HasOne(d => d.User).WithMany(p => p.CompetitionParticipants)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CompetitionParticipants_User");
        });

        modelBuilder.Entity<Conversation>(entity =>
        {
            entity.ToTable("Conversations", "messaging");

            entity.HasIndex(e => new { e.CompetitionId, e.ConversationTypeCode, e.InitiatorUserId }, "IX_Conversations_DirectPerMember")
                .IsUnique()
                .HasFilter("([ConversationTypeCode]='DIRECT')");

            entity.HasIndex(e => new { e.CompetitionId, e.ConversationTypeCode }, "IX_Conversations_GeneralPerCompetition")
                .IsUnique()
                .HasFilter("([ConversationTypeCode]='GENERAL')");

            entity.Property(e => e.ConversationId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.ClosedAt).HasPrecision(0);
            entity.Property(e => e.ConversationTypeCode)
                .HasMaxLength(16)
                .IsUnicode(false);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.LastMessageAt).HasPrecision(0);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.Title).HasMaxLength(200);
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.Competition).WithMany(p => p.Conversations)
                .HasForeignKey(d => d.CompetitionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Conversations_Competition");

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.ConversationCreatedByUsers)
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Conversations_CreatedByUser");

            entity.HasOne(d => d.InitiatorUser).WithMany(p => p.ConversationInitiatorUsers)
                .HasForeignKey(d => d.InitiatorUserId)
                .HasConstraintName("FK_Conversations_InitiatorUser");
        });

        modelBuilder.Entity<ConversationParticipant>(entity =>
        {
            entity.ToTable("ConversationParticipants", "messaging");

            entity.HasIndex(e => new { e.ConversationId, e.UserId }, "UQ_ConversationParticipants_ConversationUser").IsUnique();

            entity.Property(e => e.ConversationParticipantId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.JoinedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.LeftAt).HasPrecision(0);
            entity.Property(e => e.ParticipantRoleCode)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("MEMBER");
            entity.Property(e => e.LastReadAt).HasPrecision(0)
                .IsRequired(false);
            entity.Property(e => e.ChatRestrictedUntil)
                .HasPrecision(0)        
                .IsRequired(false);
            entity.HasOne(d => d.Conversation).WithMany(p => p.ConversationParticipants)
                .HasForeignKey(d => d.ConversationId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ConversationParticipants_Conversation");

            entity.HasOne(d => d.User).WithMany(p => p.ConversationParticipants)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ConversationParticipants_User");
        });

        modelBuilder.Entity<IssuedCertificate>(entity =>
        {
            entity.ToTable("IssuedCertificates", "competition");

            entity.HasIndex(e => e.CertificateCode, "UQ_IssuedCertificates_CertificateCode").IsUnique();

            entity.Property(e => e.IssuedCertificateId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.CertificateCode)
                .HasMaxLength(64)
                .IsUnicode(false);
            entity.Property(e => e.FileUrl).HasMaxLength(1000);
            entity.Property(e => e.IssuedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IssuedToName).HasMaxLength(200);
            entity.Property(e => e.RecipientTypeCode)
                .HasMaxLength(16)
                .IsUnicode(false);

            entity.HasOne(d => d.CertificateTemplate).WithMany(p => p.IssuedCertificates)
                .HasForeignKey(d => d.CertificateTemplateId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_IssuedCertificates_Template");

            entity.HasOne(d => d.Competition).WithMany(p => p.IssuedCertificates)
                .HasForeignKey(d => d.CompetitionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_IssuedCertificates_Competition");

            entity.HasOne(d => d.IssuedByUser).WithMany(p => p.IssuedCertificateIssuedByUsers)
                .HasForeignKey(d => d.IssuedByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_IssuedCertificates_IssuedByUser");

            entity.HasOne(d => d.PrizeAward).WithMany(p => p.IssuedCertificates)
                .HasForeignKey(d => d.PrizeAwardId)
                .HasConstraintName("FK_IssuedCertificates_PrizeAward");

            entity.HasOne(d => d.User).WithMany(p => p.IssuedCertificateUsers)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_IssuedCertificates_User");

            entity.HasOne(d => d.Submission).WithMany(p => p.IssuedCertificates)
                .HasPrincipalKey(p => new { p.CompetitionId, p.SubmissionId })
                .HasForeignKey(d => new { d.CompetitionId, d.SubmissionId })
                .HasConstraintName("FK_IssuedCertificates_Submission");

            entity.HasOne(d => d.Team).WithMany(p => p.IssuedCertificates)
                .HasPrincipalKey(p => new { p.CompetitionId, p.TeamId })
                .HasForeignKey(d => new { d.CompetitionId, d.TeamId })
                .HasConstraintName("FK_IssuedCertificates_Team");
        });

        modelBuilder.Entity<JudgeScoreItem>(entity =>
        {
            entity.ToTable("JudgeScoreItems", "competition");

            entity.HasIndex(e => new { e.JudgeScoreSheetId, e.CriterionId }, "UQ_JudgeScoreItems_SheetCriterion").IsUnique();

            entity.Property(e => e.JudgeScoreItemId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.Comment).HasMaxLength(1000);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.RawScore).HasColumnType("decimal(9, 2)");

            entity.HasOne(d => d.Criterion).WithMany(p => p.JudgeScoreItems)
                .HasForeignKey(d => d.CriterionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_JudgeScoreItems_Criterion");

            entity.HasOne(d => d.JudgeScoreSheet).WithMany(p => p.JudgeScoreItems)
                .HasForeignKey(d => d.JudgeScoreSheetId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_JudgeScoreItems_Sheet");
        });

        modelBuilder.Entity<JudgeScoreSheet>(entity =>
        {
            entity.ToTable("JudgeScoreSheets", "competition");

            entity.HasIndex(e => new { e.CompetitionId, e.JudgeUserId, e.SubmissionId }, "IX_JudgeScoreSheets_CompetitionJudge");

            entity.HasIndex(e => new { e.SubmissionId, e.JudgeUserId }, "UQ_JudgeScoreSheets_SubmissionJudge").IsUnique();

            entity.Property(e => e.JudgeScoreSheetId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.FinalizedAt).HasPrecision(0);
            entity.Property(e => e.JudgeComment).HasMaxLength(2000);
            entity.Property(e => e.NormalizedScore).HasColumnType("decimal(9, 2)");
            entity.Property(e => e.RawTotalScore).HasColumnType("decimal(9, 2)");
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.JudgeUser).WithMany(p => p.JudgeScoreSheets)
                .HasForeignKey(d => d.JudgeUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_JudgeScoreSheets_JudgeUser");

            entity.HasOne(d => d.ScoredVersion).WithMany(p => p.JudgeScoreSheets)
                .HasForeignKey(d => d.ScoredVersionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_JudgeScoreSheets_ScoredVersion");

            entity.HasOne(d => d.Submission).WithMany(p => p.JudgeScoreSheets)
                .HasPrincipalKey(p => new { p.CompetitionId, p.SubmissionId })
                .HasForeignKey(d => new { d.CompetitionId, d.SubmissionId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_JudgeScoreSheets_Submission");
        });


        modelBuilder.Entity<Message>(entity =>
        {
            entity.ToTable("Messages", "messaging");

            entity.HasIndex(e => new { e.ConversationId, e.SentAt }, "IX_Messages_ConversationSentAt").IsDescending(false, true);

            entity.Property(e => e.MessageId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.AttachmentPath).HasMaxLength(1000);
            entity.Property(e => e.DeletedAt).HasPrecision(0);
            entity.Property(e => e.EditedAt).HasPrecision(0);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.SentAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.Conversation).WithMany(p => p.Messages)
                .HasForeignKey(d => d.ConversationId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Messages_Conversation");

            entity.HasOne(d => d.SenderUser).WithMany(p => p.Messages)
                .HasForeignKey(d => d.SenderUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Messages_SenderUser");
        });

        modelBuilder.Entity<MessageRead>(entity =>
        {
            entity.ToTable("MessageReads", "messaging");

            entity.HasIndex(e => new { e.MessageId, e.UserId }, "UQ_MessageReads_MessageUser").IsUnique();

            entity.Property(e => e.MessageReadId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.ReadAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.Message).WithMany(p => p.MessageReads)
                .HasForeignKey(d => d.MessageId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_MessageReads_Message");

            entity.HasOne(d => d.User).WithMany(p => p.MessageReads)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_MessageReads_User");
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notifications", "engagement");

            entity.Property(e => e.NotificationId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Message).HasMaxLength(2000);
            entity.Property(e => e.Title).HasMaxLength(200);
            entity.Property(e => e.Type).HasMaxLength(50);

            entity.HasOne(d => d.Receiver).WithMany(p => p.Notifications)
                .HasForeignKey(d => d.ReceiverId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Notifications_Receiver");
        });

        modelBuilder.Entity<OfficialScore>(entity =>
        {
            entity.ToTable("OfficialScores", "competition");

            entity.HasIndex(e => new { e.CompetitionId, e.FinalScore, e.OrganizerNormalizedScore, e.LikeCount, e.RankNumber }, "IX_OfficialScores_CompetitionRank").IsDescending(false, true, true, true, false);

            entity.HasIndex(e => e.SubmissionId, "UQ_OfficialScores_Submission").IsUnique();

            entity.Property(e => e.OfficialScoreId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.ConsensusSummary).HasMaxLength(2000);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.FinalScore).HasColumnType("decimal(9, 2)");
            entity.Property(e => e.FinalizedAt).HasPrecision(0);
            entity.Property(e => e.LikeNormalizedScore).HasColumnType("decimal(9, 2)");
            entity.Property(e => e.OrganizerNormalizedScore).HasColumnType("decimal(9, 2)");
            entity.Property(e => e.OrganizerRawScore).HasColumnType("decimal(9, 2)");
            entity.Property(e => e.PublishedAt).HasPrecision(0);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.FinalizedByUser).WithMany(p => p.OfficialScoreFinalizedByUsers)
                .HasForeignKey(d => d.FinalizedByUserId)
                .HasConstraintName("FK_OfficialScores_FinalizedByUser");

            entity.HasOne(d => d.ScoredVersion).WithMany(p => p.OfficialScores)
                .HasForeignKey(d => d.ScoredVersionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OfficialScores_ScoredVersion");

            entity.HasOne(d => d.UpdatedByUser).WithMany(p => p.OfficialScoreUpdatedByUsers)
                .HasForeignKey(d => d.UpdatedByUserId)
                .HasConstraintName("FK_OfficialScores_UpdatedByUser");

            entity.HasOne(d => d.Submission).WithMany(p => p.OfficialScores)
                .HasPrincipalKey(p => new { p.CompetitionId, p.SubmissionId })
                .HasForeignKey(d => new { d.CompetitionId, d.SubmissionId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OfficialScores_Submission");
        });

        modelBuilder.Entity<Prize>(entity =>
        {
            entity.ToTable("Prizes", "competition");

            entity.Property(e => e.PrizeId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.PrizeDescription).HasMaxLength(1000);
            entity.Property(e => e.PrizeName).HasMaxLength(200);
            entity.Property(e => e.MonetaryValue).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Competition).WithMany(p => p.Prizes)
                .HasForeignKey(d => d.CompetitionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Prizes_Competition");

            entity.HasOne(d => d.CertificateTemplate).WithMany(p => p.Prizes)
                .HasForeignKey(d => d.CertificateTemplateId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_Prizes_CertificateTemplate");
        });

        modelBuilder.Entity<PrizeReward>(entity =>
        {
            entity.ToTable("PrizeRewards", "competition");

            entity.Property(e => e.PrizeRewardId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.RewardName).HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.Quantity).HasDefaultValue(1);
            entity.Property(e => e.Value).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Prize).WithMany(p => p.Rewards)
                .HasForeignKey(d => d.PrizeId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_PrizeRewards_Prize");

            entity.HasOne(d => d.Image).WithMany(p => p.PrizeRewards)
                .HasForeignKey(d => d.ImageId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_PrizeRewards_Image");
        });

        modelBuilder.Entity<PrizeAward>(entity =>
        {
            entity.ToTable("PrizeAwards", "competition");

            entity.Property(e => e.PrizeAwardId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.AwardNote).HasMaxLength(1000);
            entity.Property(e => e.MediaId);
            entity.Property(e => e.IsAwarded).HasDefaultValue(false);
            entity.Property(e => e.AwardedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");

            entity.Property(e => e.IsAwarded)
                .IsRequired()
                .HasDefaultValue(false);

            entity.HasOne(d => d.AwardedByUser).WithMany(p => p.PrizeAwardAwardedByUsers)
                .HasForeignKey(d => d.AwardedByUserId)
                .HasConstraintName("FK_PrizeAwards_AwardedByUser");

            entity.HasOne(d => d.Competition).WithMany(p => p.PrizeAwards)
                .HasForeignKey(d => d.CompetitionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PrizeAwards_Competition");

            entity.HasOne(d => d.Prize).WithMany(p => p.PrizeAwards)
                .HasForeignKey(d => d.PrizeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PrizeAwards_Prize");

            entity.HasOne(d => d.Media).WithMany(p => p.PrizeAwards)
                .HasForeignKey(d => d.MediaId)
                .HasConstraintName("FK_PrizeAwards_Media");

            entity.HasOne(d => d.User).WithMany(p => p.PrizeAwardUsers)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_PrizeAwards_User");

            entity.HasOne(d => d.Submission).WithMany(p => p.PrizeAwards)
                .HasPrincipalKey(p => new { p.CompetitionId, p.SubmissionId })
                .HasForeignKey(d => new { d.CompetitionId, d.SubmissionId })
                .HasConstraintName("FK_PrizeAwards_Submission");

            entity.HasOne(d => d.Team).WithMany(p => p.PrizeAwards)
                .HasPrincipalKey(p => new { p.CompetitionId, p.TeamId })
                .HasForeignKey(d => new { d.CompetitionId, d.TeamId })
                .HasConstraintName("FK_PrizeAwards_Team");
        });

        modelBuilder.Entity<PublicPost>(entity =>
        {
            entity.ToTable("PublicPosts", "content");

            entity.HasIndex(e => new { e.StatusCode, e.PublishedAt }, "IX_PublicPosts_StatusPublishedAt").IsDescending(false, true);

            entity.HasIndex(e => e.PostCode, "UQ_PublicPosts_PostCode").IsUnique();

            entity.Property(e => e.PublicPostId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Excerpt).HasMaxLength(1000);
            entity.Property(e => e.PostCode)
                .HasMaxLength(40)
                .IsUnicode(false);
            entity.Property(e => e.PublishedAt).HasPrecision(0);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.StatusCode)
                .HasMaxLength(16)
                .IsUnicode(false)
                .HasDefaultValue("DRAFT");
            entity.Property(e => e.Title).HasMaxLength(200);
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");



            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.PublicPostCreatedByUsers)
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PublicPosts_CreatedByUser");

            entity.HasOne(d => d.UpdatedByUser).WithMany(p => p.PublicPostUpdatedByUsers)
                .HasForeignKey(d => d.UpdatedByUserId)
                .HasConstraintName("FK_PublicPosts_UpdatedByUser");

            entity.HasOne(d => d.CoverMedia).WithMany(p => p.PublicPosts)
                .HasForeignKey(d => d.CoverMediaId)
                .HasConstraintName("FK_PublicPosts_Media_CoverMediaId");
        });

        modelBuilder.Entity<ScoringCriterion>(entity =>
        {
            entity.HasKey(e => e.CriterionId);

            entity.ToTable("ScoringCriteria", "competition", tb =>
            {
                tb.HasTrigger("trg_ScoringCriteria_EnforceDraftOnlyEdit");
            });

            entity.HasIndex(e => new { e.CompetitionId, e.CriterionCode }, "UQ_ScoringCriteria_CompetitionCode").IsUnique();

            entity.Property(e => e.CriterionId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.CriterionCode)
                .HasMaxLength(40)
                .IsUnicode(false);
            entity.Property(e => e.CriterionName).HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.MaxScore)
                .HasDefaultValue(100.00m)
                .HasColumnType("decimal(9, 2)");
            entity.Property(e => e.SortOrder).HasDefaultValue(1);
            entity.Property(e => e.WeightPct)
                .HasDefaultValue(100.00m)
                .HasColumnType("decimal(5, 2)");

            entity.HasOne(d => d.Competition).WithMany(p => p.ScoringCriteria)
                .HasForeignKey(d => d.CompetitionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ScoringCriteria_Competition");
        });

        modelBuilder.Entity<Session>(entity =>
        {
            entity.ToTable("Sessions", "auth");

            entity.HasIndex(e => new { e.UserId, e.ExpiresAt }, "IX_Sessions_UserId_ExpiresAt");

            entity.Property(e => e.SessionId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.ClientIp)
                .HasMaxLength(64)
                .IsUnicode(false);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.ExpiresAt).HasPrecision(0);
            entity.Property(e => e.LastSeenAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.PreviousRefreshTokenHash)
                .HasMaxLength(128)
                .IsUnicode(false);
            entity.Property(e => e.RefreshTokenHash)
                .HasMaxLength(128)
                .IsUnicode(false);
            entity.Property(e => e.RevokeReason)
                .HasMaxLength(128)
                .IsUnicode(false);
            entity.Property(e => e.RevokedAt).HasPrecision(0);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.TokenVersion).HasDefaultValue(1);
            entity.Property(e => e.UserAgent).HasMaxLength(512);

            entity.HasOne(d => d.User).WithMany(p => p.Sessions)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Sessions_User");
        });

        modelBuilder.Entity<Submission>(entity =>
        {
            entity.ToTable("Submissions", "competition", tb => tb.HasTrigger("trg_Submissions_ValidateOwnerMode"));

            entity.HasIndex(e => new { e.CompetitionId, e.ParticipantId }, "IX_Submissions_CompetitionParticipant")
                .IsUnique()
                .HasFilter("([ParticipantId] IS NOT NULL)");

            entity.HasIndex(e => new { e.CompetitionId, e.TeamId }, "IX_Submissions_CompetitionTeam")
                .IsUnique()
                .HasFilter("([TeamId] IS NOT NULL)");

            entity.HasIndex(e => new { e.CompetitionId, e.SubmissionId }, "UQ_Submissions_CompetitionSubmission").IsUnique();

            entity.Property(e => e.SubmissionId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.DisqualifiedReason).HasMaxLength(1000);
            entity.Property(e => e.LatestSubmittedAt).HasPrecision(0);
            entity.Property(e => e.OwnerTypeCode)
                .HasMaxLength(16)
                .IsUnicode(false);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.StatusCode)
                .HasMaxLength(32)
                .IsUnicode(false)
                .HasDefaultValue("ACTIVE");
            entity.Property(e => e.Title).HasMaxLength(200);
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.WithdrawnAt).HasPrecision(0);

            entity.HasOne(d => d.Competition).WithMany(p => p.Submissions)
                .HasForeignKey(d => d.CompetitionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Submissions_Competition");

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.SubmissionCreatedByUsers)
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Submissions_CreatedByUser");

            entity.HasOne(d => d.UpdatedByUser).WithMany(p => p.SubmissionUpdatedByUsers)
                .HasForeignKey(d => d.UpdatedByUserId)
                .HasConstraintName("FK_Submissions_UpdatedByUser");

            entity.HasOne(d => d.CompetitionParticipant).WithOne(p => p.Submission)
                .HasPrincipalKey<CompetitionParticipant>(p => new { p.CompetitionId, p.ParticipantId })
                .HasForeignKey<Submission>(d => new { d.CompetitionId, d.ParticipantId })
                .HasConstraintName("FK_Submissions_Participant");

            entity.HasOne(d => d.Team).WithOne(p => p.Submission)
                .HasPrincipalKey<Team>(p => new { p.CompetitionId, p.TeamId })
                .HasForeignKey<Submission>(d => new { d.CompetitionId, d.TeamId })
                .HasConstraintName("FK_Submissions_Team");
        });

        modelBuilder.Entity<SubmissionLike>(entity =>
        {
            entity.ToTable("SubmissionLikes", "engagement", tb => tb.HasTrigger("trg_SubmissionLikes_ValidateRules"));

            entity.HasIndex(e => new { e.SubmissionId, e.LikedByUserId }, "IX_SubmissionLikes_ActiveLike")
                .IsUnique()
                .HasFilter("([IsActive]=(1))");

            entity.HasIndex(e => new { e.CompetitionId, e.SubmissionId, e.IsActive }, "IX_SubmissionLikes_CompetitionSubmission");

            entity.Property(e => e.SubmissionLikeId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.LikedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.UnlikedAt).HasPrecision(0);

            entity.HasOne(d => d.LikedByUser).WithMany(p => p.SubmissionLikes)
                .HasForeignKey(d => d.LikedByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SubmissionLikes_User");

            entity.HasOne(d => d.Submission).WithMany(p => p.SubmissionLikes)
                .HasPrincipalKey(p => new { p.CompetitionId, p.SubmissionId })
                .HasForeignKey(d => new { d.CompetitionId, d.SubmissionId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SubmissionLikes_Submission");
        });

        modelBuilder.Entity<SubmissionVersion>(entity =>
        {
            entity.ToTable("SubmissionVersions", "competition");

            entity.HasIndex(e => new { e.SubmissionId, e.SubmittedAt }, "IX_SubmissionVersions_SubmissionSubmittedAt").IsDescending(false, true);

            entity.HasIndex(e => new { e.SubmissionId, e.VersionNumber }, "UQ_SubmissionVersions_SubmissionVersion").IsUnique();

            entity.Property(e => e.SubmissionVersionId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.ArtifactPath).HasMaxLength(1000);
            entity.Property(e => e.ChecksumSha256)
                .HasMaxLength(64)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.DemoUrl).HasMaxLength(1000);
            entity.Property(e => e.InvalidReason).HasMaxLength(500);
            entity.Property(e => e.IsValid).HasDefaultValue(true);
            entity.Property(e => e.ReleaseNotes).HasMaxLength(2000);
            entity.Property(e => e.SourceCodeUrl).HasMaxLength(1000);
            entity.Property(e => e.SubmittedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Summary).HasMaxLength(2000);
            entity.Property(e => e.Title).HasMaxLength(200);
            entity.Property(e => e.VersionLabel).HasMaxLength(100);

            entity.HasOne(d => d.Submission).WithMany(p => p.SubmissionVersions)
                .HasForeignKey(d => d.SubmissionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SubmissionVersions_Submission");

            entity.HasOne(d => d.SubmittedByUser).WithMany(p => p.SubmissionVersions)
                .HasForeignKey(d => d.SubmittedByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SubmissionVersions_SubmittedByUser");
        });

        modelBuilder.Entity<SystemRole>(entity =>
        {
            entity.HasKey(e => e.RoleId);

            entity.ToTable("SystemRoles", "auth");

            entity.HasIndex(e => e.RoleCode, "UQ_SystemRoles_RoleCode").IsUnique();

            entity.Property(e => e.RoleId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsAssignable).HasDefaultValue(true);
            entity.Property(e => e.RoleCode)
                .HasMaxLength(32)
                .IsUnicode(false);
            entity.Property(e => e.RoleName).HasMaxLength(100);
        });

        modelBuilder.Entity<Team>(entity =>
        {
            entity.ToTable("Teams", "competition", tb => tb.HasTrigger("trg_Teams_ValidateCompetitionMode"));

            entity.HasIndex(e => new { e.CompetitionId, e.TeamName }, "UQ_Teams_CompetitionName").IsUnique();

            entity.Property(e => e.TeamId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.TeamDescription).HasMaxLength(1000);
            entity.Property(e => e.Status).HasDefaultValue((byte)0);
            entity.Property(e => e.TeamName).HasMaxLength(150);
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();

            entity.HasOne(d => d.Competition).WithMany(p => p.Teams)
                .HasForeignKey(d => d.CompetitionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Teams_Competition");
        });

        modelBuilder.Entity<TeamMember>(entity =>
        {
            entity.HasKey(e => new { e.TeamId, e.UserId });

            entity.ToTable("TeamMembers", "competition", tb => tb.HasTrigger("trg_TeamMembers_ValidateCapacity"));

            entity.HasIndex(e => e.TeamId, "IX_TeamMembers_ActiveCaptain")
                .IsUnique()
                .HasFilter("([State]=(1) AND [IsLeader]=(1))");

            entity.HasIndex(e => new { e.UserId, e.State }, "IX_TeamMembers_UserState");

            entity.Property(e => e.JoinedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.State).HasDefaultValue(true);

            entity.HasOne(d => d.Team).WithMany(p => p.TeamMembers)
                .HasForeignKey(d => d.TeamId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TeamMembers_Team");

            entity.HasOne(d => d.User).WithMany(p => p.TeamMembers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TeamMembers_User");
        });

        modelBuilder.Entity<TeamInvite>(entity =>
        {
            entity.HasKey(e => e.InviteId).HasName("PK_TeamInvite");

            entity.ToTable("TeamInvites", "competition");

            entity.Property(e => e.InviteId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("InviteID");
            entity.Property(e => e.TeamId).HasColumnName("TeamID");
            entity.Property(e => e.ReceiverId).HasColumnName("ReceiverID");
            entity.Property(e => e.State)
                .HasColumnType("tinyint")
                .HasDefaultValue((byte)0);
            entity.Property(e => e.InvitedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Team).WithMany(p => p.TeamInvites)
                .HasForeignKey(d => d.TeamId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_TeamInvite_Team");

            entity.HasOne(d => d.Receiver).WithMany(p => p.TeamInvites)
                .HasForeignKey(d => d.ReceiverId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_TeamInvite_User");
        });

        modelBuilder.Entity<User>(entity =>
{
    entity.ToTable("Users", "auth");

    entity.HasIndex(e => new { e.Status, e.Email }, "IX_Users_Status_Email");

    entity.HasIndex(e => e.Email, "UQ_Users_Email").IsUnique();

    entity.Property(e => e.UserId).HasDefaultValueSql("(newsequentialid())");
    entity.Property(e => e.AvatarUrl).HasMaxLength(1000);
    entity.Property(e => e.Contact).HasMaxLength(255);
    entity.Property(e => e.CreatedAt)
        .HasPrecision(0)
        .HasDefaultValueSql("(sysutcdatetime())");
    entity.Property(e => e.Email).HasMaxLength(320);
    entity.Property(e => e.FullName).HasMaxLength(200);
    entity.Property(e => e.GoogleSub).HasMaxLength(128);
    entity.Property(e => e.IsContactPublic).HasDefaultValue(true);
    entity.Property(e => e.RowVersion)
        .IsRowVersion()
        .IsConcurrencyToken();
    entity.Property(e => e.Status)
        .HasMaxLength(20)
        .HasDefaultValue("PENDING");
    entity.Property(e => e.TimeZoneId).HasMaxLength(64);
    entity.Property(e => e.TimeZoneUpdatedAt).HasPrecision(0);

    entity.HasOne(d => d.AvatarMedia).WithMany(p => p.Users)
        .HasForeignKey(d => d.AvatarMediaId)
        .HasConstraintName("FK_Users_AvatarMedia");
});

        modelBuilder.Entity<UserSystemRole>(entity =>
        {
            entity.ToTable("UserSystemRoles", "auth");

            entity.HasIndex(e => new { e.UserId, e.RoleId }, "UQ_UserSystemRoles_UserRole").IsUnique();

            entity.Property(e => e.UserSystemRoleId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.GrantedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);

            entity.HasOne(d => d.GrantedByUser).WithMany(p => p.UserSystemRoleGrantedByUsers)
                .HasForeignKey(d => d.GrantedByUserId)
                .HasConstraintName("FK_UserSystemRoles_GrantedByUser");

            entity.HasOne(d => d.Role).WithMany(p => p.UserSystemRoles)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserSystemRoles_Role");

            entity.HasOne(d => d.User).WithMany(p => p.UserSystemRoleUsers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserSystemRoles_User");
        });

        modelBuilder.Entity<VwSubmissionRanking>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_SubmissionRanking", "competition");

            entity.Property(e => e.CalculatedFinalScore).HasColumnType("decimal(9, 2)");
            entity.Property(e => e.CalculatedLikeNormalizedScore).HasColumnType("decimal(9, 2)");
            entity.Property(e => e.CompetitionCode)
                .HasMaxLength(40)
                .IsUnicode(false);
            entity.Property(e => e.LatestSubmittedAt).HasPrecision(0);
            entity.Property(e => e.OwnerDisplayName).HasMaxLength(320);
            entity.Property(e => e.OwnerTypeCode)
                .HasMaxLength(16)
                .IsUnicode(false);
            entity.Property(e => e.StoredFinalScore).HasColumnType("decimal(9, 2)");
            entity.Property(e => e.StoredLikeNormalizedScore).HasColumnType("decimal(9, 2)");
            entity.Property(e => e.StoredOrganizerNormalizedScore).HasColumnType("decimal(9, 2)");
        });

        modelBuilder.Entity<UserAccessAudit>(entity =>
        {
            entity.ToTable("UserAccessAudits", "auth");

            entity.Property(e => e.UserAccessAuditId).HasDefaultValueSql("(newsequentialid())");
            entity.Property(e => e.Action)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.ActionAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.User).WithMany(p => p.UserAccessAuditUsers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserAccessAudits_User");

            entity.HasOne(d => d.ActionByUser).WithMany(p => p.UserAccessAuditActionByUsers)
                .HasForeignKey(d => d.ActionByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserAccessAudits_ActionByUser");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
