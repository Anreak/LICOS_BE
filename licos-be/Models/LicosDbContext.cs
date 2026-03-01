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

    public virtual DbSet<CompetitionMedium> CompetitionMedia { get; set; }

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

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
            optionsBuilder.UseSqlServer("Server=PA-GBU;uid=sa;pwd=123;database=LICOS_DB;Encrypt=False;TrustServerCertificate=True;");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AiContent>(entity =>
        {
            entity.HasKey(e => e.ContentId).HasName("PK__AiConten__2907A87E05473B98");

            entity.ToTable("AiContent");

            entity.Property(e => e.ContentId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("ContentID");
            entity.Property(e => e.CompetitionId).HasColumnName("CompetitionID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Type).HasMaxLength(20);

            entity.HasOne(d => d.Competition).WithMany(p => p.AiContents)
                .HasForeignKey(d => d.CompetitionId)
                .HasConstraintName("FK__AiContent__Compe__5CD6CB2B");
        });

        modelBuilder.Entity<CertTemplateField>(entity =>
        {
            entity.HasKey(e => e.FieldId).HasName("PK__CertTemp__C8B6FF277B7F0AEB");

            entity.ToTable("CertTemplateField");

            entity.Property(e => e.FieldId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("FieldID");
            entity.Property(e => e.FieldName).HasMaxLength(50);
            entity.Property(e => e.Style).HasMaxLength(200);
            entity.Property(e => e.TemplateId).HasColumnName("TemplateID");

            entity.HasOne(d => d.Template).WithMany(p => p.CertTemplateFields)
                .HasForeignKey(d => d.TemplateId)
                .HasConstraintName("FK__CertTempl__Templ__160F4887");
        });

        modelBuilder.Entity<CertificateTemplate>(entity =>
        {
            entity.HasKey(e => e.TemplateId).HasName("PK__Certific__F87ADD07D9E49A8B");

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
                .HasConstraintName("FK__Certifica__Compe__114A936A");
        });

        modelBuilder.Entity<Competition>(entity =>
        {
            entity.HasKey(e => e.CompetitionId).HasName("PK__Competit__8F32F4F35CBFCC16");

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
                .HasConstraintName("FK__Competiti__Organ__4F7CD00D");
        });

        modelBuilder.Entity<CompetitionMedium>(entity =>
        {
            entity.HasKey(e => e.MediaId).HasName("PK__Competit__B2C2B5AF6661C6DD");

            entity.Property(e => e.MediaId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("MediaID");
            entity.Property(e => e.CompetitionId).HasColumnName("CompetitionID");
            entity.Property(e => e.Type).HasMaxLength(20);
            entity.Property(e => e.UploadedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Url)
                .HasMaxLength(500)
                .HasColumnName("URL");

            entity.HasOne(d => d.Competition).WithMany(p => p.CompetitionMedia)
                .HasForeignKey(d => d.CompetitionId)
                .HasConstraintName("FK__Competiti__Compe__5812160E");
        });

        modelBuilder.Entity<CompetitionRound>(entity =>
        {
            entity.HasKey(e => e.RoundId).HasName("PK__Competit__94D84E1A58B66C40");

            entity.ToTable("CompetitionRound");

            entity.Property(e => e.RoundId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("RoundID");
            entity.Property(e => e.CompetitionId).HasColumnName("CompetitionID");
            entity.Property(e => e.SubmissionType).HasMaxLength(20);
            entity.Property(e => e.Title).HasMaxLength(100);

            entity.HasOne(d => d.Competition).WithMany(p => p.CompetitionRounds)
                .HasForeignKey(d => d.CompetitionId)
                .HasConstraintName("FK__Competiti__Compe__74AE54BC");
        });

        modelBuilder.Entity<CompetitionStaff>(entity =>
        {
            entity.HasKey(e => new { e.CompetitionId, e.UserId }).HasName("PK__Competit__5E4A78396A2E6514");

            entity.ToTable("CompetitionStaff");

            entity.Property(e => e.CompetitionId).HasColumnName("CompetitionID");
            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.StaffRoleId).HasColumnName("StaffRoleID");

            entity.HasOne(d => d.Competition).WithMany(p => p.CompetitionStaffs)
                .HasForeignKey(d => d.CompetitionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Competiti__Compe__628FA481");

            entity.HasOne(d => d.StaffRole).WithMany(p => p.CompetitionStaffs)
                .HasForeignKey(d => d.StaffRoleId)
                .HasConstraintName("FK__Competiti__Staff__6477ECF3");

            entity.HasOne(d => d.User).WithMany(p => p.CompetitionStaffs)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Competiti__UserI__6383C8BA");
        });

        modelBuilder.Entity<CompetitionStaffRole>(entity =>
        {
            entity.HasKey(e => e.StaffRoleId).HasName("PK__Competit__10792D71A30E1C78");

            entity.ToTable("CompetitionStaffRole");

            entity.Property(e => e.StaffRoleId).HasColumnName("StaffRoleID");
            entity.Property(e => e.RoleName).HasMaxLength(50);
        });

        modelBuilder.Entity<DisputeMessage>(entity =>
        {
            entity.HasKey(e => e.MessageId).HasName("PK__DisputeM__C87C037C389F69B0");

            entity.ToTable("DisputeMessage");

            entity.Property(e => e.MessageId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("MessageID");
            entity.Property(e => e.SenderId).HasColumnName("SenderID");
            entity.Property(e => e.SentAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.ThreadId).HasColumnName("ThreadID");

            entity.HasOne(d => d.Sender).WithMany(p => p.DisputeMessages)
                .HasForeignKey(d => d.SenderId)
                .HasConstraintName("FK__DisputeMe__Sende__2645B050");

            entity.HasOne(d => d.Thread).WithMany(p => p.DisputeMessages)
                .HasForeignKey(d => d.ThreadId)
                .HasConstraintName("FK__DisputeMe__Threa__25518C17");
        });

        modelBuilder.Entity<DisputeThread>(entity =>
        {
            entity.HasKey(e => e.ThreadId).HasName("PK__DisputeT__688356E4CC9482D0");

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
                .HasConstraintName("FK__DisputeTh__Compe__1F98B2C1");
        });

        modelBuilder.Entity<IssuedCertificate>(entity =>
        {
            entity.HasKey(e => e.CertId).HasName("PK__IssuedCe__E5BD38E5BD76D99D");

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
                .HasConstraintName("FK__IssuedCer__Claim__19DFD96B");

            entity.HasOne(d => d.User).WithMany(p => p.IssuedCertificates)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__IssuedCer__UserI__1AD3FDA4");
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.NotificationId).HasName("PK__Notifica__20CF2E326CB63BAC");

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
                .HasConstraintName("FK__Notificat__Recei__49C3F6B7");
        });

        modelBuilder.Entity<Prize>(entity =>
        {
            entity.HasKey(e => e.PrizeId).HasName("PK__Prize__5C36F4BB90B38DD6");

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
                .HasConstraintName("FK__Prize__Competiti__06CD04F7");
        });

        modelBuilder.Entity<ResultReport>(entity =>
        {
            entity.HasKey(e => e.ReportId).HasName("PK__ResultRe__D5BD48E52BC97A05");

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
                .HasConstraintName("FK__ResultRep__Repor__00200768");

            entity.HasOne(d => d.Resolver).WithMany(p => p.ResultReportResolvers)
                .HasForeignKey(d => d.ResolverId)
                .HasConstraintName("FK__ResultRep__Resol__02084FDA");

            entity.HasOne(d => d.Result).WithMany(p => p.ResultReports)
                .HasForeignKey(d => d.ResultId)
                .HasConstraintName("FK__ResultRep__Resul__7F2BE32F");
        });

        modelBuilder.Entity<RewardClaim>(entity =>
        {
            entity.HasKey(e => e.ClaimId).HasName("PK__RewardCl__EF2E13BB4D7BAF82");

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
                .HasConstraintName("FK__RewardCla__Prize__0A9D95DB");

            entity.HasOne(d => d.Result).WithMany(p => p.RewardClaims)
                .HasForeignKey(d => d.ResultId)
                .HasConstraintName("FK__RewardCla__Resul__0C85DE4D");

            entity.HasOne(d => d.Team).WithMany(p => p.RewardClaims)
                .HasForeignKey(d => d.TeamId)
                .HasConstraintName("FK__RewardCla__TeamI__0B91BA14");
        });

        modelBuilder.Entity<RoundResult>(entity =>
        {
            entity.HasKey(e => e.ResultId).HasName("PK__RoundRes__9769022838C4147B");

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
                .HasConstraintName("FK__RoundResu__Grade__7B5B524B");

            entity.HasOne(d => d.Round).WithMany(p => p.RoundResults)
                .HasForeignKey(d => d.RoundId)
                .HasConstraintName("FK__RoundResu__Round__787EE5A0");

            entity.HasOne(d => d.Team).WithMany(p => p.RoundResults)
                .HasForeignKey(d => d.TeamId)
                .HasConstraintName("FK__RoundResu__TeamI__797309D9");
        });

        modelBuilder.Entity<SystemConfig>(entity =>
        {
            entity.HasKey(e => e.ConfigKey).HasName("PK__SystemCo__4A306785F15DA54F");

            entity.ToTable("SystemConfig");

            entity.Property(e => e.ConfigKey).HasMaxLength(50);
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.UpdatedByNavigation).WithMany(p => p.SystemConfigs)
                .HasForeignKey(d => d.UpdatedBy)
                .HasConstraintName("FK__SystemCon__Updat__44FF419A");
        });

        modelBuilder.Entity<SystemRole>(entity =>
        {
            entity.HasKey(e => e.RoleId).HasName("PK__SystemRo__8AFACE3A99838CAA");

            entity.ToTable("SystemRole");

            entity.HasIndex(e => e.RoleName, "UQ__SystemRo__8A2B6160C9C4089C").IsUnique();

            entity.Property(e => e.RoleId).HasColumnName("RoleID");
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.RoleName).HasMaxLength(50);
        });

        modelBuilder.Entity<Team>(entity =>
        {
            entity.HasKey(e => e.TeamId).HasName("PK__Team__123AE7B96C524079");

            entity.ToTable("Team");

            entity.Property(e => e.TeamId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("TeamID");
            entity.Property(e => e.CompetitionId).HasColumnName("CompetitionID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.JoinCode).HasMaxLength(20);
            entity.Property(e => e.Status)
                .HasColumnType("tinyint")
                .HasDefaultValue((byte)0);
            entity.Property(e => e.TeamName).HasMaxLength(100);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();

            entity.HasOne(d => d.Competition).WithMany(p => p.Teams)
                .HasForeignKey(d => d.CompetitionId)
                .HasConstraintName("FK__Team__Competitio__68487DD7");
        });

        modelBuilder.Entity<TeamMember>(entity =>
        {
            entity.HasKey(e => new { e.TeamId, e.UserId }).HasName("PK__TeamMemb__C3426B73447FB78C");

            entity.ToTable("TeamMember");

            entity.Property(e => e.TeamId).HasColumnName("TeamID");
            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.IsLeader).HasDefaultValue(false);
            entity.Property(e => e.JoinedAt);


            entity.HasOne(d => d.Team).WithMany(p => p.TeamMembers)
                .HasForeignKey(d => d.TeamId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__TeamMembe__TeamI__6D0D32F4");

            entity.HasOne(d => d.User).WithMany(p => p.TeamMembers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__TeamMembe__UserI__6E01572D");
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
            entity.HasKey(e => e.UserId).HasName("PK__User__1788CCAC65ACC860");

            entity.ToTable("User");

            entity.HasIndex(e => e.Email, "UQ__User__A9D10534457EE555").IsUnique();

            entity.Property(e => e.UserId)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("UserID");
            entity.Property(e => e.AvatarUrl)
                .HasMaxLength(500)
                .HasColumnName("AvatarURL");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.FullName).HasMaxLength(100);
            entity.Property(e => e.PhoneNumber).HasMaxLength(20);
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Active");
        });

        modelBuilder.Entity<UserSystemRole>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.RoleId }).HasName("PK__UserSyst__AF27604F130E0BFC");

            entity.ToTable("UserSystemRole");

            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.RoleId).HasColumnName("RoleID");
            entity.Property(e => e.AssignedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Role).WithMany(p => p.UserSystemRoles)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__UserSyste__RoleI__4222D4EF");

            entity.HasOne(d => d.User).WithMany(p => p.UserSystemRoles)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__UserSyste__UserI__412EB0B6");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
