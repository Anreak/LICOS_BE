using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace licos_be.Migrations
{
    /// <inheritdoc />
    public partial class AddCloudinaryPublicIdToMedia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CompetitionStaffRole",
                columns: table => new
                {
                    StaffRoleID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Competit__10792D71AAB32D3A", x => x.StaffRoleID);
                });

            migrationBuilder.CreateTable(
                name: "SystemRole",
                columns: table => new
                {
                    RoleID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__SystemRo__8AFACE3A8A2D12DB", x => x.RoleID);
                });

            migrationBuilder.CreateTable(
                name: "User",
                columns: table => new
                {
                    UserID = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newid())"),
                    Email = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AvatarURL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true, defaultValue: "Active"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())"),
                    GoogleSub = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    Role = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "Member")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__User__1788CCACC61D0B36", x => x.UserID);
                });

            migrationBuilder.CreateTable(
                name: "Competition",
                columns: table => new
                {
                    CompetitionID = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newid())"),
                    OrganizerID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true, defaultValue: "Draft"),
                    IsTeamOnly = table.Column<bool>(type: "bit", nullable: true, defaultValue: false),
                    MinTeamSize = table.Column<int>(type: "int", nullable: true, defaultValue: 1),
                    MaxTeamSize = table.Column<int>(type: "int", nullable: true, defaultValue: 1),
                    MaxTeams = table.Column<int>(type: "int", nullable: true),
                    RegistrationDeadline = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Competit__8F32F4F360A42A78", x => x.CompetitionID);
                    table.ForeignKey(
                        name: "FK__Competiti__Organ__7A672E12",
                        column: x => x.OrganizerID,
                        principalTable: "User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "Notification",
                columns: table => new
                {
                    NotificationID = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newid())"),
                    ReceiverID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Message = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsRead = table.Column<bool>(type: "bit", nullable: true, defaultValue: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Notifica__20CF2E3266747AC4", x => x.NotificationID);
                    table.ForeignKey(
                        name: "FK__Notificat__Recei__04E4BC85",
                        column: x => x.ReceiverID,
                        principalTable: "User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "SystemConfig",
                columns: table => new
                {
                    ConfigKey = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ConfigValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__SystemCo__4A3067858BA9AE02", x => x.ConfigKey);
                    table.ForeignKey(
                        name: "FK__SystemCon__Updat__0F624AF8",
                        column: x => x.UpdatedBy,
                        principalTable: "User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "UserSystemRole",
                columns: table => new
                {
                    UserID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleID = table.Column<int>(type: "int", nullable: false),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__UserSyst__AF27604FB67F12CF", x => new { x.UserID, x.RoleID });
                    table.ForeignKey(
                        name: "FK__UserSyste__RoleI__1332DBDC",
                        column: x => x.RoleID,
                        principalTable: "SystemRole",
                        principalColumn: "RoleID");
                    table.ForeignKey(
                        name: "FK__UserSyste__UserI__14270015",
                        column: x => x.UserID,
                        principalTable: "User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "AiContent",
                columns: table => new
                {
                    ContentID = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newid())"),
                    CompetitionID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PromptUsed = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GeneratedOutput = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__AiConten__2907A87EF7C4F82A", x => x.ContentID);
                    table.ForeignKey(
                        name: "FK__AiContent__Compe__778AC167",
                        column: x => x.CompetitionID,
                        principalTable: "Competition",
                        principalColumn: "CompetitionID");
                });

            migrationBuilder.CreateTable(
                name: "CertificateTemplate",
                columns: table => new
                {
                    TemplateID = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newid())"),
                    CompetitionID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BackgroundURL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Certific__F87ADD07322EDF7D", x => x.TemplateID);
                    table.ForeignKey(
                        name: "FK__Certifica__Compe__787EE5A0",
                        column: x => x.CompetitionID,
                        principalTable: "Competition",
                        principalColumn: "CompetitionID");
                });

            migrationBuilder.CreateTable(
                name: "CompetitionMedia",
                columns: table => new
                {
                    MediaID = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newid())"),
                    CompetitionID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CloudinaryPublicId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Competit__B2C2B5AFE5028E2E", x => x.MediaID);
                    table.ForeignKey(
                        name: "FK__Competiti__Compe__7B5B524B",
                        column: x => x.CompetitionID,
                        principalTable: "Competition",
                        principalColumn: "CompetitionID");
                });

            migrationBuilder.CreateTable(
                name: "CompetitionRound",
                columns: table => new
                {
                    RoundID = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newid())"),
                    CompetitionID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    OrderIndex = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SubmissionType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    FileConfig = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StartTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Competit__94D84E1A93580227", x => x.RoundID);
                    table.ForeignKey(
                        name: "FK__Competiti__Compe__7C4F7684",
                        column: x => x.CompetitionID,
                        principalTable: "Competition",
                        principalColumn: "CompetitionID");
                });

            migrationBuilder.CreateTable(
                name: "CompetitionStaff",
                columns: table => new
                {
                    CompetitionID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StaffRoleID = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Competit__5E4A7839306A390D", x => new { x.CompetitionID, x.UserID });
                    table.ForeignKey(
                        name: "FK__Competiti__Compe__7D439ABD",
                        column: x => x.CompetitionID,
                        principalTable: "Competition",
                        principalColumn: "CompetitionID");
                    table.ForeignKey(
                        name: "FK__Competiti__Staff__7E37BEF6",
                        column: x => x.StaffRoleID,
                        principalTable: "CompetitionStaffRole",
                        principalColumn: "StaffRoleID");
                    table.ForeignKey(
                        name: "FK__Competiti__UserI__7F2BE32F",
                        column: x => x.UserID,
                        principalTable: "User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "DisputeThread",
                columns: table => new
                {
                    ThreadID = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newid())"),
                    CompetitionID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true, defaultValue: "Open"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__DisputeT__688356E471962FB0", x => x.ThreadID);
                    table.ForeignKey(
                        name: "FK__DisputeTh__Compe__02084FDA",
                        column: x => x.CompetitionID,
                        principalTable: "Competition",
                        principalColumn: "CompetitionID");
                });

            migrationBuilder.CreateTable(
                name: "Prize",
                columns: table => new
                {
                    PrizeID = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newid())"),
                    CompetitionID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Value = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Quantity = table.Column<int>(type: "int", nullable: true),
                    ConditionType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ConditionValue = table.Column<decimal>(type: "decimal(5,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Prize__5C36F4BB02E753AA", x => x.PrizeID);
                    table.ForeignKey(
                        name: "FK__Prize__Competiti__05D8E0BE",
                        column: x => x.CompetitionID,
                        principalTable: "Competition",
                        principalColumn: "CompetitionID");
                });

            migrationBuilder.CreateTable(
                name: "Team",
                columns: table => new
                {
                    TeamID = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newid())"),
                    CompetitionID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TeamName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    JoinCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: true, defaultValue: (byte)0),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())"),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Team__123AE7B962C88A57", x => x.TeamID);
                    table.ForeignKey(
                        name: "FK__Team__Competitio__10566F31",
                        column: x => x.CompetitionID,
                        principalTable: "Competition",
                        principalColumn: "CompetitionID");
                });

            migrationBuilder.CreateTable(
                name: "CertTemplateField",
                columns: table => new
                {
                    FieldID = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newid())"),
                    TemplateID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FieldName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    PosX = table.Column<int>(type: "int", nullable: true),
                    PosY = table.Column<int>(type: "int", nullable: true),
                    Style = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CertTemp__C8B6FF275353C2E7", x => x.FieldID);
                    table.ForeignKey(
                        name: "FK__CertTempl__Templ__797309D9",
                        column: x => x.TemplateID,
                        principalTable: "CertificateTemplate",
                        principalColumn: "TemplateID");
                });

            migrationBuilder.CreateTable(
                name: "DisputeMessage",
                columns: table => new
                {
                    MessageID = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newid())"),
                    ThreadID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SenderID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__DisputeM__C87C037C174BC212", x => x.MessageID);
                    table.ForeignKey(
                        name: "FK__DisputeMe__Sende__00200768",
                        column: x => x.SenderID,
                        principalTable: "User",
                        principalColumn: "UserID");
                    table.ForeignKey(
                        name: "FK__DisputeMe__Threa__01142BA1",
                        column: x => x.ThreadID,
                        principalTable: "DisputeThread",
                        principalColumn: "ThreadID");
                });

            migrationBuilder.CreateTable(
                name: "RoundResult",
                columns: table => new
                {
                    ResultID = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newid())"),
                    RoundID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TeamID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SubmissionURL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Score = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    Feedback = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RankInRound = table.Column<int>(type: "int", nullable: true),
                    IsQualified = table.Column<bool>(type: "bit", nullable: true, defaultValue: false),
                    GradedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    GradedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__RoundRes__97690228A2905B04", x => x.ResultID);
                    table.ForeignKey(
                        name: "FK__RoundResu__Grade__0C85DE4D",
                        column: x => x.GradedBy,
                        principalTable: "User",
                        principalColumn: "UserID");
                    table.ForeignKey(
                        name: "FK__RoundResu__Round__0D7A0286",
                        column: x => x.RoundID,
                        principalTable: "CompetitionRound",
                        principalColumn: "RoundID");
                    table.ForeignKey(
                        name: "FK__RoundResu__TeamI__0E6E26BF",
                        column: x => x.TeamID,
                        principalTable: "Team",
                        principalColumn: "TeamID");
                });

            migrationBuilder.CreateTable(
                name: "TeamInvite",
                columns: table => new
                {
                    InviteID = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newid())"),
                    TeamID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReceiverID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    State = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)0),
                    InvitedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamInvite", x => x.InviteID);
                    table.ForeignKey(
                        name: "FK_TeamInvite_Team",
                        column: x => x.TeamID,
                        principalTable: "Team",
                        principalColumn: "TeamID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TeamInvite_User",
                        column: x => x.ReceiverID,
                        principalTable: "User",
                        principalColumn: "UserID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TeamMember",
                columns: table => new
                {
                    TeamID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsLeader = table.Column<bool>(type: "bit", nullable: true, defaultValue: false),
                    JoinedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())"),
                    State = table.Column<bool>(type: "bit", nullable: true, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__TeamMemb__C3426B73286DCB54", x => new { x.TeamID, x.UserID });
                    table.ForeignKey(
                        name: "FK__TeamMembe__TeamI__114A936A",
                        column: x => x.TeamID,
                        principalTable: "Team",
                        principalColumn: "TeamID");
                    table.ForeignKey(
                        name: "FK__TeamMembe__UserI__123EB7A3",
                        column: x => x.UserID,
                        principalTable: "User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateTable(
                name: "ResultReport",
                columns: table => new
                {
                    ReportID = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newid())"),
                    ResultID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReporterID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EvidenceURL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true, defaultValue: "Pending"),
                    ResolverID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Response = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ResultRe__D5BD48E5EE8E7B44", x => x.ReportID);
                    table.ForeignKey(
                        name: "FK__ResultRep__Repor__06CD04F7",
                        column: x => x.ReporterID,
                        principalTable: "User",
                        principalColumn: "UserID");
                    table.ForeignKey(
                        name: "FK__ResultRep__Resol__07C12930",
                        column: x => x.ResolverID,
                        principalTable: "User",
                        principalColumn: "UserID");
                    table.ForeignKey(
                        name: "FK__ResultRep__Resul__08B54D69",
                        column: x => x.ResultID,
                        principalTable: "RoundResult",
                        principalColumn: "ResultID");
                });

            migrationBuilder.CreateTable(
                name: "RewardClaim",
                columns: table => new
                {
                    ClaimID = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newid())"),
                    PrizeID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TeamID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ResultID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AwardedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__RewardCl__EF2E13BBE1FBB329", x => x.ClaimID);
                    table.ForeignKey(
                        name: "FK__RewardCla__Prize__09A971A2",
                        column: x => x.PrizeID,
                        principalTable: "Prize",
                        principalColumn: "PrizeID");
                    table.ForeignKey(
                        name: "FK__RewardCla__Resul__0A9D95DB",
                        column: x => x.ResultID,
                        principalTable: "RoundResult",
                        principalColumn: "ResultID");
                    table.ForeignKey(
                        name: "FK__RewardCla__TeamI__0B91BA14",
                        column: x => x.TeamID,
                        principalTable: "Team",
                        principalColumn: "TeamID");
                });

            migrationBuilder.CreateTable(
                name: "IssuedCertificate",
                columns: table => new
                {
                    CertID = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newid())"),
                    ClaimID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UserID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CertURL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IssuedAt = table.Column<DateTime>(type: "datetime2", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__IssuedCe__E5BD38E52D287253", x => x.CertID);
                    table.ForeignKey(
                        name: "FK__IssuedCer__Claim__02FC7413",
                        column: x => x.ClaimID,
                        principalTable: "RewardClaim",
                        principalColumn: "ClaimID");
                    table.ForeignKey(
                        name: "FK__IssuedCer__UserI__03F0984C",
                        column: x => x.UserID,
                        principalTable: "User",
                        principalColumn: "UserID");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiContent_CompetitionID",
                table: "AiContent",
                column: "CompetitionID");

            migrationBuilder.CreateIndex(
                name: "IX_CertificateTemplate_CompetitionID",
                table: "CertificateTemplate",
                column: "CompetitionID");

            migrationBuilder.CreateIndex(
                name: "IX_CertTemplateField_TemplateID",
                table: "CertTemplateField",
                column: "TemplateID");

            migrationBuilder.CreateIndex(
                name: "IX_Competition_OrganizerID",
                table: "Competition",
                column: "OrganizerID");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionMedia_CompetitionID",
                table: "CompetitionMedia",
                column: "CompetitionID");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionRound_CompetitionID",
                table: "CompetitionRound",
                column: "CompetitionID");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionStaff_StaffRoleID",
                table: "CompetitionStaff",
                column: "StaffRoleID");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionStaff_UserID",
                table: "CompetitionStaff",
                column: "UserID");

            migrationBuilder.CreateIndex(
                name: "IX_DisputeMessage_SenderID",
                table: "DisputeMessage",
                column: "SenderID");

            migrationBuilder.CreateIndex(
                name: "IX_DisputeMessage_ThreadID",
                table: "DisputeMessage",
                column: "ThreadID");

            migrationBuilder.CreateIndex(
                name: "IX_DisputeThread_CompetitionID",
                table: "DisputeThread",
                column: "CompetitionID");

            migrationBuilder.CreateIndex(
                name: "IX_IssuedCertificate_ClaimID",
                table: "IssuedCertificate",
                column: "ClaimID");

            migrationBuilder.CreateIndex(
                name: "IX_IssuedCertificate_UserID",
                table: "IssuedCertificate",
                column: "UserID");

            migrationBuilder.CreateIndex(
                name: "IX_Notification_ReceiverID",
                table: "Notification",
                column: "ReceiverID");

            migrationBuilder.CreateIndex(
                name: "IX_Prize_CompetitionID",
                table: "Prize",
                column: "CompetitionID");

            migrationBuilder.CreateIndex(
                name: "IX_ResultReport_ReporterID",
                table: "ResultReport",
                column: "ReporterID");

            migrationBuilder.CreateIndex(
                name: "IX_ResultReport_ResolverID",
                table: "ResultReport",
                column: "ResolverID");

            migrationBuilder.CreateIndex(
                name: "IX_ResultReport_ResultID",
                table: "ResultReport",
                column: "ResultID");

            migrationBuilder.CreateIndex(
                name: "IX_RewardClaim_PrizeID",
                table: "RewardClaim",
                column: "PrizeID");

            migrationBuilder.CreateIndex(
                name: "IX_RewardClaim_ResultID",
                table: "RewardClaim",
                column: "ResultID");

            migrationBuilder.CreateIndex(
                name: "IX_RewardClaim_TeamID",
                table: "RewardClaim",
                column: "TeamID");

            migrationBuilder.CreateIndex(
                name: "IX_RoundResult_GradedBy",
                table: "RoundResult",
                column: "GradedBy");

            migrationBuilder.CreateIndex(
                name: "IX_RoundResult_RoundID",
                table: "RoundResult",
                column: "RoundID");

            migrationBuilder.CreateIndex(
                name: "IX_RoundResult_TeamID",
                table: "RoundResult",
                column: "TeamID");

            migrationBuilder.CreateIndex(
                name: "IX_SystemConfig_UpdatedBy",
                table: "SystemConfig",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "UQ__SystemRo__8A2B616060370E41",
                table: "SystemRole",
                column: "RoleName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Team_CompetitionID",
                table: "Team",
                column: "CompetitionID");

            migrationBuilder.CreateIndex(
                name: "IX_TeamInvite_ReceiverID",
                table: "TeamInvite",
                column: "ReceiverID");

            migrationBuilder.CreateIndex(
                name: "IX_TeamInvite_TeamID",
                table: "TeamInvite",
                column: "TeamID");

            migrationBuilder.CreateIndex(
                name: "IX_TeamMember_UserID",
                table: "TeamMember",
                column: "UserID");

            migrationBuilder.CreateIndex(
                name: "UQ__User__A9D10534394DA664",
                table: "User",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_User_Email",
                table: "User",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_User_GoogleSub",
                table: "User",
                column: "GoogleSub",
                unique: true,
                filter: "[GoogleSub] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UserSystemRole_RoleID",
                table: "UserSystemRole",
                column: "RoleID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiContent");

            migrationBuilder.DropTable(
                name: "CertTemplateField");

            migrationBuilder.DropTable(
                name: "CompetitionMedia");

            migrationBuilder.DropTable(
                name: "CompetitionStaff");

            migrationBuilder.DropTable(
                name: "DisputeMessage");

            migrationBuilder.DropTable(
                name: "IssuedCertificate");

            migrationBuilder.DropTable(
                name: "Notification");

            migrationBuilder.DropTable(
                name: "ResultReport");

            migrationBuilder.DropTable(
                name: "SystemConfig");

            migrationBuilder.DropTable(
                name: "TeamInvite");

            migrationBuilder.DropTable(
                name: "TeamMember");

            migrationBuilder.DropTable(
                name: "UserSystemRole");

            migrationBuilder.DropTable(
                name: "CertificateTemplate");

            migrationBuilder.DropTable(
                name: "CompetitionStaffRole");

            migrationBuilder.DropTable(
                name: "DisputeThread");

            migrationBuilder.DropTable(
                name: "RewardClaim");

            migrationBuilder.DropTable(
                name: "SystemRole");

            migrationBuilder.DropTable(
                name: "Prize");

            migrationBuilder.DropTable(
                name: "RoundResult");

            migrationBuilder.DropTable(
                name: "CompetitionRound");

            migrationBuilder.DropTable(
                name: "Team");

            migrationBuilder.DropTable(
                name: "Competition");

            migrationBuilder.DropTable(
                name: "User");
        }
    }
}
