using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace licos_be.Migrations
{
    /// <inheritdoc />
    public partial class AddCertificateStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "competition");

            migrationBuilder.EnsureSchema(
                name: "core");

            migrationBuilder.EnsureSchema(
                name: "engagement");

            migrationBuilder.EnsureSchema(
                name: "messaging");

            migrationBuilder.EnsureSchema(
                name: "content");

            migrationBuilder.EnsureSchema(
                name: "auth");

            migrationBuilder.CreateTable(
                name: "SystemRoles",
                schema: "auth",
                columns: table => new
                {
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    RoleCode = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    RoleName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsAssignable = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SystemRoles", x => x.RoleId);
                });

            migrationBuilder.CreateTable(
                name: "AppealCases",
                schema: "competition",
                columns: table => new
                {
                    AppealCaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    CompetitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequesterUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DirectConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OfficialScoreId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    StatusCode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "OPEN"),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    DueAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    AssignedOrganizerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AppealReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ResolutionSummary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ResolvedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    OldFinalScore = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    OldRankNumber = table.Column<int>(type: "int", nullable: true),
                    FinalResolvedScore = table.Column<decimal>(type: "decimal(9,2)", nullable: true),
                    TotalJudgesRequired = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    TotalJudgesResponded = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppealCases", x => x.AppealCaseId);
                });

            migrationBuilder.CreateTable(
                name: "AppealEvents",
                schema: "competition",
                columns: table => new
                {
                    AppealEventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    AppealCaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventTypeCode = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    EventByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EventAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    EventNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    OldValue = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    NewValue = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppealEvents", x => x.AppealEventId);
                    table.ForeignKey(
                        name: "FK_AppealEvents_AppealCase",
                        column: x => x.AppealCaseId,
                        principalSchema: "competition",
                        principalTable: "AppealCases",
                        principalColumn: "AppealCaseId");
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                schema: "core",
                columns: table => new
                {
                    AuditLogId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    ActorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ActionCode = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    EntityTypeCode = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CompetitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CorrelationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DetailsJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IpAddress = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.AuditLogId);
                });

            migrationBuilder.CreateTable(
                name: "CertificateTemplates",
                schema: "competition",
                columns: table => new
                {
                    CertificateTemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    TemplateCode = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    BackgroundMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CertificateTemplates", x => x.CertificateTemplateId);
                });

            migrationBuilder.CreateTable(
                name: "CertTemplateField",
                columns: table => new
                {
                    FieldID = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    TemplateID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FieldName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    PosX = table.Column<double>(type: "float", nullable: true),
                    PosY = table.Column<double>(type: "float", nullable: true),
                    Width = table.Column<double>(type: "float", nullable: true),
                    Height = table.Column<double>(type: "float", nullable: true),
                    Style = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CertTemp__C8B6FF275353C2E7", x => x.FieldID);
                    table.ForeignKey(
                        name: "FK__CertTempl__Templ__797309D9",
                        column: x => x.TemplateID,
                        principalSchema: "competition",
                        principalTable: "CertificateTemplates",
                        principalColumn: "CertificateTemplateId");
                });

            migrationBuilder.CreateTable(
                name: "CompetitionComments",
                schema: "engagement",
                columns: table => new
                {
                    CommentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    CompetitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Body = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    EditedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetitionComments", x => x.CommentId);
                });

            migrationBuilder.CreateTable(
                name: "CompetitionOrganizerJudges",
                schema: "competition",
                columns: table => new
                {
                    CompetitionOrganizerJudgeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    CompetitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetitionOrganizerJudges", x => x.CompetitionOrganizerJudgeId);
                });

            migrationBuilder.CreateTable(
                name: "CompetitionParticipants",
                schema: "competition",
                columns: table => new
                {
                    ParticipantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    CompetitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RegistrationStatusCode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "REGISTERED"),
                    RegisteredAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    WithdrawnAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    DisqualifiedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetitionParticipants", x => x.ParticipantId);
                    table.UniqueConstraint("AK_CompetitionParticipants_CompetitionId_ParticipantId", x => new { x.CompetitionId, x.ParticipantId });
                });

            migrationBuilder.CreateTable(
                name: "Competitions",
                schema: "competition",
                columns: table => new
                {
                    CompetitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    CompetitionCode = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RulesText = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SubmissionDriveUrl = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    BannerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    StatusCode = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false, defaultValue: "DRAFT"),
                    PreviousStatusCode = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: true),
                    ParticipationModeCode = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: false),
                    EvaluationModeCode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    FundingSourceCode = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: false, defaultValue: "LAB"),
                    TotalBudgetVnd = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    OrganizerWeightPct = table.Column<decimal>(type: "decimal(5,2)", nullable: false, defaultValue: 100.00m),
                    LikeWeightPct = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    MinTeamMembers = table.Column<byte>(type: "tinyint", nullable: true),
                    MaxTeamMembers = table.Column<byte>(type: "tinyint", nullable: true),
                    MaxTeams = table.Column<int>(type: "int", nullable: true),
                    RegistrationOpenAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    RegistrationCloseAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    SubmissionOpenAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    SubmissionCloseAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    ExpectedResultsPublishedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    VotingOpenAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    VotingCloseAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    ResultsPublishedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    AppealReceptionDays = table.Column<int>(type: "int", nullable: true),
                    AppealCloseAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    AwardedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    ApprovedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MentorReviewStatusCode = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: false, defaultValue: "NOT_REQUESTED"),
                    MentorReviewRequestedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    MentorReviewRequestedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MentorReviewedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    MentorReviewedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MentorReviewNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PausedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    PausedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PauseReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Competitions", x => x.CompetitionId);
                });

            migrationBuilder.CreateTable(
                name: "Media",
                schema: "content",
                columns: table => new
                {
                    MediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    CompetitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Url = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CloudinaryPublicId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    UploadedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Media", x => x.MediaId);
                    table.ForeignKey(
                        name: "FK_Media_Competition",
                        column: x => x.CompetitionId,
                        principalSchema: "competition",
                        principalTable: "Competitions",
                        principalColumn: "CompetitionId");
                });

            migrationBuilder.CreateTable(
                name: "Prizes",
                schema: "competition",
                columns: table => new
                {
                    PrizeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    CompetitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PrizeName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PrizeDescription = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    MonetaryValue = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    CertificateTemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RankFrom = table.Column<int>(type: "int", nullable: true),
                    RankTo = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Prizes", x => x.PrizeId);
                    table.ForeignKey(
                        name: "FK_Prizes_CertificateTemplate",
                        column: x => x.CertificateTemplateId,
                        principalSchema: "competition",
                        principalTable: "CertificateTemplates",
                        principalColumn: "CertificateTemplateId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Prizes_Competition",
                        column: x => x.CompetitionId,
                        principalSchema: "competition",
                        principalTable: "Competitions",
                        principalColumn: "CompetitionId");
                });

            migrationBuilder.CreateTable(
                name: "ScoringCriteria",
                schema: "competition",
                columns: table => new
                {
                    CriterionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    CompetitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CriterionCode = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    CriterionName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    MaxScore = table.Column<decimal>(type: "decimal(9,2)", nullable: false, defaultValue: 100.00m),
                    WeightPct = table.Column<decimal>(type: "decimal(5,2)", nullable: false, defaultValue: 100.00m),
                    SortOrder = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScoringCriteria", x => x.CriterionId);
                    table.ForeignKey(
                        name: "FK_ScoringCriteria_Competition",
                        column: x => x.CompetitionId,
                        principalSchema: "competition",
                        principalTable: "Competitions",
                        principalColumn: "CompetitionId");
                });

            migrationBuilder.CreateTable(
                name: "Teams",
                schema: "competition",
                columns: table => new
                {
                    TeamId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    CompetitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeamName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TeamDescription = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)0),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    QualifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Teams", x => x.TeamId);
                    table.UniqueConstraint("AK_Teams_CompetitionId_TeamId", x => new { x.CompetitionId, x.TeamId });
                    table.ForeignKey(
                        name: "FK_Teams_Competition",
                        column: x => x.CompetitionId,
                        principalSchema: "competition",
                        principalTable: "Competitions",
                        principalColumn: "CompetitionId");
                });

            migrationBuilder.CreateTable(
                name: "Users",
                schema: "auth",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    Email = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    AvatarUrl = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AvatarMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "PENDING"),
                    Contact = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    IsContactPublic = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    GoogleSub = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    TimeZoneId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    TimeZoneUpdatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_Users_AvatarMedia",
                        column: x => x.AvatarMediaId,
                        principalSchema: "content",
                        principalTable: "Media",
                        principalColumn: "MediaId");
                });

            migrationBuilder.CreateTable(
                name: "PrizeRewards",
                schema: "competition",
                columns: table => new
                {
                    PrizeRewardId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    PrizeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RewardName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Quantity = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Value = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ImageId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrizeRewards", x => x.PrizeRewardId);
                    table.ForeignKey(
                        name: "FK_PrizeRewards_Image",
                        column: x => x.ImageId,
                        principalSchema: "content",
                        principalTable: "Media",
                        principalColumn: "MediaId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_PrizeRewards_Prize",
                        column: x => x.PrizeId,
                        principalSchema: "competition",
                        principalTable: "Prizes",
                        principalColumn: "PrizeId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Conversations",
                schema: "messaging",
                columns: table => new
                {
                    ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    CompetitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConversationTypeCode = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    InitiatorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsClosed = table.Column<bool>(type: "bit", nullable: false),
                    ClosedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    LastMessageAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Conversations", x => x.ConversationId);
                    table.ForeignKey(
                        name: "FK_Conversations_Competition",
                        column: x => x.CompetitionId,
                        principalSchema: "competition",
                        principalTable: "Competitions",
                        principalColumn: "CompetitionId");
                    table.ForeignKey(
                        name: "FK_Conversations_CreatedByUser",
                        column: x => x.CreatedByUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                    table.ForeignKey(
                        name: "FK_Conversations_InitiatorUser",
                        column: x => x.InitiatorUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                schema: "engagement",
                columns: table => new
                {
                    NotificationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    ReceiverId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.NotificationId);
                    table.ForeignKey(
                        name: "FK_Notifications_Receiver",
                        column: x => x.ReceiverId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "PublicPosts",
                schema: "content",
                columns: table => new
                {
                    PublicPostId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    PostCode = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Excerpt = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ContentHtml = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    StatusCode = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: false, defaultValue: "DRAFT"),
                    CoverMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PublishedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PublicPosts", x => x.PublicPostId);
                    table.ForeignKey(
                        name: "FK_PublicPosts_CreatedByUser",
                        column: x => x.CreatedByUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                    table.ForeignKey(
                        name: "FK_PublicPosts_Media_CoverMediaId",
                        column: x => x.CoverMediaId,
                        principalSchema: "content",
                        principalTable: "Media",
                        principalColumn: "MediaId");
                    table.ForeignKey(
                        name: "FK_PublicPosts_UpdatedByUser",
                        column: x => x.UpdatedByUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "Sessions",
                schema: "auth",
                columns: table => new
                {
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RefreshTokenHash = table.Column<string>(type: "varchar(128)", unicode: false, maxLength: 128, nullable: false),
                    PreviousRefreshTokenHash = table.Column<string>(type: "varchar(128)", unicode: false, maxLength: 128, nullable: true),
                    TokenVersion = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    LastSeenAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    RevokeReason = table.Column<string>(type: "varchar(128)", unicode: false, maxLength: 128, nullable: true),
                    ClientIp = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sessions", x => x.SessionId);
                    table.ForeignKey(
                        name: "FK_Sessions_User",
                        column: x => x.UserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "Submissions",
                schema: "competition",
                columns: table => new
                {
                    SubmissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    CompetitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParticipantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TeamId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OwnerTypeCode = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    StatusCode = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false, defaultValue: "ACTIVE"),
                    LatestSubmittedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    LastVersionNumber = table.Column<int>(type: "int", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DisqualifiedReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    WithdrawnAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Submissions", x => x.SubmissionId);
                    table.UniqueConstraint("AK_Submissions_CompetitionId_SubmissionId", x => new { x.CompetitionId, x.SubmissionId });
                    table.ForeignKey(
                        name: "FK_Submissions_Competition",
                        column: x => x.CompetitionId,
                        principalSchema: "competition",
                        principalTable: "Competitions",
                        principalColumn: "CompetitionId");
                    table.ForeignKey(
                        name: "FK_Submissions_CreatedByUser",
                        column: x => x.CreatedByUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                    table.ForeignKey(
                        name: "FK_Submissions_Participant",
                        columns: x => new { x.CompetitionId, x.ParticipantId },
                        principalSchema: "competition",
                        principalTable: "CompetitionParticipants",
                        principalColumns: new[] { "CompetitionId", "ParticipantId" });
                    table.ForeignKey(
                        name: "FK_Submissions_Team",
                        columns: x => new { x.CompetitionId, x.TeamId },
                        principalSchema: "competition",
                        principalTable: "Teams",
                        principalColumns: new[] { "CompetitionId", "TeamId" });
                    table.ForeignKey(
                        name: "FK_Submissions_UpdatedByUser",
                        column: x => x.UpdatedByUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "TeamInvites",
                schema: "competition",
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
                        principalSchema: "competition",
                        principalTable: "Teams",
                        principalColumn: "TeamId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TeamInvite_User",
                        column: x => x.ReceiverID,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TeamMembers",
                schema: "competition",
                columns: table => new
                {
                    TeamId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    State = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsLeader = table.Column<bool>(type: "bit", nullable: false),
                    JoinedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamMembers", x => new { x.TeamId, x.UserId });
                    table.ForeignKey(
                        name: "FK_TeamMembers_Team",
                        column: x => x.TeamId,
                        principalSchema: "competition",
                        principalTable: "Teams",
                        principalColumn: "TeamId");
                    table.ForeignKey(
                        name: "FK_TeamMembers_User",
                        column: x => x.UserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "UserAccessAudits",
                schema: "auth",
                columns: table => new
                {
                    UserAccessAuditId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Action = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    ActionAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    ActionByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserAccessAudits", x => x.UserAccessAuditId);
                    table.ForeignKey(
                        name: "FK_UserAccessAudits_ActionByUser",
                        column: x => x.ActionByUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                    table.ForeignKey(
                        name: "FK_UserAccessAudits_User",
                        column: x => x.UserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "UserSystemRoles",
                schema: "auth",
                columns: table => new
                {
                    UserSystemRoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GrantedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    GrantedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSystemRoles", x => x.UserSystemRoleId);
                    table.ForeignKey(
                        name: "FK_UserSystemRoles_GrantedByUser",
                        column: x => x.GrantedByUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                    table.ForeignKey(
                        name: "FK_UserSystemRoles_Role",
                        column: x => x.RoleId,
                        principalSchema: "auth",
                        principalTable: "SystemRoles",
                        principalColumn: "RoleId");
                    table.ForeignKey(
                        name: "FK_UserSystemRoles_User",
                        column: x => x.UserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "ConversationParticipants",
                schema: "messaging",
                columns: table => new
                {
                    ConversationParticipantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParticipantRoleCode = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "MEMBER"),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    JoinedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    LeftAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    LastReadAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    ChatRestrictedUntil = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConversationParticipants", x => x.ConversationParticipantId);
                    table.ForeignKey(
                        name: "FK_ConversationParticipants_Conversation",
                        column: x => x.ConversationId,
                        principalSchema: "messaging",
                        principalTable: "Conversations",
                        principalColumn: "ConversationId");
                    table.ForeignKey(
                        name: "FK_ConversationParticipants_User",
                        column: x => x.UserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "Messages",
                schema: "messaging",
                columns: table => new
                {
                    MessageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SenderUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AttachmentPath = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SentAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    EditedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Messages", x => x.MessageId);
                    table.ForeignKey(
                        name: "FK_Messages_Conversation",
                        column: x => x.ConversationId,
                        principalSchema: "messaging",
                        principalTable: "Conversations",
                        principalColumn: "ConversationId");
                    table.ForeignKey(
                        name: "FK_Messages_SenderUser",
                        column: x => x.SenderUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "PrizeAwards",
                schema: "competition",
                columns: table => new
                {
                    PrizeAwardId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    PrizeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompetitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TeamId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AwardedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    AwardedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AwardNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    MediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsAwarded = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrizeAwards", x => x.PrizeAwardId);
                    table.ForeignKey(
                        name: "FK_PrizeAwards_AwardedByUser",
                        column: x => x.AwardedByUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                    table.ForeignKey(
                        name: "FK_PrizeAwards_Competition",
                        column: x => x.CompetitionId,
                        principalSchema: "competition",
                        principalTable: "Competitions",
                        principalColumn: "CompetitionId");
                    table.ForeignKey(
                        name: "FK_PrizeAwards_Media",
                        column: x => x.MediaId,
                        principalSchema: "content",
                        principalTable: "Media",
                        principalColumn: "MediaId");
                    table.ForeignKey(
                        name: "FK_PrizeAwards_Prize",
                        column: x => x.PrizeId,
                        principalSchema: "competition",
                        principalTable: "Prizes",
                        principalColumn: "PrizeId");
                    table.ForeignKey(
                        name: "FK_PrizeAwards_Submission",
                        columns: x => new { x.CompetitionId, x.SubmissionId },
                        principalSchema: "competition",
                        principalTable: "Submissions",
                        principalColumns: new[] { "CompetitionId", "SubmissionId" });
                    table.ForeignKey(
                        name: "FK_PrizeAwards_Team",
                        columns: x => new { x.CompetitionId, x.TeamId },
                        principalSchema: "competition",
                        principalTable: "Teams",
                        principalColumns: new[] { "CompetitionId", "TeamId" });
                    table.ForeignKey(
                        name: "FK_PrizeAwards_User",
                        column: x => x.UserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "SubmissionLikes",
                schema: "engagement",
                columns: table => new
                {
                    SubmissionLikeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    SubmissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompetitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LikedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    LikedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    UnlikedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubmissionLikes", x => x.SubmissionLikeId);
                    table.ForeignKey(
                        name: "FK_SubmissionLikes_Submission",
                        columns: x => new { x.CompetitionId, x.SubmissionId },
                        principalSchema: "competition",
                        principalTable: "Submissions",
                        principalColumns: new[] { "CompetitionId", "SubmissionId" });
                    table.ForeignKey(
                        name: "FK_SubmissionLikes_User",
                        column: x => x.LikedByUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "SubmissionVersions",
                schema: "competition",
                columns: table => new
                {
                    SubmissionVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    SubmissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    SubmittedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    VersionLabel = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ArtifactPath = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SourceCodeUrl = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DemoUrl = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReleaseNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ChecksumSha256 = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: true),
                    IsValid = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    InvalidReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsLate = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubmissionVersions", x => x.SubmissionVersionId);
                    table.ForeignKey(
                        name: "FK_SubmissionVersions_Submission",
                        column: x => x.SubmissionId,
                        principalSchema: "competition",
                        principalTable: "Submissions",
                        principalColumn: "SubmissionId");
                    table.ForeignKey(
                        name: "FK_SubmissionVersions_SubmittedByUser",
                        column: x => x.SubmittedByUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "MessageReads",
                schema: "messaging",
                columns: table => new
                {
                    MessageReadId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    MessageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReadAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MessageReads", x => x.MessageReadId);
                    table.ForeignKey(
                        name: "FK_MessageReads_Message",
                        column: x => x.MessageId,
                        principalSchema: "messaging",
                        principalTable: "Messages",
                        principalColumn: "MessageId");
                    table.ForeignKey(
                        name: "FK_MessageReads_User",
                        column: x => x.UserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "IssuedCertificates",
                schema: "competition",
                columns: table => new
                {
                    IssuedCertificateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    CompetitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CertificateTemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PrizeAwardId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RecipientTypeCode = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TeamId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SubmissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IssuedToName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CertificateCode = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    FileUrl = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    StatusCode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IssuedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    IssuedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IssuedCertificates", x => x.IssuedCertificateId);
                    table.ForeignKey(
                        name: "FK_IssuedCertificates_Competition",
                        column: x => x.CompetitionId,
                        principalSchema: "competition",
                        principalTable: "Competitions",
                        principalColumn: "CompetitionId");
                    table.ForeignKey(
                        name: "FK_IssuedCertificates_IssuedByUser",
                        column: x => x.IssuedByUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                    table.ForeignKey(
                        name: "FK_IssuedCertificates_PrizeAward",
                        column: x => x.PrizeAwardId,
                        principalSchema: "competition",
                        principalTable: "PrizeAwards",
                        principalColumn: "PrizeAwardId");
                    table.ForeignKey(
                        name: "FK_IssuedCertificates_Submission",
                        columns: x => new { x.CompetitionId, x.SubmissionId },
                        principalSchema: "competition",
                        principalTable: "Submissions",
                        principalColumns: new[] { "CompetitionId", "SubmissionId" });
                    table.ForeignKey(
                        name: "FK_IssuedCertificates_Team",
                        columns: x => new { x.CompetitionId, x.TeamId },
                        principalSchema: "competition",
                        principalTable: "Teams",
                        principalColumns: new[] { "CompetitionId", "TeamId" });
                    table.ForeignKey(
                        name: "FK_IssuedCertificates_Template",
                        column: x => x.CertificateTemplateId,
                        principalSchema: "competition",
                        principalTable: "CertificateTemplates",
                        principalColumn: "CertificateTemplateId");
                    table.ForeignKey(
                        name: "FK_IssuedCertificates_User",
                        column: x => x.UserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "JudgeScoreSheets",
                schema: "competition",
                columns: table => new
                {
                    JudgeScoreSheetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    CompetitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ScoredVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JudgeUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JudgeComment = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    RawTotalScore = table.Column<decimal>(type: "decimal(9,2)", nullable: false),
                    NormalizedScore = table.Column<decimal>(type: "decimal(9,2)", nullable: false),
                    IsFinalized = table.Column<bool>(type: "bit", nullable: false),
                    FinalizedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JudgeScoreSheets", x => x.JudgeScoreSheetId);
                    table.ForeignKey(
                        name: "FK_JudgeScoreSheets_JudgeUser",
                        column: x => x.JudgeUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                    table.ForeignKey(
                        name: "FK_JudgeScoreSheets_ScoredVersion",
                        column: x => x.ScoredVersionId,
                        principalSchema: "competition",
                        principalTable: "SubmissionVersions",
                        principalColumn: "SubmissionVersionId");
                    table.ForeignKey(
                        name: "FK_JudgeScoreSheets_Submission",
                        columns: x => new { x.CompetitionId, x.SubmissionId },
                        principalSchema: "competition",
                        principalTable: "Submissions",
                        principalColumns: new[] { "CompetitionId", "SubmissionId" });
                });

            migrationBuilder.CreateTable(
                name: "OfficialScores",
                schema: "competition",
                columns: table => new
                {
                    OfficialScoreId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    CompetitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ScoredVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConsensusSummary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    OrganizerRawScore = table.Column<decimal>(type: "decimal(9,2)", nullable: false),
                    OrganizerNormalizedScore = table.Column<decimal>(type: "decimal(9,2)", nullable: false),
                    LikeCount = table.Column<int>(type: "int", nullable: false),
                    LikeNormalizedScore = table.Column<decimal>(type: "decimal(9,2)", nullable: false),
                    FinalScore = table.Column<decimal>(type: "decimal(9,2)", nullable: false),
                    RankNumber = table.Column<int>(type: "int", nullable: true),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    PublishedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    FinalizedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    FinalizedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OfficialScores", x => x.OfficialScoreId);
                    table.ForeignKey(
                        name: "FK_OfficialScores_FinalizedByUser",
                        column: x => x.FinalizedByUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                    table.ForeignKey(
                        name: "FK_OfficialScores_ScoredVersion",
                        column: x => x.ScoredVersionId,
                        principalSchema: "competition",
                        principalTable: "SubmissionVersions",
                        principalColumn: "SubmissionVersionId");
                    table.ForeignKey(
                        name: "FK_OfficialScores_Submission",
                        columns: x => new { x.CompetitionId, x.SubmissionId },
                        principalSchema: "competition",
                        principalTable: "Submissions",
                        principalColumns: new[] { "CompetitionId", "SubmissionId" });
                    table.ForeignKey(
                        name: "FK_OfficialScores_UpdatedByUser",
                        column: x => x.UpdatedByUserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "JudgeScoreItems",
                schema: "competition",
                columns: table => new
                {
                    JudgeScoreItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    JudgeScoreSheetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CriterionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RawScore = table.Column<decimal>(type: "decimal(9,2)", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JudgeScoreItems", x => x.JudgeScoreItemId);
                    table.ForeignKey(
                        name: "FK_JudgeScoreItems_Criterion",
                        column: x => x.CriterionId,
                        principalSchema: "competition",
                        principalTable: "ScoringCriteria",
                        principalColumn: "CriterionId");
                    table.ForeignKey(
                        name: "FK_JudgeScoreItems_Sheet",
                        column: x => x.JudgeScoreSheetId,
                        principalSchema: "competition",
                        principalTable: "JudgeScoreSheets",
                        principalColumn: "JudgeScoreSheetId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppealCases_AssignedOrganizerUserId",
                schema: "competition",
                table: "AppealCases",
                column: "AssignedOrganizerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AppealCases_CompetitionId_SubmissionId",
                schema: "competition",
                table: "AppealCases",
                columns: new[] { "CompetitionId", "SubmissionId" });

            migrationBuilder.CreateIndex(
                name: "IX_AppealCases_DirectConversationId",
                schema: "competition",
                table: "AppealCases",
                column: "DirectConversationId");

            migrationBuilder.CreateIndex(
                name: "IX_AppealCases_OfficialScoreId",
                schema: "competition",
                table: "AppealCases",
                column: "OfficialScoreId");

            migrationBuilder.CreateIndex(
                name: "IX_AppealCases_RequesterUserId",
                schema: "competition",
                table: "AppealCases",
                column: "RequesterUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AppealEvents_AppealCaseId",
                schema: "competition",
                table: "AppealEvents",
                column: "AppealCaseId");

            migrationBuilder.CreateIndex(
                name: "IX_AppealEvents_EventByUserId",
                schema: "competition",
                table: "AppealEvents",
                column: "EventByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ActorUserId",
                schema: "core",
                table: "AuditLogs",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Competition",
                schema: "core",
                table: "AuditLogs",
                columns: new[] { "CompetitionId", "OccurredAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Entity",
                schema: "core",
                table: "AuditLogs",
                columns: new[] { "EntityTypeCode", "EntityId", "OccurredAt" },
                descending: new[] { false, false, true });

            migrationBuilder.CreateIndex(
                name: "IX_CertificateTemplates_BackgroundMediaId",
                schema: "competition",
                table: "CertificateTemplates",
                column: "BackgroundMediaId");

            migrationBuilder.CreateIndex(
                name: "IX_CertificateTemplates_CreatedByUserId",
                schema: "competition",
                table: "CertificateTemplates",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "UQ_CertificateTemplates_TemplateCode",
                schema: "competition",
                table: "CertificateTemplates",
                column: "TemplateCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CertTemplateField_TemplateID",
                table: "CertTemplateField",
                column: "TemplateID");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionComments_CompetitionId",
                schema: "engagement",
                table: "CompetitionComments",
                column: "CompetitionId");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionComments_UserId",
                schema: "engagement",
                table: "CompetitionComments",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionOrganizerJudges_AssignedByUserId",
                schema: "competition",
                table: "CompetitionOrganizerJudges",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionOrganizerJudges_OrganizerUserId",
                schema: "competition",
                table: "CompetitionOrganizerJudges",
                column: "OrganizerUserId");

            migrationBuilder.CreateIndex(
                name: "UQ_CompetitionOrganizerJudges_CompetitionOrganizer",
                schema: "competition",
                table: "CompetitionOrganizerJudges",
                columns: new[] { "CompetitionId", "OrganizerUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionParticipants_UserId",
                schema: "competition",
                table: "CompetitionParticipants",
                columns: new[] { "UserId", "CompetitionId" });

            migrationBuilder.CreateIndex(
                name: "UQ_CompetitionParticipants_CompetitionParticipant",
                schema: "competition",
                table: "CompetitionParticipants",
                columns: new[] { "CompetitionId", "ParticipantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_CompetitionParticipants_CompetitionUser",
                schema: "competition",
                table: "CompetitionParticipants",
                columns: new[] { "CompetitionId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Competitions_ApprovedByUserId",
                schema: "competition",
                table: "Competitions",
                column: "ApprovedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Competitions_BannerId",
                schema: "competition",
                table: "Competitions",
                column: "BannerId");

            migrationBuilder.CreateIndex(
                name: "IX_Competitions_CreatedByUserId",
                schema: "competition",
                table: "Competitions",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Competitions_MentorReviewedByUserId",
                schema: "competition",
                table: "Competitions",
                column: "MentorReviewedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Competitions_MentorReviewRequestedByUserId",
                schema: "competition",
                table: "Competitions",
                column: "MentorReviewRequestedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Competitions_PausedByUserId",
                schema: "competition",
                table: "Competitions",
                column: "PausedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Competitions_StatusCode",
                schema: "competition",
                table: "Competitions",
                columns: new[] { "StatusCode", "RegistrationOpenAt", "SubmissionCloseAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Competitions_UpdatedByUserId",
                schema: "competition",
                table: "Competitions",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "UQ_Competitions_CompetitionCode",
                schema: "competition",
                table: "Competitions",
                column: "CompetitionCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConversationParticipants_UserId",
                schema: "messaging",
                table: "ConversationParticipants",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UQ_ConversationParticipants_ConversationUser",
                schema: "messaging",
                table: "ConversationParticipants",
                columns: new[] { "ConversationId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Conversations_CreatedByUserId",
                schema: "messaging",
                table: "Conversations",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Conversations_DirectPerMember",
                schema: "messaging",
                table: "Conversations",
                columns: new[] { "CompetitionId", "ConversationTypeCode", "InitiatorUserId" },
                unique: true,
                filter: "([ConversationTypeCode]='DIRECT')");

            migrationBuilder.CreateIndex(
                name: "IX_Conversations_GeneralPerCompetition",
                schema: "messaging",
                table: "Conversations",
                columns: new[] { "CompetitionId", "ConversationTypeCode" },
                unique: true,
                filter: "([ConversationTypeCode]='GENERAL')");

            migrationBuilder.CreateIndex(
                name: "IX_Conversations_InitiatorUserId",
                schema: "messaging",
                table: "Conversations",
                column: "InitiatorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_IssuedCertificates_CertificateTemplateId",
                schema: "competition",
                table: "IssuedCertificates",
                column: "CertificateTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_IssuedCertificates_CompetitionId_SubmissionId",
                schema: "competition",
                table: "IssuedCertificates",
                columns: new[] { "CompetitionId", "SubmissionId" });

            migrationBuilder.CreateIndex(
                name: "IX_IssuedCertificates_CompetitionId_TeamId",
                schema: "competition",
                table: "IssuedCertificates",
                columns: new[] { "CompetitionId", "TeamId" });

            migrationBuilder.CreateIndex(
                name: "IX_IssuedCertificates_IssuedByUserId",
                schema: "competition",
                table: "IssuedCertificates",
                column: "IssuedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_IssuedCertificates_PrizeAwardId",
                schema: "competition",
                table: "IssuedCertificates",
                column: "PrizeAwardId");

            migrationBuilder.CreateIndex(
                name: "IX_IssuedCertificates_UserId",
                schema: "competition",
                table: "IssuedCertificates",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UQ_IssuedCertificates_CertificateCode",
                schema: "competition",
                table: "IssuedCertificates",
                column: "CertificateCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JudgeScoreItems_CriterionId",
                schema: "competition",
                table: "JudgeScoreItems",
                column: "CriterionId");

            migrationBuilder.CreateIndex(
                name: "UQ_JudgeScoreItems_SheetCriterion",
                schema: "competition",
                table: "JudgeScoreItems",
                columns: new[] { "JudgeScoreSheetId", "CriterionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JudgeScoreSheets_CompetitionId_SubmissionId",
                schema: "competition",
                table: "JudgeScoreSheets",
                columns: new[] { "CompetitionId", "SubmissionId" });

            migrationBuilder.CreateIndex(
                name: "IX_JudgeScoreSheets_CompetitionJudge",
                schema: "competition",
                table: "JudgeScoreSheets",
                columns: new[] { "CompetitionId", "JudgeUserId", "SubmissionId" });

            migrationBuilder.CreateIndex(
                name: "IX_JudgeScoreSheets_JudgeUserId",
                schema: "competition",
                table: "JudgeScoreSheets",
                column: "JudgeUserId");

            migrationBuilder.CreateIndex(
                name: "IX_JudgeScoreSheets_ScoredVersionId",
                schema: "competition",
                table: "JudgeScoreSheets",
                column: "ScoredVersionId");

            migrationBuilder.CreateIndex(
                name: "UQ_JudgeScoreSheets_SubmissionJudge",
                schema: "competition",
                table: "JudgeScoreSheets",
                columns: new[] { "SubmissionId", "JudgeUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Media_CompetitionId",
                schema: "content",
                table: "Media",
                column: "CompetitionId");

            migrationBuilder.CreateIndex(
                name: "IX_MessageReads_UserId",
                schema: "messaging",
                table: "MessageReads",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UQ_MessageReads_MessageUser",
                schema: "messaging",
                table: "MessageReads",
                columns: new[] { "MessageId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Messages_ConversationSentAt",
                schema: "messaging",
                table: "Messages",
                columns: new[] { "ConversationId", "SentAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Messages_SenderUserId",
                schema: "messaging",
                table: "Messages",
                column: "SenderUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_ReceiverId",
                schema: "engagement",
                table: "Notifications",
                column: "ReceiverId");

            migrationBuilder.CreateIndex(
                name: "IX_OfficialScores_CompetitionId_SubmissionId",
                schema: "competition",
                table: "OfficialScores",
                columns: new[] { "CompetitionId", "SubmissionId" });

            migrationBuilder.CreateIndex(
                name: "IX_OfficialScores_CompetitionRank",
                schema: "competition",
                table: "OfficialScores",
                columns: new[] { "CompetitionId", "FinalScore", "OrganizerNormalizedScore", "LikeCount", "RankNumber" },
                descending: new[] { false, true, true, true, false });

            migrationBuilder.CreateIndex(
                name: "IX_OfficialScores_FinalizedByUserId",
                schema: "competition",
                table: "OfficialScores",
                column: "FinalizedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_OfficialScores_ScoredVersionId",
                schema: "competition",
                table: "OfficialScores",
                column: "ScoredVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_OfficialScores_UpdatedByUserId",
                schema: "competition",
                table: "OfficialScores",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "UQ_OfficialScores_Submission",
                schema: "competition",
                table: "OfficialScores",
                column: "SubmissionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrizeAwards_AwardedByUserId",
                schema: "competition",
                table: "PrizeAwards",
                column: "AwardedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PrizeAwards_CompetitionId_SubmissionId",
                schema: "competition",
                table: "PrizeAwards",
                columns: new[] { "CompetitionId", "SubmissionId" });

            migrationBuilder.CreateIndex(
                name: "IX_PrizeAwards_CompetitionId_TeamId",
                schema: "competition",
                table: "PrizeAwards",
                columns: new[] { "CompetitionId", "TeamId" });

            migrationBuilder.CreateIndex(
                name: "IX_PrizeAwards_MediaId",
                schema: "competition",
                table: "PrizeAwards",
                column: "MediaId");

            migrationBuilder.CreateIndex(
                name: "IX_PrizeAwards_PrizeId",
                schema: "competition",
                table: "PrizeAwards",
                column: "PrizeId");

            migrationBuilder.CreateIndex(
                name: "IX_PrizeAwards_UserId",
                schema: "competition",
                table: "PrizeAwards",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_PrizeRewards_ImageId",
                schema: "competition",
                table: "PrizeRewards",
                column: "ImageId");

            migrationBuilder.CreateIndex(
                name: "IX_PrizeRewards_PrizeId",
                schema: "competition",
                table: "PrizeRewards",
                column: "PrizeId");

            migrationBuilder.CreateIndex(
                name: "IX_Prizes_CertificateTemplateId",
                schema: "competition",
                table: "Prizes",
                column: "CertificateTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_Prizes_CompetitionId",
                schema: "competition",
                table: "Prizes",
                column: "CompetitionId");

            migrationBuilder.CreateIndex(
                name: "IX_PublicPosts_CoverMediaId",
                schema: "content",
                table: "PublicPosts",
                column: "CoverMediaId");

            migrationBuilder.CreateIndex(
                name: "IX_PublicPosts_CreatedByUserId",
                schema: "content",
                table: "PublicPosts",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PublicPosts_StatusPublishedAt",
                schema: "content",
                table: "PublicPosts",
                columns: new[] { "StatusCode", "PublishedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_PublicPosts_UpdatedByUserId",
                schema: "content",
                table: "PublicPosts",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "UQ_PublicPosts_PostCode",
                schema: "content",
                table: "PublicPosts",
                column: "PostCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_ScoringCriteria_CompetitionCode",
                schema: "competition",
                table: "ScoringCriteria",
                columns: new[] { "CompetitionId", "CriterionCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_UserId_ExpiresAt",
                schema: "auth",
                table: "Sessions",
                columns: new[] { "UserId", "ExpiresAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionLikes_ActiveLike",
                schema: "engagement",
                table: "SubmissionLikes",
                columns: new[] { "SubmissionId", "LikedByUserId" },
                unique: true,
                filter: "([IsActive]=(1))");

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionLikes_CompetitionSubmission",
                schema: "engagement",
                table: "SubmissionLikes",
                columns: new[] { "CompetitionId", "SubmissionId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionLikes_LikedByUserId",
                schema: "engagement",
                table: "SubmissionLikes",
                column: "LikedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_CompetitionParticipant",
                schema: "competition",
                table: "Submissions",
                columns: new[] { "CompetitionId", "ParticipantId" },
                unique: true,
                filter: "([ParticipantId] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_CompetitionTeam",
                schema: "competition",
                table: "Submissions",
                columns: new[] { "CompetitionId", "TeamId" },
                unique: true,
                filter: "([TeamId] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_CreatedByUserId",
                schema: "competition",
                table: "Submissions",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_UpdatedByUserId",
                schema: "competition",
                table: "Submissions",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "UQ_Submissions_CompetitionSubmission",
                schema: "competition",
                table: "Submissions",
                columns: new[] { "CompetitionId", "SubmissionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionVersions_SubmissionSubmittedAt",
                schema: "competition",
                table: "SubmissionVersions",
                columns: new[] { "SubmissionId", "SubmittedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionVersions_SubmittedByUserId",
                schema: "competition",
                table: "SubmissionVersions",
                column: "SubmittedByUserId");

            migrationBuilder.CreateIndex(
                name: "UQ_SubmissionVersions_SubmissionVersion",
                schema: "competition",
                table: "SubmissionVersions",
                columns: new[] { "SubmissionId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_SystemRoles_RoleCode",
                schema: "auth",
                table: "SystemRoles",
                column: "RoleCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeamInvites_ReceiverID",
                schema: "competition",
                table: "TeamInvites",
                column: "ReceiverID");

            migrationBuilder.CreateIndex(
                name: "IX_TeamInvites_TeamID",
                schema: "competition",
                table: "TeamInvites",
                column: "TeamID");

            migrationBuilder.CreateIndex(
                name: "IX_TeamMembers_ActiveCaptain",
                schema: "competition",
                table: "TeamMembers",
                column: "TeamId",
                unique: true,
                filter: "([State]=(1) AND [IsLeader]=(1))");

            migrationBuilder.CreateIndex(
                name: "IX_TeamMembers_UserState",
                schema: "competition",
                table: "TeamMembers",
                columns: new[] { "UserId", "State" });

            migrationBuilder.CreateIndex(
                name: "UQ_Teams_CompetitionName",
                schema: "competition",
                table: "Teams",
                columns: new[] { "CompetitionId", "TeamName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserAccessAudits_ActionByUserId",
                schema: "auth",
                table: "UserAccessAudits",
                column: "ActionByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserAccessAudits_UserId",
                schema: "auth",
                table: "UserAccessAudits",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_AvatarMediaId",
                schema: "auth",
                table: "Users",
                column: "AvatarMediaId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Status_Email",
                schema: "auth",
                table: "Users",
                columns: new[] { "Status", "Email" });

            migrationBuilder.CreateIndex(
                name: "UQ_Users_Email",
                schema: "auth",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserSystemRoles_GrantedByUserId",
                schema: "auth",
                table: "UserSystemRoles",
                column: "GrantedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserSystemRoles_RoleId",
                schema: "auth",
                table: "UserSystemRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "UQ_UserSystemRoles_UserRole",
                schema: "auth",
                table: "UserSystemRoles",
                columns: new[] { "UserId", "RoleId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AppealCases_AssignedOrganizerUser",
                schema: "competition",
                table: "AppealCases",
                column: "AssignedOrganizerUserId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_AppealCases_RequesterUser",
                schema: "competition",
                table: "AppealCases",
                column: "RequesterUserId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_AppealCases_DirectConversation",
                schema: "competition",
                table: "AppealCases",
                column: "DirectConversationId",
                principalSchema: "messaging",
                principalTable: "Conversations",
                principalColumn: "ConversationId");

            migrationBuilder.AddForeignKey(
                name: "FK_AppealCases_OfficialScore",
                schema: "competition",
                table: "AppealCases",
                column: "OfficialScoreId",
                principalSchema: "competition",
                principalTable: "OfficialScores",
                principalColumn: "OfficialScoreId");

            migrationBuilder.AddForeignKey(
                name: "FK_AppealCases_Submission",
                schema: "competition",
                table: "AppealCases",
                columns: new[] { "CompetitionId", "SubmissionId" },
                principalSchema: "competition",
                principalTable: "Submissions",
                principalColumns: new[] { "CompetitionId", "SubmissionId" });

            migrationBuilder.AddForeignKey(
                name: "FK_AppealEvents_EventByUser",
                schema: "competition",
                table: "AppealEvents",
                column: "EventByUserId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_AuditLogs_ActorUser",
                schema: "core",
                table: "AuditLogs",
                column: "ActorUserId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_AuditLogs_Competition",
                schema: "core",
                table: "AuditLogs",
                column: "CompetitionId",
                principalSchema: "competition",
                principalTable: "Competitions",
                principalColumn: "CompetitionId");

            migrationBuilder.AddForeignKey(
                name: "FK_CertificateTemplates_BackgroundMedia",
                schema: "competition",
                table: "CertificateTemplates",
                column: "BackgroundMediaId",
                principalSchema: "content",
                principalTable: "Media",
                principalColumn: "MediaId");

            migrationBuilder.AddForeignKey(
                name: "FK_CertificateTemplates_CreatedByUser",
                schema: "competition",
                table: "CertificateTemplates",
                column: "CreatedByUserId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_CompetitionComments_Competition",
                schema: "engagement",
                table: "CompetitionComments",
                column: "CompetitionId",
                principalSchema: "competition",
                principalTable: "Competitions",
                principalColumn: "CompetitionId");

            migrationBuilder.AddForeignKey(
                name: "FK_CompetitionComments_User",
                schema: "engagement",
                table: "CompetitionComments",
                column: "UserId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_CompetitionOrganizerJudges_AssignedByUser",
                schema: "competition",
                table: "CompetitionOrganizerJudges",
                column: "AssignedByUserId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_CompetitionOrganizerJudges_OrganizerUser",
                schema: "competition",
                table: "CompetitionOrganizerJudges",
                column: "OrganizerUserId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_CompetitionOrganizerJudges_Competition",
                schema: "competition",
                table: "CompetitionOrganizerJudges",
                column: "CompetitionId",
                principalSchema: "competition",
                principalTable: "Competitions",
                principalColumn: "CompetitionId");

            migrationBuilder.AddForeignKey(
                name: "FK_CompetitionParticipants_Competition",
                schema: "competition",
                table: "CompetitionParticipants",
                column: "CompetitionId",
                principalSchema: "competition",
                principalTable: "Competitions",
                principalColumn: "CompetitionId");

            migrationBuilder.AddForeignKey(
                name: "FK_CompetitionParticipants_User",
                schema: "competition",
                table: "CompetitionParticipants",
                column: "UserId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Competitions_ApprovedByUser",
                schema: "competition",
                table: "Competitions",
                column: "ApprovedByUserId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Competitions_CreatedByUser",
                schema: "competition",
                table: "Competitions",
                column: "CreatedByUserId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Competitions_MentorReviewRequestedByUser",
                schema: "competition",
                table: "Competitions",
                column: "MentorReviewRequestedByUserId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Competitions_MentorReviewedByUser",
                schema: "competition",
                table: "Competitions",
                column: "MentorReviewedByUserId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Competitions_PausedByUser",
                schema: "competition",
                table: "Competitions",
                column: "PausedByUserId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Competitions_UpdatedByUser",
                schema: "competition",
                table: "Competitions",
                column: "UpdatedByUserId",
                principalSchema: "auth",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Competitions_Banner",
                schema: "competition",
                table: "Competitions",
                column: "BannerId",
                principalSchema: "content",
                principalTable: "Media",
                principalColumn: "MediaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Competitions_ApprovedByUser",
                schema: "competition",
                table: "Competitions");

            migrationBuilder.DropForeignKey(
                name: "FK_Competitions_CreatedByUser",
                schema: "competition",
                table: "Competitions");

            migrationBuilder.DropForeignKey(
                name: "FK_Competitions_MentorReviewRequestedByUser",
                schema: "competition",
                table: "Competitions");

            migrationBuilder.DropForeignKey(
                name: "FK_Competitions_MentorReviewedByUser",
                schema: "competition",
                table: "Competitions");

            migrationBuilder.DropForeignKey(
                name: "FK_Competitions_PausedByUser",
                schema: "competition",
                table: "Competitions");

            migrationBuilder.DropForeignKey(
                name: "FK_Competitions_UpdatedByUser",
                schema: "competition",
                table: "Competitions");

            migrationBuilder.DropForeignKey(
                name: "FK_Media_Competition",
                schema: "content",
                table: "Media");

            migrationBuilder.DropTable(
                name: "AppealEvents",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "AuditLogs",
                schema: "core");

            migrationBuilder.DropTable(
                name: "CertTemplateField");

            migrationBuilder.DropTable(
                name: "CompetitionComments",
                schema: "engagement");

            migrationBuilder.DropTable(
                name: "CompetitionOrganizerJudges",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "ConversationParticipants",
                schema: "messaging");

            migrationBuilder.DropTable(
                name: "IssuedCertificates",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "JudgeScoreItems",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "MessageReads",
                schema: "messaging");

            migrationBuilder.DropTable(
                name: "Notifications",
                schema: "engagement");

            migrationBuilder.DropTable(
                name: "PrizeRewards",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "PublicPosts",
                schema: "content");

            migrationBuilder.DropTable(
                name: "Sessions",
                schema: "auth");

            migrationBuilder.DropTable(
                name: "SubmissionLikes",
                schema: "engagement");

            migrationBuilder.DropTable(
                name: "TeamInvites",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "TeamMembers",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "UserAccessAudits",
                schema: "auth");

            migrationBuilder.DropTable(
                name: "UserSystemRoles",
                schema: "auth");

            migrationBuilder.DropTable(
                name: "AppealCases",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "PrizeAwards",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "ScoringCriteria",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "JudgeScoreSheets",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "Messages",
                schema: "messaging");

            migrationBuilder.DropTable(
                name: "SystemRoles",
                schema: "auth");

            migrationBuilder.DropTable(
                name: "OfficialScores",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "Prizes",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "Conversations",
                schema: "messaging");

            migrationBuilder.DropTable(
                name: "SubmissionVersions",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "CertificateTemplates",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "Submissions",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "CompetitionParticipants",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "Teams",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "Users",
                schema: "auth");

            migrationBuilder.DropTable(
                name: "Competitions",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "Media",
                schema: "content");
        }
    }
}
