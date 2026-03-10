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

    public virtual DbSet<AiContent> AiContents { get; set; }

    public virtual DbSet<CertTemplateField> CertTemplateFields { get; set; }

    public virtual DbSet<CertificateTemplate> CertificateTemplates { get; set; }

    public virtual DbSet<Competition> Competitions { get; set; }

    public virtual DbSet<CompetitionMedia> CompetitionMedia { get; set; }

    public virtual DbSet<CompetitionRound> CompetitionRounds { get; set; }

    public virtual DbSet<CompetitionStaff> CompetitionStaffs { get; set; }

    public virtual DbSet<CompetitionStaffRole> CompetitionStaffRoles { get; set; }

    public virtual DbSet<DisputeMessage> DisputeMessages { get; set; }

    public virtual DbSet<DisputeThread> DisputeThreads { get; set; }

    public virtual DbSet<IssuedCertificate> IssuedCertificates { get; set; }

    public virtual DbSet<Notification> Notifications { get; set; }

    public virtual DbSet<Prize> Prizes { get; set; }

    public virtual DbSet<ResultReport> ResultReports { get; set; }

    public virtual DbSet<RewardClaim> RewardClaims { get; set; }

    public virtual DbSet<RoundResult> RoundResults { get; set; }

    public virtual DbSet<SystemConfig> SystemConfigs { get; set; }

    public virtual DbSet<SystemRole> SystemRoles { get; set; }

    public virtual DbSet<Team> Teams { get; set; }

    public virtual DbSet<TeamMember> TeamMembers { get; set; }

    public virtual DbSet<TeamInvite> TeamInvites { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserSystemRole> UserSystemRoles { get; set; }


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AiContent>(entity =>
        {
            entity.HasKey(e => e.ContentId).HasName("PK__AiConten__2907A87EF7C4F82A");

            entity.ToTable("AiContent");

            entity.Property(e => e.ContentId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("ContentID");
            entity.Property(e => e.CompetitionId).HasColumnName("CompetitionID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Type).HasMaxLength(20);

            entity.HasOne(d => d.Competition).WithMany(p => p.AiContents)
                .HasForeignKey(d => d.CompetitionId)
                .HasConstraintName("FK__AiContent__Compe__778AC167");
        });

        modelBuilder.Entity<CertTemplateField>(entity =>
        {
            entity.HasKey(e => e.FieldId).HasName("PK__CertTemp__C8B6FF275353C2E7");

            entity.ToTable("CertTemplateField");

            entity.Property(e => e.FieldId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("FieldID");
            entity.Property(e => e.FieldName).HasMaxLength(50);
            entity.Property(e => e.Style).HasMaxLength(200);
            entity.Property(e => e.TemplateId).HasColumnName("TemplateID");

            entity.HasOne(d => d.Template).WithMany(p => p.CertTemplateFields)
                .HasForeignKey(d => d.TemplateId)
                .HasConstraintName("FK__CertTempl__Templ__797309D9");
        });

        modelBuilder.Entity<CertificateTemplate>(entity =>
        {
            entity.HasKey(e => e.TemplateId).HasName("PK__Certific__F87ADD07322EDF7D");

            entity.ToTable("CertificateTemplate");

            entity.Property(e => e.TemplateId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("TemplateID");
            entity.Property(e => e.BackgroundUrl)
                .HasMaxLength(500)
                .HasColumnName("BackgroundURL");
            entity.Property(e => e.CompetitionId).HasColumnName("CompetitionID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Competition).WithMany(p => p.CertificateTemplates)
                .HasForeignKey(d => d.CompetitionId)
                .HasConstraintName("FK__Certifica__Compe__787EE5A0");
        });

        modelBuilder.Entity<Competition>(entity =>
        {
            entity.HasKey(e => e.CompetitionId).HasName("PK__Competit__8F32F4F360A42A78");

            entity.ToTable("Competition");

            entity.Property(e => e.CompetitionId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("CompetitionID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.IsTeamOnly).HasDefaultValue(false);
            entity.Property(e => e.MaxTeamSize).HasDefaultValue(1);
            entity.Property(e => e.MinTeamSize).HasDefaultValue(1);
            entity.Property(e => e.OrganizerId).HasColumnName("OrganizerID");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Draft");
            entity.Property(e => e.Title).HasMaxLength(200);

            entity.HasOne(d => d.Organizer).WithMany(p => p.Competitions)
                .HasForeignKey(d => d.OrganizerId)
                .HasConstraintName("FK__Competiti__Organ__7A672E12");
        });

        modelBuilder.Entity<CompetitionMedia>(entity =>
        {
            entity.HasKey(e => e.MediaId).HasName("PK__Competit__B2C2B5AFE5028E2E");

            entity.Property(e => e.MediaId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("MediaID");
            entity.Property(e => e.CompetitionId).HasColumnName("CompetitionID");
            entity.Property(e => e.Type).HasMaxLength(20);
            entity.Property(e => e.CloudinaryPublicId).HasMaxLength(200);
            entity.Property(e => e.UploadedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Url)
                .HasMaxLength(500)
                .HasColumnName("URL");

            entity.HasOne(d => d.Competition).WithMany(p => p.CompetitionMedia)
                .HasForeignKey(d => d.CompetitionId)
                .HasConstraintName("FK__Competiti__Compe__7B5B524B");
        });

        modelBuilder.Entity<CompetitionRound>(entity =>
        {
            entity.HasKey(e => e.RoundId).HasName("PK__Competit__94D84E1A93580227");

            entity.ToTable("CompetitionRound");

            entity.Property(e => e.RoundId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("RoundID");
            entity.Property(e => e.CompetitionId).HasColumnName("CompetitionID");
            entity.Property(e => e.SubmissionType).HasMaxLength(20);
            entity.Property(e => e.Title).HasMaxLength(100);

            entity.HasOne(d => d.Competition).WithMany(p => p.CompetitionRounds)
                .HasForeignKey(d => d.CompetitionId)
                .HasConstraintName("FK__Competiti__Compe__7C4F7684");
        });

        modelBuilder.Entity<CompetitionStaff>(entity =>
        {
            entity.HasKey(e => new { e.CompetitionId, e.UserId }).HasName("PK__Competit__5E4A7839306A390D");

            entity.ToTable("CompetitionStaff");

            entity.Property(e => e.CompetitionId).HasColumnName("CompetitionID");
            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.StaffRoleId).HasColumnName("StaffRoleID");

            entity.HasOne(d => d.Competition).WithMany(p => p.CompetitionStaffs)
                .HasForeignKey(d => d.CompetitionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Competiti__Compe__7D439ABD");

            entity.HasOne(d => d.StaffRole).WithMany(p => p.CompetitionStaffs)
                .HasForeignKey(d => d.StaffRoleId)
                .HasConstraintName("FK__Competiti__Staff__7E37BEF6");

            entity.HasOne(d => d.User).WithMany(p => p.CompetitionStaffs)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Competiti__UserI__7F2BE32F");
        });

        modelBuilder.Entity<CompetitionStaffRole>(entity =>
        {
            entity.HasKey(e => e.StaffRoleId).HasName("PK__Competit__10792D71AAB32D3A");

            entity.ToTable("CompetitionStaffRole");

            entity.Property(e => e.StaffRoleId).HasColumnName("StaffRoleID");
            entity.Property(e => e.RoleName).HasMaxLength(50);
        });

        modelBuilder.Entity<DisputeMessage>(entity =>
        {
            entity.HasKey(e => e.MessageId).HasName("PK__DisputeM__C87C037C174BC212");

            entity.ToTable("DisputeMessage");

            entity.Property(e => e.MessageId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("MessageID");
            entity.Property(e => e.SenderId).HasColumnName("SenderID");
            entity.Property(e => e.SentAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.ThreadId).HasColumnName("ThreadID");

            entity.HasOne(d => d.Sender).WithMany(p => p.DisputeMessages)
                .HasForeignKey(d => d.SenderId)
                .HasConstraintName("FK__DisputeMe__Sende__00200768");

            entity.HasOne(d => d.Thread).WithMany(p => p.DisputeMessages)
                .HasForeignKey(d => d.ThreadId)
                .HasConstraintName("FK__DisputeMe__Threa__01142BA1");
        });

        modelBuilder.Entity<DisputeThread>(entity =>
        {
            entity.HasKey(e => e.ThreadId).HasName("PK__DisputeT__688356E471962FB0");

            entity.ToTable("DisputeThread");

            entity.Property(e => e.ThreadId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("ThreadID");
            entity.Property(e => e.CompetitionId).HasColumnName("CompetitionID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Open");

            entity.HasOne(d => d.Competition).WithMany(p => p.DisputeThreads)
                .HasForeignKey(d => d.CompetitionId)
                .HasConstraintName("FK__DisputeTh__Compe__02084FDA");
        });

        modelBuilder.Entity<IssuedCertificate>(entity =>
        {
            entity.HasKey(e => e.CertId).HasName("PK__IssuedCe__E5BD38E52D287253");

            entity.ToTable("IssuedCertificate");

            entity.Property(e => e.CertId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("CertID");
            entity.Property(e => e.CertUrl)
                .HasMaxLength(500)
                .HasColumnName("CertURL");
            entity.Property(e => e.ClaimId).HasColumnName("ClaimID");
            entity.Property(e => e.IssuedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.Claim).WithMany(p => p.IssuedCertificates)
                .HasForeignKey(d => d.ClaimId)
                .HasConstraintName("FK__IssuedCer__Claim__02FC7413");

            entity.HasOne(d => d.User).WithMany(p => p.IssuedCertificates)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__IssuedCer__UserI__03F0984C");
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.NotificationId).HasName("PK__Notifica__20CF2E3266747AC4");

            entity.ToTable("Notification");

            entity.Property(e => e.NotificationId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("NotificationID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.IsRead).HasDefaultValue(false);
            entity.Property(e => e.ReceiverId).HasColumnName("ReceiverID");
            entity.Property(e => e.Title).HasMaxLength(200);
            entity.Property(e => e.Type).HasMaxLength(50);

            entity.HasOne(d => d.Receiver).WithMany(p => p.Notifications)
                .HasForeignKey(d => d.ReceiverId)
                .HasConstraintName("FK__Notificat__Recei__04E4BC85");
        });

        modelBuilder.Entity<Prize>(entity =>
        {
            entity.HasKey(e => e.PrizeId).HasName("PK__Prize__5C36F4BB02E753AA");

            entity.ToTable("Prize");

            entity.Property(e => e.PrizeId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("PrizeID");
            entity.Property(e => e.CompetitionId).HasColumnName("CompetitionID");
            entity.Property(e => e.ConditionType).HasMaxLength(20);
            entity.Property(e => e.ConditionValue).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.Type).HasMaxLength(20);
            entity.Property(e => e.Value).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Competition).WithMany(p => p.Prizes)
                .HasForeignKey(d => d.CompetitionId)
                .HasConstraintName("FK__Prize__Competiti__05D8E0BE");
        });

        modelBuilder.Entity<ResultReport>(entity =>
        {
            entity.HasKey(e => e.ReportId).HasName("PK__ResultRe__D5BD48E5EE8E7B44");

            entity.ToTable("ResultReport");

            entity.Property(e => e.ReportId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("ReportID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.EvidenceUrl)
                .HasMaxLength(500)
                .HasColumnName("EvidenceURL");
            entity.Property(e => e.ReporterId).HasColumnName("ReporterID");
            entity.Property(e => e.ResolverId).HasColumnName("ResolverID");
            entity.Property(e => e.ResultId).HasColumnName("ResultID");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Pending");

            entity.HasOne(d => d.Reporter).WithMany(p => p.ResultReportReporters)
                .HasForeignKey(d => d.ReporterId)
                .HasConstraintName("FK__ResultRep__Repor__06CD04F7");

            entity.HasOne(d => d.Resolver).WithMany(p => p.ResultReportResolvers)
                .HasForeignKey(d => d.ResolverId)
                .HasConstraintName("FK__ResultRep__Resol__07C12930");

            entity.HasOne(d => d.Result).WithMany(p => p.ResultReports)
                .HasForeignKey(d => d.ResultId)
                .HasConstraintName("FK__ResultRep__Resul__08B54D69");
        });

        modelBuilder.Entity<RewardClaim>(entity =>
        {
            entity.HasKey(e => e.ClaimId).HasName("PK__RewardCl__EF2E13BBE1FBB329");

            entity.ToTable("RewardClaim");

            entity.Property(e => e.ClaimId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("ClaimID");
            entity.Property(e => e.AwardedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.PrizeId).HasColumnName("PrizeID");
            entity.Property(e => e.ResultId).HasColumnName("ResultID");
            entity.Property(e => e.TeamId).HasColumnName("TeamID");

            entity.HasOne(d => d.Prize).WithMany(p => p.RewardClaims)
                .HasForeignKey(d => d.PrizeId)
                .HasConstraintName("FK__RewardCla__Prize__09A971A2");

            entity.HasOne(d => d.Result).WithMany(p => p.RewardClaims)
                .HasForeignKey(d => d.ResultId)
                .HasConstraintName("FK__RewardCla__Resul__0A9D95DB");

            entity.HasOne(d => d.Team).WithMany(p => p.RewardClaims)
                .HasForeignKey(d => d.TeamId)
                .HasConstraintName("FK__RewardCla__TeamI__0B91BA14");
        });

        modelBuilder.Entity<RoundResult>(entity =>
        {
            entity.HasKey(e => e.ResultId).HasName("PK__RoundRes__97690228A2905B04");

            entity.ToTable("RoundResult");

            entity.Property(e => e.ResultId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("ResultID");
            entity.Property(e => e.IsQualified).HasDefaultValue(false);
            entity.Property(e => e.RoundId).HasColumnName("RoundID");
            entity.Property(e => e.Score).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.SubmissionUrl)
                .HasMaxLength(500)
                .HasColumnName("SubmissionURL");
            entity.Property(e => e.TeamId).HasColumnName("TeamID");

            entity.HasOne(d => d.GradedByNavigation).WithMany(p => p.RoundResults)
                .HasForeignKey(d => d.GradedBy)
                .HasConstraintName("FK__RoundResu__Grade__0C85DE4D");

            entity.HasOne(d => d.Round).WithMany(p => p.RoundResults)
                .HasForeignKey(d => d.RoundId)
                .HasConstraintName("FK__RoundResu__Round__0D7A0286");

            entity.HasOne(d => d.Team).WithMany(p => p.RoundResults)
                .HasForeignKey(d => d.TeamId)
                .HasConstraintName("FK__RoundResu__TeamI__0E6E26BF");
        });

        modelBuilder.Entity<SystemConfig>(entity =>
        {
            entity.HasKey(e => e.ConfigKey).HasName("PK__SystemCo__4A3067858BA9AE02");

            entity.ToTable("SystemConfig");

            entity.Property(e => e.ConfigKey).HasMaxLength(50);
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.UpdatedByNavigation).WithMany(p => p.SystemConfigs)
                .HasForeignKey(d => d.UpdatedBy)
                .HasConstraintName("FK__SystemCon__Updat__0F624AF8");
        });

        modelBuilder.Entity<SystemRole>(entity =>
        {
            entity.HasKey(e => e.RoleId).HasName("PK__SystemRo__8AFACE3A8A2D12DB");

            entity.ToTable("SystemRole");

            entity.HasIndex(e => e.RoleName, "UQ__SystemRo__8A2B616060370E41").IsUnique();

            entity.Property(e => e.RoleId).HasColumnName("RoleID");
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.RoleName).HasMaxLength(50);
        });

        modelBuilder.Entity<Team>(entity =>
        {
            entity.HasKey(e => e.TeamId).HasName("PK__Team__123AE7B962C88A57");

            entity.ToTable("Team");

            entity.Property(e => e.TeamId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("TeamID");
            entity.Property(e => e.CompetitionId).HasColumnName("CompetitionID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.JoinCode).HasMaxLength(20);
            entity.Property(e => e.Status)
                .HasDefaultValue((byte)0);
            entity.Property(e => e.TeamName).HasMaxLength(100);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();

            entity.HasOne(d => d.Competition).WithMany(p => p.Teams)
                .HasForeignKey(d => d.CompetitionId)
                .HasConstraintName("FK__Team__Competitio__10566F31");
        });

        modelBuilder.Entity<TeamMember>(entity =>
        {
            entity.HasKey(e => new { e.TeamId, e.UserId }).HasName("PK__TeamMemb__C3426B73286DCB54");

            entity.ToTable("TeamMember");

            entity.Property(e => e.TeamId).HasColumnName("TeamID");
            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.IsLeader).HasDefaultValue(false);
            entity.Property(e => e.JoinedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.State).HasDefaultValue(false);

            entity.HasOne(d => d.Team).WithMany(p => p.TeamMembers)
                .HasForeignKey(d => d.TeamId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__TeamMembe__TeamI__114A936A");

            entity.HasOne(d => d.User).WithMany(p => p.TeamMembers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__TeamMembe__UserI__123EB7A3");
        });

        modelBuilder.Entity<TeamInvite>(entity =>
        {
            entity.HasKey(e => e.InviteId).HasName("PK_TeamInvite");

            entity.ToTable("TeamInvite");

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
            entity.HasKey(e => e.UserId).HasName("PK__User__1788CCACC61D0B36");

            entity.ToTable("User");

            entity.HasIndex(e => e.Email, "UQ__User__A9D10534394DA664").IsUnique();

            entity.HasIndex(e => e.Email, "UX_User_Email").IsUnique();

            entity.HasIndex(e => e.GoogleSub, "UX_User_GoogleSub")
                .IsUnique()
                .HasFilter("[GoogleSub] IS NOT NULL");

            entity.Property(e => e.UserId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("UserID");
            entity.Property(e => e.AvatarUrl)
                .HasMaxLength(500)
                .HasColumnName("AvatarURL");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.FullName).HasMaxLength(100);
            entity.Property(e => e.GoogleSub).HasMaxLength(128);
            entity.Property(e => e.PhoneNumber).HasMaxLength(20);
            entity.Property(e => e.Role)
                .HasMaxLength(30)
                .HasDefaultValue("Member");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Active");
        });

        modelBuilder.Entity<UserSystemRole>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.RoleId }).HasName("PK__UserSyst__AF27604FB67F12CF");

            entity.ToTable("UserSystemRole");

            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.RoleId).HasColumnName("RoleID");
            entity.Property(e => e.AssignedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Role).WithMany(p => p.UserSystemRoles)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__UserSyste__RoleI__1332DBDC");

            entity.HasOne(d => d.User).WithMany(p => p.UserSystemRoles)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__UserSyste__UserI__14270015");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
