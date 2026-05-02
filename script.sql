SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF SCHEMA_ID(N'competition') IS NULL EXEC(N'CREATE SCHEMA [competition];');

IF SCHEMA_ID(N'core') IS NULL EXEC(N'CREATE SCHEMA [core];');

IF SCHEMA_ID(N'engagement') IS NULL EXEC(N'CREATE SCHEMA [engagement];');

IF SCHEMA_ID(N'messaging') IS NULL EXEC(N'CREATE SCHEMA [messaging];');

IF SCHEMA_ID(N'content') IS NULL EXEC(N'CREATE SCHEMA [content];');

IF SCHEMA_ID(N'auth') IS NULL EXEC(N'CREATE SCHEMA [auth];');

CREATE TABLE [auth].[SystemRoles] (
    [RoleId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [RoleCode] varchar(32) NOT NULL,
    [RoleName] nvarchar(100) NOT NULL,
    [IsAssignable] bit NOT NULL DEFAULT CAST(1 AS bit),
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    CONSTRAINT [PK_SystemRoles] PRIMARY KEY ([RoleId])
);

CREATE TABLE [competition].[AppealCases] (
    [AppealCaseId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [CompetitionId] uniqueidentifier NOT NULL,
    [SubmissionId] uniqueidentifier NOT NULL,
    [RequesterUserId] uniqueidentifier NOT NULL,
    [DirectConversationId] uniqueidentifier NOT NULL,
    [OfficialScoreId] uniqueidentifier NULL,
    [StatusCode] varchar(20) NOT NULL DEFAULT 'OPEN',
    [SubmittedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [DueAt] datetime2(0) NULL,
    [AssignedOrganizerUserId] uniqueidentifier NULL,
    [AppealReason] nvarchar(2000) NOT NULL,
    [ResolutionSummary] nvarchar(2000) NULL,
    [ResolvedAt] datetime2(0) NULL,
    [ClosedAt] datetime2(0) NULL,
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [UpdatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [OldFinalScore] decimal(9,2) NOT NULL DEFAULT 0.0,
    [OldRankNumber] int NULL,
    [FinalResolvedScore] decimal(9,2) NULL,
    [TotalJudgesRequired] int NOT NULL DEFAULT 0,
    [TotalJudgesResponded] int NOT NULL DEFAULT 0,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_AppealCases] PRIMARY KEY ([AppealCaseId])
);

CREATE TABLE [competition].[AppealEvents] (
    [AppealEventId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [AppealCaseId] uniqueidentifier NOT NULL,
    [EventTypeCode] varchar(32) NOT NULL,
    [EventByUserId] uniqueidentifier NULL,
    [EventAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [EventNote] nvarchar(2000) NULL,
    [OldValue] nvarchar(1000) NULL,
    [NewValue] nvarchar(1000) NULL,
    CONSTRAINT [PK_AppealEvents] PRIMARY KEY ([AppealEventId]),
    CONSTRAINT [FK_AppealEvents_AppealCase] FOREIGN KEY ([AppealCaseId]) REFERENCES [competition].[AppealCases] ([AppealCaseId])
);

CREATE TABLE [core].[AuditLogs] (
    [AuditLogId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [ActorUserId] uniqueidentifier NULL,
    [ActionCode] varchar(64) NOT NULL,
    [EntityTypeCode] varchar(64) NOT NULL,
    [EntityId] uniqueidentifier NULL,
    [CompetitionId] uniqueidentifier NULL,
    [CorrelationId] uniqueidentifier NULL,
    [DetailsJson] nvarchar(max) NULL,
    [IpAddress] varchar(64) NULL,
    [UserAgent] nvarchar(512) NULL,
    [OccurredAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([AuditLogId])
);

CREATE TABLE [competition].[CertificateTemplates] (
    [CertificateTemplateId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [TemplateCode] varchar(40) NOT NULL,
    [TemplateName] nvarchar(200) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [BackgroundMediaId] uniqueidentifier NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    [CreatedByUserId] uniqueidentifier NOT NULL,
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [UpdatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    CONSTRAINT [PK_CertificateTemplates] PRIMARY KEY ([CertificateTemplateId])
);

CREATE TABLE [CertTemplateField] (
    [FieldID] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [TemplateID] uniqueidentifier NULL,
    [FieldName] nvarchar(50) NULL,
    [PosX] float NULL,
    [PosY] float NULL,
    [Width] float NULL,
    [Height] float NULL,
    [Style] nvarchar(500) NULL,
    CONSTRAINT [PK__CertTemp__C8B6FF275353C2E7] PRIMARY KEY ([FieldID]),
    CONSTRAINT [FK__CertTempl__Templ__797309D9] FOREIGN KEY ([TemplateID]) REFERENCES [competition].[CertificateTemplates] ([CertificateTemplateId])
);

CREATE TABLE [engagement].[CompetitionComments] (
    [CommentId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [CompetitionId] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    [Body] nvarchar(2000) NOT NULL,
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [EditedAt] datetime2(0) NULL,
    [DeletedAt] datetime2(0) NULL,
    CONSTRAINT [PK_CompetitionComments] PRIMARY KEY ([CommentId])
);

CREATE TABLE [competition].[CompetitionOrganizerJudges] (
    [CompetitionOrganizerJudgeId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [CompetitionId] uniqueidentifier NOT NULL,
    [OrganizerUserId] uniqueidentifier NOT NULL,
    [AssignedByUserId] uniqueidentifier NOT NULL,
    [AssignedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    CONSTRAINT [PK_CompetitionOrganizerJudges] PRIMARY KEY ([CompetitionOrganizerJudgeId])
);

CREATE TABLE [competition].[CompetitionParticipants] (
    [ParticipantId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [CompetitionId] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    [RegistrationStatusCode] varchar(20) NOT NULL DEFAULT 'REGISTERED',
    [RegisteredAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [WithdrawnAt] datetime2(0) NULL,
    [DisqualifiedAt] datetime2(0) NULL,
    [Notes] nvarchar(1000) NULL,
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_CompetitionParticipants] PRIMARY KEY ([ParticipantId]),
    CONSTRAINT [AK_CompetitionParticipants_CompetitionId_ParticipantId] UNIQUE ([CompetitionId], [ParticipantId])
);

CREATE TABLE [competition].[Competitions] (
    [CompetitionId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [CompetitionCode] varchar(40) NOT NULL,
    [Title] nvarchar(200) NOT NULL,
    [Summary] nvarchar(1000) NULL,
    [Description] nvarchar(max) NULL,
    [RulesText] nvarchar(max) NULL,
    [SubmissionDriveUrl] nvarchar(1000) NOT NULL,
    [BannerId] uniqueidentifier NULL,
    [StatusCode] varchar(32) NOT NULL DEFAULT 'DRAFT',
    [PreviousStatusCode] varchar(32) NULL,
    [ParticipationModeCode] varchar(16) NOT NULL,
    [EvaluationModeCode] varchar(20) NOT NULL,
    [FundingSourceCode] varchar(16) NOT NULL DEFAULT 'LAB',
    [TotalBudgetVnd] decimal(18,2) NOT NULL,
    [OrganizerWeightPct] decimal(5,2) NOT NULL DEFAULT 100.0,
    [LikeWeightPct] decimal(5,2) NOT NULL,
    [MinTeamMembers] tinyint NULL,
    [MaxTeamMembers] tinyint NULL,
    [MaxTeams] int NULL,
    [RegistrationOpenAt] datetime2(0) NOT NULL,
    [RegistrationCloseAt] datetime2(0) NOT NULL,
    [SubmissionOpenAt] datetime2(0) NOT NULL,
    [SubmissionCloseAt] datetime2(0) NOT NULL,
    [ExpectedResultsPublishedAt] datetime2(0) NOT NULL,
    [VotingOpenAt] datetime2(0) NULL,
    [VotingCloseAt] datetime2(0) NULL,
    [ResultsPublishedAt] datetime2(0) NULL,
    [AppealReceptionDays] int NULL,
    [AppealCloseAt] datetime2(0) NULL,
    [AwardedAt] datetime2(0) NULL,
    [ClosedAt] datetime2(0) NULL,
    [ApprovedAt] datetime2(0) NULL,
    [ApprovedByUserId] uniqueidentifier NULL,
    [MentorReviewStatusCode] varchar(16) NOT NULL DEFAULT 'NOT_REQUESTED',
    [MentorReviewRequestedAt] datetime2(0) NULL,
    [MentorReviewRequestedByUserId] uniqueidentifier NULL,
    [MentorReviewedAt] datetime2(0) NULL,
    [MentorReviewedByUserId] uniqueidentifier NULL,
    [MentorReviewNote] nvarchar(1000) NULL,
    [CreatedByUserId] uniqueidentifier NOT NULL,
    [UpdatedByUserId] uniqueidentifier NULL,
    [PausedAt] datetime2(0) NULL,
    [PausedByUserId] uniqueidentifier NULL,
    [PauseReason] nvarchar(1000) NULL,
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [UpdatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Competitions] PRIMARY KEY ([CompetitionId])
);

CREATE TABLE [content].[Media] (
    [MediaId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [CompetitionId] uniqueidentifier NULL,
    [Type] nvarchar(50) NOT NULL,
    [Url] nvarchar(1000) NOT NULL,
    [CloudinaryPublicId] nvarchar(200) NULL,
    [UploadedAt] datetime2(0) NULL,
    CONSTRAINT [PK_Media] PRIMARY KEY ([MediaId]),
    CONSTRAINT [FK_Media_Competition] FOREIGN KEY ([CompetitionId]) REFERENCES [competition].[Competitions] ([CompetitionId])
);

CREATE TABLE [competition].[Prizes] (
    [PrizeId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [CompetitionId] uniqueidentifier NOT NULL,
    [PrizeName] nvarchar(200) NOT NULL,
    [PrizeDescription] nvarchar(1000) NULL,
    [MonetaryValue] decimal(18,2) NULL,
    [CertificateTemplateId] uniqueidentifier NULL,
    [RankFrom] int NULL,
    [RankTo] int NULL,
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    CONSTRAINT [PK_Prizes] PRIMARY KEY ([PrizeId]),
    CONSTRAINT [FK_Prizes_CertificateTemplate] FOREIGN KEY ([CertificateTemplateId]) REFERENCES [competition].[CertificateTemplates] ([CertificateTemplateId]) ON DELETE SET NULL,
    CONSTRAINT [FK_Prizes_Competition] FOREIGN KEY ([CompetitionId]) REFERENCES [competition].[Competitions] ([CompetitionId])
);

CREATE TABLE [competition].[ScoringCriteria] (
    [CriterionId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [CompetitionId] uniqueidentifier NOT NULL,
    [CriterionCode] varchar(40) NOT NULL,
    [CriterionName] nvarchar(200) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [MaxScore] decimal(9,2) NOT NULL DEFAULT 100.0,
    [WeightPct] decimal(5,2) NOT NULL DEFAULT 100.0,
    [SortOrder] int NOT NULL DEFAULT 1,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    CONSTRAINT [PK_ScoringCriteria] PRIMARY KEY ([CriterionId]),
    CONSTRAINT [FK_ScoringCriteria_Competition] FOREIGN KEY ([CompetitionId]) REFERENCES [competition].[Competitions] ([CompetitionId])
);

CREATE TABLE [competition].[Teams] (
    [TeamId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [CompetitionId] uniqueidentifier NOT NULL,
    [TeamName] nvarchar(150) NOT NULL,
    [TeamDescription] nvarchar(1000) NULL,
    [Status] tinyint NOT NULL DEFAULT CAST(0 AS tinyint),
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [UpdatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [QualifiedAt] datetime2 NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Teams] PRIMARY KEY ([TeamId]),
    CONSTRAINT [AK_Teams_CompetitionId_TeamId] UNIQUE ([CompetitionId], [TeamId]),
    CONSTRAINT [FK_Teams_Competition] FOREIGN KEY ([CompetitionId]) REFERENCES [competition].[Competitions] ([CompetitionId])
);

CREATE TABLE [auth].[Users] (
    [UserId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [Email] nvarchar(320) NOT NULL,
    [FullName] nvarchar(200) NULL,
    [AvatarUrl] nvarchar(1000) NULL,
    [AvatarMediaId] uniqueidentifier NULL,
    [Status] nvarchar(20) NOT NULL DEFAULT N'PENDING',
    [Contact] nvarchar(255) NULL,
    [IsContactPublic] bit NOT NULL DEFAULT CAST(1 AS bit),
    [GoogleSub] nvarchar(128) NULL,
    [TimeZoneId] nvarchar(64) NULL,
    [TimeZoneUpdatedAt] datetime2(0) NULL,
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY ([UserId]),
    CONSTRAINT [FK_Users_AvatarMedia] FOREIGN KEY ([AvatarMediaId]) REFERENCES [content].[Media] ([MediaId])
);

CREATE TABLE [competition].[PrizeRewards] (
    [PrizeRewardId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [PrizeId] uniqueidentifier NOT NULL,
    [RewardName] nvarchar(200) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [Quantity] int NOT NULL DEFAULT 1,
    [Value] decimal(18,2) NOT NULL,
    [ImageId] uniqueidentifier NULL,
    CONSTRAINT [PK_PrizeRewards] PRIMARY KEY ([PrizeRewardId]),
    CONSTRAINT [FK_PrizeRewards_Image] FOREIGN KEY ([ImageId]) REFERENCES [content].[Media] ([MediaId]) ON DELETE SET NULL,
    CONSTRAINT [FK_PrizeRewards_Prize] FOREIGN KEY ([PrizeId]) REFERENCES [competition].[Prizes] ([PrizeId]) ON DELETE CASCADE
);

CREATE TABLE [messaging].[Conversations] (
    [ConversationId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [CompetitionId] uniqueidentifier NOT NULL,
    [ConversationTypeCode] varchar(16) NOT NULL,
    [Title] nvarchar(200) NOT NULL,
    [InitiatorUserId] uniqueidentifier NULL,
    [CreatedByUserId] uniqueidentifier NOT NULL,
    [IsClosed] bit NOT NULL,
    [ClosedAt] datetime2(0) NULL,
    [LastMessageAt] datetime2(0) NULL,
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [UpdatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Conversations] PRIMARY KEY ([ConversationId]),
    CONSTRAINT [FK_Conversations_Competition] FOREIGN KEY ([CompetitionId]) REFERENCES [competition].[Competitions] ([CompetitionId]),
    CONSTRAINT [FK_Conversations_CreatedByUser] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[Users] ([UserId]),
    CONSTRAINT [FK_Conversations_InitiatorUser] FOREIGN KEY ([InitiatorUserId]) REFERENCES [auth].[Users] ([UserId])
);

CREATE TABLE [engagement].[Notifications] (
    [NotificationId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [ReceiverId] uniqueidentifier NOT NULL,
    [Title] nvarchar(200) NOT NULL,
    [IsRead] bit NOT NULL,
    [Message] nvarchar(2000) NOT NULL,
    [Type] nvarchar(50) NULL,
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    CONSTRAINT [PK_Notifications] PRIMARY KEY ([NotificationId]),
    CONSTRAINT [FK_Notifications_Receiver] FOREIGN KEY ([ReceiverId]) REFERENCES [auth].[Users] ([UserId])
);

CREATE TABLE [content].[PublicPosts] (
    [PublicPostId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [PostCode] varchar(40) NOT NULL,
    [Title] nvarchar(200) NOT NULL,
    [Slug] nvarchar(max) NOT NULL,
    [Excerpt] nvarchar(1000) NULL,
    [ContentHtml] nvarchar(max) NOT NULL,
    [StatusCode] varchar(16) NOT NULL DEFAULT 'DRAFT',
    [CoverMediaId] uniqueidentifier NULL,
    [PublishedAt] datetime2(0) NULL,
    [CreatedByUserId] uniqueidentifier NOT NULL,
    [UpdatedByUserId] uniqueidentifier NULL,
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [UpdatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_PublicPosts] PRIMARY KEY ([PublicPostId]),
    CONSTRAINT [FK_PublicPosts_CreatedByUser] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[Users] ([UserId]),
    CONSTRAINT [FK_PublicPosts_Media_CoverMediaId] FOREIGN KEY ([CoverMediaId]) REFERENCES [content].[Media] ([MediaId]),
    CONSTRAINT [FK_PublicPosts_UpdatedByUser] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [auth].[Users] ([UserId])
);

CREATE TABLE [auth].[Sessions] (
    [SessionId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [UserId] uniqueidentifier NOT NULL,
    [RefreshTokenHash] varchar(128) NOT NULL,
    [PreviousRefreshTokenHash] varchar(128) NULL,
    [TokenVersion] int NOT NULL DEFAULT 1,
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [LastSeenAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [ExpiresAt] datetime2(0) NOT NULL,
    [RevokedAt] datetime2(0) NULL,
    [RevokeReason] varchar(128) NULL,
    [ClientIp] varchar(64) NULL,
    [UserAgent] nvarchar(512) NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Sessions] PRIMARY KEY ([SessionId]),
    CONSTRAINT [FK_Sessions_User] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([UserId])
);

CREATE TABLE [competition].[Submissions] (
    [SubmissionId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [CompetitionId] uniqueidentifier NOT NULL,
    [ParticipantId] uniqueidentifier NULL,
    [TeamId] uniqueidentifier NULL,
    [OwnerTypeCode] varchar(16) NOT NULL,
    [Title] nvarchar(200) NOT NULL,
    [StatusCode] varchar(32) NOT NULL DEFAULT 'ACTIVE',
    [LatestSubmittedAt] datetime2(0) NULL,
    [LastVersionNumber] int NOT NULL,
    [CreatedByUserId] uniqueidentifier NOT NULL,
    [UpdatedByUserId] uniqueidentifier NULL,
    [DisqualifiedReason] nvarchar(1000) NULL,
    [WithdrawnAt] datetime2(0) NULL,
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [UpdatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Submissions] PRIMARY KEY ([SubmissionId]),
    CONSTRAINT [AK_Submissions_CompetitionId_SubmissionId] UNIQUE ([CompetitionId], [SubmissionId]),
    CONSTRAINT [FK_Submissions_Competition] FOREIGN KEY ([CompetitionId]) REFERENCES [competition].[Competitions] ([CompetitionId]),
    CONSTRAINT [FK_Submissions_CreatedByUser] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[Users] ([UserId]),
    CONSTRAINT [FK_Submissions_Participant] FOREIGN KEY ([CompetitionId], [ParticipantId]) REFERENCES [competition].[CompetitionParticipants] ([CompetitionId], [ParticipantId]),
    CONSTRAINT [FK_Submissions_Team] FOREIGN KEY ([CompetitionId], [TeamId]) REFERENCES [competition].[Teams] ([CompetitionId], [TeamId]),
    CONSTRAINT [FK_Submissions_UpdatedByUser] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [auth].[Users] ([UserId])
);

CREATE TABLE [competition].[TeamInvites] (
    [InviteID] uniqueidentifier NOT NULL DEFAULT ((newid())),
    [TeamID] uniqueidentifier NOT NULL,
    [ReceiverID] uniqueidentifier NOT NULL,
    [State] tinyint NOT NULL DEFAULT CAST(0 AS tinyint),
    [InvitedAt] datetime2 NOT NULL DEFAULT ((getdate())),
    CONSTRAINT [PK_TeamInvite] PRIMARY KEY ([InviteID]),
    CONSTRAINT [FK_TeamInvite_Team] FOREIGN KEY ([TeamID]) REFERENCES [competition].[Teams] ([TeamId]) ON DELETE CASCADE,
    CONSTRAINT [FK_TeamInvite_User] FOREIGN KEY ([ReceiverID]) REFERENCES [auth].[Users] ([UserId]) ON DELETE CASCADE
);

CREATE TABLE [competition].[TeamMembers] (
    [TeamId] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    [State] bit NOT NULL DEFAULT CAST(1 AS bit),
    [IsLeader] bit NOT NULL,
    [JoinedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    CONSTRAINT [PK_TeamMembers] PRIMARY KEY ([TeamId], [UserId]),
    CONSTRAINT [FK_TeamMembers_Team] FOREIGN KEY ([TeamId]) REFERENCES [competition].[Teams] ([TeamId]),
    CONSTRAINT [FK_TeamMembers_User] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([UserId])
);

CREATE TABLE [auth].[UserAccessAudits] (
    [UserAccessAuditId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [UserId] uniqueidentifier NOT NULL,
    [Action] varchar(20) NOT NULL,
    [ActionAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [ActionByUserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_UserAccessAudits] PRIMARY KEY ([UserAccessAuditId]),
    CONSTRAINT [FK_UserAccessAudits_ActionByUser] FOREIGN KEY ([ActionByUserId]) REFERENCES [auth].[Users] ([UserId]),
    CONSTRAINT [FK_UserAccessAudits_User] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([UserId])
);

CREATE TABLE [auth].[UserSystemRoles] (
    [UserSystemRoleId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [UserId] uniqueidentifier NOT NULL,
    [RoleId] uniqueidentifier NOT NULL,
    [GrantedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [GrantedByUserId] uniqueidentifier NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK_UserSystemRoles] PRIMARY KEY ([UserSystemRoleId]),
    CONSTRAINT [FK_UserSystemRoles_GrantedByUser] FOREIGN KEY ([GrantedByUserId]) REFERENCES [auth].[Users] ([UserId]),
    CONSTRAINT [FK_UserSystemRoles_Role] FOREIGN KEY ([RoleId]) REFERENCES [auth].[SystemRoles] ([RoleId]),
    CONSTRAINT [FK_UserSystemRoles_User] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([UserId])
);

CREATE TABLE [messaging].[ConversationParticipants] (
    [ConversationParticipantId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [ConversationId] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    [ParticipantRoleCode] varchar(20) NOT NULL DEFAULT 'MEMBER',
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    [JoinedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [LeftAt] datetime2(0) NULL,
    [LastReadAt] datetime2(0) NULL,
    [ChatRestrictedUntil] datetime2(0) NULL,
    CONSTRAINT [PK_ConversationParticipants] PRIMARY KEY ([ConversationParticipantId]),
    CONSTRAINT [FK_ConversationParticipants_Conversation] FOREIGN KEY ([ConversationId]) REFERENCES [messaging].[Conversations] ([ConversationId]),
    CONSTRAINT [FK_ConversationParticipants_User] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([UserId])
);

CREATE TABLE [messaging].[Messages] (
    [MessageId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [ConversationId] uniqueidentifier NOT NULL,
    [SenderUserId] uniqueidentifier NOT NULL,
    [Body] nvarchar(max) NULL,
    [AttachmentPath] nvarchar(1000) NULL,
    [SentAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [EditedAt] datetime2(0) NULL,
    [DeletedAt] datetime2(0) NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Messages] PRIMARY KEY ([MessageId]),
    CONSTRAINT [FK_Messages_Conversation] FOREIGN KEY ([ConversationId]) REFERENCES [messaging].[Conversations] ([ConversationId]),
    CONSTRAINT [FK_Messages_SenderUser] FOREIGN KEY ([SenderUserId]) REFERENCES [auth].[Users] ([UserId])
);

CREATE TABLE [competition].[PrizeAwards] (
    [PrizeAwardId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [PrizeId] uniqueidentifier NOT NULL,
    [CompetitionId] uniqueidentifier NOT NULL,
    [SubmissionId] uniqueidentifier NULL,
    [UserId] uniqueidentifier NULL,
    [TeamId] uniqueidentifier NULL,
    [AwardedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [AwardedByUserId] uniqueidentifier NULL,
    [AwardNote] nvarchar(1000) NULL,
    [MediaId] uniqueidentifier NULL,
    [IsAwarded] bit NOT NULL DEFAULT CAST(0 AS bit),
    CONSTRAINT [PK_PrizeAwards] PRIMARY KEY ([PrizeAwardId]),
    CONSTRAINT [FK_PrizeAwards_AwardedByUser] FOREIGN KEY ([AwardedByUserId]) REFERENCES [auth].[Users] ([UserId]),
    CONSTRAINT [FK_PrizeAwards_Competition] FOREIGN KEY ([CompetitionId]) REFERENCES [competition].[Competitions] ([CompetitionId]),
    CONSTRAINT [FK_PrizeAwards_Media] FOREIGN KEY ([MediaId]) REFERENCES [content].[Media] ([MediaId]),
    CONSTRAINT [FK_PrizeAwards_Prize] FOREIGN KEY ([PrizeId]) REFERENCES [competition].[Prizes] ([PrizeId]),
    CONSTRAINT [FK_PrizeAwards_Submission] FOREIGN KEY ([CompetitionId], [SubmissionId]) REFERENCES [competition].[Submissions] ([CompetitionId], [SubmissionId]),
    CONSTRAINT [FK_PrizeAwards_Team] FOREIGN KEY ([CompetitionId], [TeamId]) REFERENCES [competition].[Teams] ([CompetitionId], [TeamId]),
    CONSTRAINT [FK_PrizeAwards_User] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([UserId])
);

CREATE TABLE [engagement].[SubmissionLikes] (
    [SubmissionLikeId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [SubmissionId] uniqueidentifier NOT NULL,
    [CompetitionId] uniqueidentifier NOT NULL,
    [LikedByUserId] uniqueidentifier NOT NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    [LikedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [UnlikedAt] datetime2(0) NULL,
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    CONSTRAINT [PK_SubmissionLikes] PRIMARY KEY ([SubmissionLikeId]),
    CONSTRAINT [FK_SubmissionLikes_Submission] FOREIGN KEY ([CompetitionId], [SubmissionId]) REFERENCES [competition].[Submissions] ([CompetitionId], [SubmissionId]),
    CONSTRAINT [FK_SubmissionLikes_User] FOREIGN KEY ([LikedByUserId]) REFERENCES [auth].[Users] ([UserId])
);

CREATE TABLE [competition].[SubmissionVersions] (
    [SubmissionVersionId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [SubmissionId] uniqueidentifier NOT NULL,
    [VersionNumber] int NOT NULL,
    [SubmittedByUserId] uniqueidentifier NOT NULL,
    [SubmittedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [VersionLabel] nvarchar(100) NULL,
    [Title] nvarchar(200) NOT NULL,
    [Summary] nvarchar(2000) NULL,
    [ArtifactPath] nvarchar(1000) NULL,
    [SourceCodeUrl] nvarchar(1000) NULL,
    [DemoUrl] nvarchar(1000) NULL,
    [ReleaseNotes] nvarchar(2000) NULL,
    [ChecksumSha256] char(64) NULL,
    [IsValid] bit NOT NULL DEFAULT CAST(1 AS bit),
    [InvalidReason] nvarchar(500) NULL,
    [IsLate] bit NOT NULL,
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    CONSTRAINT [PK_SubmissionVersions] PRIMARY KEY ([SubmissionVersionId]),
    CONSTRAINT [FK_SubmissionVersions_Submission] FOREIGN KEY ([SubmissionId]) REFERENCES [competition].[Submissions] ([SubmissionId]),
    CONSTRAINT [FK_SubmissionVersions_SubmittedByUser] FOREIGN KEY ([SubmittedByUserId]) REFERENCES [auth].[Users] ([UserId])
);

CREATE TABLE [messaging].[MessageReads] (
    [MessageReadId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [MessageId] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    [ReadAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    CONSTRAINT [PK_MessageReads] PRIMARY KEY ([MessageReadId]),
    CONSTRAINT [FK_MessageReads_Message] FOREIGN KEY ([MessageId]) REFERENCES [messaging].[Messages] ([MessageId]),
    CONSTRAINT [FK_MessageReads_User] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([UserId])
);

CREATE TABLE [competition].[IssuedCertificates] (
    [IssuedCertificateId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [CompetitionId] uniqueidentifier NOT NULL,
    [CertificateTemplateId] uniqueidentifier NOT NULL,
    [PrizeAwardId] uniqueidentifier NULL,
    [RecipientTypeCode] varchar(16) NOT NULL,
    [UserId] uniqueidentifier NULL,
    [TeamId] uniqueidentifier NULL,
    [SubmissionId] uniqueidentifier NULL,
    [IssuedToName] nvarchar(200) NOT NULL,
    [CertificateCode] varchar(64) NOT NULL,
    [FileUrl] nvarchar(1000) NULL,
    [IssuedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [IssuedByUserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_IssuedCertificates] PRIMARY KEY ([IssuedCertificateId]),
    CONSTRAINT [FK_IssuedCertificates_Competition] FOREIGN KEY ([CompetitionId]) REFERENCES [competition].[Competitions] ([CompetitionId]),
    CONSTRAINT [FK_IssuedCertificates_IssuedByUser] FOREIGN KEY ([IssuedByUserId]) REFERENCES [auth].[Users] ([UserId]),
    CONSTRAINT [FK_IssuedCertificates_PrizeAward] FOREIGN KEY ([PrizeAwardId]) REFERENCES [competition].[PrizeAwards] ([PrizeAwardId]),
    CONSTRAINT [FK_IssuedCertificates_Submission] FOREIGN KEY ([CompetitionId], [SubmissionId]) REFERENCES [competition].[Submissions] ([CompetitionId], [SubmissionId]),
    CONSTRAINT [FK_IssuedCertificates_Team] FOREIGN KEY ([CompetitionId], [TeamId]) REFERENCES [competition].[Teams] ([CompetitionId], [TeamId]),
    CONSTRAINT [FK_IssuedCertificates_Template] FOREIGN KEY ([CertificateTemplateId]) REFERENCES [competition].[CertificateTemplates] ([CertificateTemplateId]),
    CONSTRAINT [FK_IssuedCertificates_User] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([UserId])
);

CREATE TABLE [competition].[JudgeScoreSheets] (
    [JudgeScoreSheetId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [CompetitionId] uniqueidentifier NOT NULL,
    [SubmissionId] uniqueidentifier NOT NULL,
    [ScoredVersionId] uniqueidentifier NOT NULL,
    [JudgeUserId] uniqueidentifier NOT NULL,
    [JudgeComment] nvarchar(2000) NULL,
    [RawTotalScore] decimal(9,2) NOT NULL,
    [NormalizedScore] decimal(9,2) NOT NULL,
    [IsFinalized] bit NOT NULL,
    [FinalizedAt] datetime2(0) NULL,
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [UpdatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_JudgeScoreSheets] PRIMARY KEY ([JudgeScoreSheetId]),
    CONSTRAINT [FK_JudgeScoreSheets_JudgeUser] FOREIGN KEY ([JudgeUserId]) REFERENCES [auth].[Users] ([UserId]),
    CONSTRAINT [FK_JudgeScoreSheets_ScoredVersion] FOREIGN KEY ([ScoredVersionId]) REFERENCES [competition].[SubmissionVersions] ([SubmissionVersionId]),
    CONSTRAINT [FK_JudgeScoreSheets_Submission] FOREIGN KEY ([CompetitionId], [SubmissionId]) REFERENCES [competition].[Submissions] ([CompetitionId], [SubmissionId])
);

CREATE TABLE [competition].[OfficialScores] (
    [OfficialScoreId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [CompetitionId] uniqueidentifier NOT NULL,
    [SubmissionId] uniqueidentifier NOT NULL,
    [ScoredVersionId] uniqueidentifier NOT NULL,
    [ConsensusSummary] nvarchar(2000) NULL,
    [OrganizerRawScore] decimal(9,2) NOT NULL,
    [OrganizerNormalizedScore] decimal(9,2) NOT NULL,
    [LikeCount] int NOT NULL,
    [LikeNormalizedScore] decimal(9,2) NOT NULL,
    [FinalScore] decimal(9,2) NOT NULL,
    [RankNumber] int NULL,
    [IsPublished] bit NOT NULL,
    [PublishedAt] datetime2(0) NULL,
    [FinalizedAt] datetime2(0) NULL,
    [FinalizedByUserId] uniqueidentifier NULL,
    [UpdatedByUserId] uniqueidentifier NULL,
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [UpdatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_OfficialScores] PRIMARY KEY ([OfficialScoreId]),
    CONSTRAINT [FK_OfficialScores_FinalizedByUser] FOREIGN KEY ([FinalizedByUserId]) REFERENCES [auth].[Users] ([UserId]),
    CONSTRAINT [FK_OfficialScores_ScoredVersion] FOREIGN KEY ([ScoredVersionId]) REFERENCES [competition].[SubmissionVersions] ([SubmissionVersionId]),
    CONSTRAINT [FK_OfficialScores_Submission] FOREIGN KEY ([CompetitionId], [SubmissionId]) REFERENCES [competition].[Submissions] ([CompetitionId], [SubmissionId]),
    CONSTRAINT [FK_OfficialScores_UpdatedByUser] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [auth].[Users] ([UserId])
);

CREATE TABLE [competition].[JudgeScoreItems] (
    [JudgeScoreItemId] uniqueidentifier NOT NULL DEFAULT ((newsequentialid())),
    [JudgeScoreSheetId] uniqueidentifier NOT NULL,
    [CriterionId] uniqueidentifier NOT NULL,
    [RawScore] decimal(9,2) NOT NULL,
    [Comment] nvarchar(1000) NULL,
    [CreatedAt] datetime2(0) NOT NULL DEFAULT ((sysutcdatetime())),
    CONSTRAINT [PK_JudgeScoreItems] PRIMARY KEY ([JudgeScoreItemId]),
    CONSTRAINT [FK_JudgeScoreItems_Criterion] FOREIGN KEY ([CriterionId]) REFERENCES [competition].[ScoringCriteria] ([CriterionId]),
    CONSTRAINT [FK_JudgeScoreItems_Sheet] FOREIGN KEY ([JudgeScoreSheetId]) REFERENCES [competition].[JudgeScoreSheets] ([JudgeScoreSheetId])
);

CREATE INDEX [IX_AppealCases_AssignedOrganizerUserId] ON [competition].[AppealCases] ([AssignedOrganizerUserId]);

CREATE INDEX [IX_AppealCases_CompetitionId_SubmissionId] ON [competition].[AppealCases] ([CompetitionId], [SubmissionId]);

CREATE INDEX [IX_AppealCases_DirectConversationId] ON [competition].[AppealCases] ([DirectConversationId]);

CREATE INDEX [IX_AppealCases_OfficialScoreId] ON [competition].[AppealCases] ([OfficialScoreId]);

CREATE INDEX [IX_AppealCases_RequesterUserId] ON [competition].[AppealCases] ([RequesterUserId]);

CREATE INDEX [IX_AppealEvents_AppealCaseId] ON [competition].[AppealEvents] ([AppealCaseId]);

CREATE INDEX [IX_AppealEvents_EventByUserId] ON [competition].[AppealEvents] ([EventByUserId]);

CREATE INDEX [IX_AuditLogs_ActorUserId] ON [core].[AuditLogs] ([ActorUserId]);

CREATE INDEX [IX_AuditLogs_Competition] ON [core].[AuditLogs] ([CompetitionId], [OccurredAt] DESC);

CREATE INDEX [IX_AuditLogs_Entity] ON [core].[AuditLogs] ([EntityTypeCode], [EntityId], [OccurredAt] DESC);

CREATE INDEX [IX_CertificateTemplates_BackgroundMediaId] ON [competition].[CertificateTemplates] ([BackgroundMediaId]);

CREATE INDEX [IX_CertificateTemplates_CreatedByUserId] ON [competition].[CertificateTemplates] ([CreatedByUserId]);

CREATE UNIQUE INDEX [UQ_CertificateTemplates_TemplateCode] ON [competition].[CertificateTemplates] ([TemplateCode]);

CREATE INDEX [IX_CertTemplateField_TemplateID] ON [CertTemplateField] ([TemplateID]);

CREATE INDEX [IX_CompetitionComments_CompetitionId] ON [engagement].[CompetitionComments] ([CompetitionId]);

CREATE INDEX [IX_CompetitionComments_UserId] ON [engagement].[CompetitionComments] ([UserId]);

CREATE INDEX [IX_CompetitionOrganizerJudges_AssignedByUserId] ON [competition].[CompetitionOrganizerJudges] ([AssignedByUserId]);

CREATE INDEX [IX_CompetitionOrganizerJudges_OrganizerUserId] ON [competition].[CompetitionOrganizerJudges] ([OrganizerUserId]);

CREATE UNIQUE INDEX [UQ_CompetitionOrganizerJudges_CompetitionOrganizer] ON [competition].[CompetitionOrganizerJudges] ([CompetitionId], [OrganizerUserId]);

CREATE INDEX [IX_CompetitionParticipants_UserId] ON [competition].[CompetitionParticipants] ([UserId], [CompetitionId]);

CREATE UNIQUE INDEX [UQ_CompetitionParticipants_CompetitionParticipant] ON [competition].[CompetitionParticipants] ([CompetitionId], [ParticipantId]);

CREATE UNIQUE INDEX [UQ_CompetitionParticipants_CompetitionUser] ON [competition].[CompetitionParticipants] ([CompetitionId], [UserId]);

CREATE INDEX [IX_Competitions_ApprovedByUserId] ON [competition].[Competitions] ([ApprovedByUserId]);

CREATE INDEX [IX_Competitions_BannerId] ON [competition].[Competitions] ([BannerId]);

CREATE INDEX [IX_Competitions_CreatedByUserId] ON [competition].[Competitions] ([CreatedByUserId]);

CREATE INDEX [IX_Competitions_MentorReviewedByUserId] ON [competition].[Competitions] ([MentorReviewedByUserId]);

CREATE INDEX [IX_Competitions_MentorReviewRequestedByUserId] ON [competition].[Competitions] ([MentorReviewRequestedByUserId]);

CREATE INDEX [IX_Competitions_PausedByUserId] ON [competition].[Competitions] ([PausedByUserId]);

CREATE INDEX [IX_Competitions_StatusCode] ON [competition].[Competitions] ([StatusCode], [RegistrationOpenAt], [SubmissionCloseAt]);

CREATE INDEX [IX_Competitions_UpdatedByUserId] ON [competition].[Competitions] ([UpdatedByUserId]);

CREATE UNIQUE INDEX [UQ_Competitions_CompetitionCode] ON [competition].[Competitions] ([CompetitionCode]);

CREATE INDEX [IX_ConversationParticipants_UserId] ON [messaging].[ConversationParticipants] ([UserId]);

CREATE UNIQUE INDEX [UQ_ConversationParticipants_ConversationUser] ON [messaging].[ConversationParticipants] ([ConversationId], [UserId]);

CREATE INDEX [IX_Conversations_CreatedByUserId] ON [messaging].[Conversations] ([CreatedByUserId]);

CREATE UNIQUE INDEX [IX_Conversations_DirectPerMember] ON [messaging].[Conversations] ([CompetitionId], [ConversationTypeCode], [InitiatorUserId]) WHERE ([ConversationTypeCode]='DIRECT');

CREATE UNIQUE INDEX [IX_Conversations_GeneralPerCompetition] ON [messaging].[Conversations] ([CompetitionId], [ConversationTypeCode]) WHERE ([ConversationTypeCode]='GENERAL');

CREATE INDEX [IX_Conversations_InitiatorUserId] ON [messaging].[Conversations] ([InitiatorUserId]);

CREATE INDEX [IX_IssuedCertificates_CertificateTemplateId] ON [competition].[IssuedCertificates] ([CertificateTemplateId]);

CREATE INDEX [IX_IssuedCertificates_CompetitionId_SubmissionId] ON [competition].[IssuedCertificates] ([CompetitionId], [SubmissionId]);

CREATE INDEX [IX_IssuedCertificates_CompetitionId_TeamId] ON [competition].[IssuedCertificates] ([CompetitionId], [TeamId]);

CREATE INDEX [IX_IssuedCertificates_IssuedByUserId] ON [competition].[IssuedCertificates] ([IssuedByUserId]);

CREATE INDEX [IX_IssuedCertificates_PrizeAwardId] ON [competition].[IssuedCertificates] ([PrizeAwardId]);

CREATE INDEX [IX_IssuedCertificates_UserId] ON [competition].[IssuedCertificates] ([UserId]);

CREATE UNIQUE INDEX [UQ_IssuedCertificates_CertificateCode] ON [competition].[IssuedCertificates] ([CertificateCode]);

CREATE INDEX [IX_JudgeScoreItems_CriterionId] ON [competition].[JudgeScoreItems] ([CriterionId]);

CREATE UNIQUE INDEX [UQ_JudgeScoreItems_SheetCriterion] ON [competition].[JudgeScoreItems] ([JudgeScoreSheetId], [CriterionId]);

CREATE INDEX [IX_JudgeScoreSheets_CompetitionId_SubmissionId] ON [competition].[JudgeScoreSheets] ([CompetitionId], [SubmissionId]);

CREATE INDEX [IX_JudgeScoreSheets_CompetitionJudge] ON [competition].[JudgeScoreSheets] ([CompetitionId], [JudgeUserId], [SubmissionId]);

CREATE INDEX [IX_JudgeScoreSheets_JudgeUserId] ON [competition].[JudgeScoreSheets] ([JudgeUserId]);

CREATE INDEX [IX_JudgeScoreSheets_ScoredVersionId] ON [competition].[JudgeScoreSheets] ([ScoredVersionId]);

CREATE UNIQUE INDEX [UQ_JudgeScoreSheets_SubmissionJudge] ON [competition].[JudgeScoreSheets] ([SubmissionId], [JudgeUserId]);

CREATE INDEX [IX_Media_CompetitionId] ON [content].[Media] ([CompetitionId]);

CREATE INDEX [IX_MessageReads_UserId] ON [messaging].[MessageReads] ([UserId]);

CREATE UNIQUE INDEX [UQ_MessageReads_MessageUser] ON [messaging].[MessageReads] ([MessageId], [UserId]);

CREATE INDEX [IX_Messages_ConversationSentAt] ON [messaging].[Messages] ([ConversationId], [SentAt] DESC);

CREATE INDEX [IX_Messages_SenderUserId] ON [messaging].[Messages] ([SenderUserId]);

CREATE INDEX [IX_Notifications_ReceiverId] ON [engagement].[Notifications] ([ReceiverId]);

CREATE INDEX [IX_OfficialScores_CompetitionId_SubmissionId] ON [competition].[OfficialScores] ([CompetitionId], [SubmissionId]);

CREATE INDEX [IX_OfficialScores_CompetitionRank] ON [competition].[OfficialScores] ([CompetitionId], [FinalScore] DESC, [OrganizerNormalizedScore] DESC, [LikeCount] DESC, [RankNumber]);

CREATE INDEX [IX_OfficialScores_FinalizedByUserId] ON [competition].[OfficialScores] ([FinalizedByUserId]);

CREATE INDEX [IX_OfficialScores_ScoredVersionId] ON [competition].[OfficialScores] ([ScoredVersionId]);

CREATE INDEX [IX_OfficialScores_UpdatedByUserId] ON [competition].[OfficialScores] ([UpdatedByUserId]);

CREATE UNIQUE INDEX [UQ_OfficialScores_Submission] ON [competition].[OfficialScores] ([SubmissionId]);

CREATE INDEX [IX_PrizeAwards_AwardedByUserId] ON [competition].[PrizeAwards] ([AwardedByUserId]);

CREATE INDEX [IX_PrizeAwards_CompetitionId_SubmissionId] ON [competition].[PrizeAwards] ([CompetitionId], [SubmissionId]);

CREATE INDEX [IX_PrizeAwards_CompetitionId_TeamId] ON [competition].[PrizeAwards] ([CompetitionId], [TeamId]);

CREATE INDEX [IX_PrizeAwards_MediaId] ON [competition].[PrizeAwards] ([MediaId]);

CREATE INDEX [IX_PrizeAwards_PrizeId] ON [competition].[PrizeAwards] ([PrizeId]);

CREATE INDEX [IX_PrizeAwards_UserId] ON [competition].[PrizeAwards] ([UserId]);

CREATE INDEX [IX_PrizeRewards_ImageId] ON [competition].[PrizeRewards] ([ImageId]);

CREATE INDEX [IX_PrizeRewards_PrizeId] ON [competition].[PrizeRewards] ([PrizeId]);

CREATE INDEX [IX_Prizes_CertificateTemplateId] ON [competition].[Prizes] ([CertificateTemplateId]);

CREATE INDEX [IX_Prizes_CompetitionId] ON [competition].[Prizes] ([CompetitionId]);

CREATE INDEX [IX_PublicPosts_CoverMediaId] ON [content].[PublicPosts] ([CoverMediaId]);

CREATE INDEX [IX_PublicPosts_CreatedByUserId] ON [content].[PublicPosts] ([CreatedByUserId]);

CREATE INDEX [IX_PublicPosts_StatusPublishedAt] ON [content].[PublicPosts] ([StatusCode], [PublishedAt] DESC);

CREATE INDEX [IX_PublicPosts_UpdatedByUserId] ON [content].[PublicPosts] ([UpdatedByUserId]);

CREATE UNIQUE INDEX [UQ_PublicPosts_PostCode] ON [content].[PublicPosts] ([PostCode]);

CREATE UNIQUE INDEX [UQ_ScoringCriteria_CompetitionCode] ON [competition].[ScoringCriteria] ([CompetitionId], [CriterionCode]);

CREATE INDEX [IX_Sessions_UserId_ExpiresAt] ON [auth].[Sessions] ([UserId], [ExpiresAt]);

CREATE UNIQUE INDEX [IX_SubmissionLikes_ActiveLike] ON [engagement].[SubmissionLikes] ([SubmissionId], [LikedByUserId]) WHERE ([IsActive]=(1));

CREATE INDEX [IX_SubmissionLikes_CompetitionSubmission] ON [engagement].[SubmissionLikes] ([CompetitionId], [SubmissionId], [IsActive]);

CREATE INDEX [IX_SubmissionLikes_LikedByUserId] ON [engagement].[SubmissionLikes] ([LikedByUserId]);

CREATE UNIQUE INDEX [IX_Submissions_CompetitionParticipant] ON [competition].[Submissions] ([CompetitionId], [ParticipantId]) WHERE ([ParticipantId] IS NOT NULL);

CREATE UNIQUE INDEX [IX_Submissions_CompetitionTeam] ON [competition].[Submissions] ([CompetitionId], [TeamId]) WHERE ([TeamId] IS NOT NULL);

CREATE INDEX [IX_Submissions_CreatedByUserId] ON [competition].[Submissions] ([CreatedByUserId]);

CREATE INDEX [IX_Submissions_UpdatedByUserId] ON [competition].[Submissions] ([UpdatedByUserId]);

CREATE UNIQUE INDEX [UQ_Submissions_CompetitionSubmission] ON [competition].[Submissions] ([CompetitionId], [SubmissionId]);

CREATE INDEX [IX_SubmissionVersions_SubmissionSubmittedAt] ON [competition].[SubmissionVersions] ([SubmissionId], [SubmittedAt] DESC);

CREATE INDEX [IX_SubmissionVersions_SubmittedByUserId] ON [competition].[SubmissionVersions] ([SubmittedByUserId]);

CREATE UNIQUE INDEX [UQ_SubmissionVersions_SubmissionVersion] ON [competition].[SubmissionVersions] ([SubmissionId], [VersionNumber]);

CREATE UNIQUE INDEX [UQ_SystemRoles_RoleCode] ON [auth].[SystemRoles] ([RoleCode]);

CREATE INDEX [IX_TeamInvites_ReceiverID] ON [competition].[TeamInvites] ([ReceiverID]);

CREATE INDEX [IX_TeamInvites_TeamID] ON [competition].[TeamInvites] ([TeamID]);

CREATE UNIQUE INDEX [IX_TeamMembers_ActiveCaptain] ON [competition].[TeamMembers] ([TeamId]) WHERE ([State]=(1) AND [IsLeader]=(1));

CREATE INDEX [IX_TeamMembers_UserState] ON [competition].[TeamMembers] ([UserId], [State]);

CREATE UNIQUE INDEX [UQ_Teams_CompetitionName] ON [competition].[Teams] ([CompetitionId], [TeamName]);

CREATE INDEX [IX_UserAccessAudits_ActionByUserId] ON [auth].[UserAccessAudits] ([ActionByUserId]);

CREATE INDEX [IX_UserAccessAudits_UserId] ON [auth].[UserAccessAudits] ([UserId]);

CREATE INDEX [IX_Users_AvatarMediaId] ON [auth].[Users] ([AvatarMediaId]);

CREATE INDEX [IX_Users_Status_Email] ON [auth].[Users] ([Status], [Email]);

CREATE UNIQUE INDEX [UQ_Users_Email] ON [auth].[Users] ([Email]);

CREATE INDEX [IX_UserSystemRoles_GrantedByUserId] ON [auth].[UserSystemRoles] ([GrantedByUserId]);

CREATE INDEX [IX_UserSystemRoles_RoleId] ON [auth].[UserSystemRoles] ([RoleId]);

CREATE UNIQUE INDEX [UQ_UserSystemRoles_UserRole] ON [auth].[UserSystemRoles] ([UserId], [RoleId]);

ALTER TABLE [competition].[AppealCases] ADD CONSTRAINT [FK_AppealCases_AssignedOrganizerUser] FOREIGN KEY ([AssignedOrganizerUserId]) REFERENCES [auth].[Users] ([UserId]);

ALTER TABLE [competition].[AppealCases] ADD CONSTRAINT [FK_AppealCases_RequesterUser] FOREIGN KEY ([RequesterUserId]) REFERENCES [auth].[Users] ([UserId]);

ALTER TABLE [competition].[AppealCases] ADD CONSTRAINT [FK_AppealCases_DirectConversation] FOREIGN KEY ([DirectConversationId]) REFERENCES [messaging].[Conversations] ([ConversationId]);

ALTER TABLE [competition].[AppealCases] ADD CONSTRAINT [FK_AppealCases_OfficialScore] FOREIGN KEY ([OfficialScoreId]) REFERENCES [competition].[OfficialScores] ([OfficialScoreId]);

ALTER TABLE [competition].[AppealCases] ADD CONSTRAINT [FK_AppealCases_Submission] FOREIGN KEY ([CompetitionId], [SubmissionId]) REFERENCES [competition].[Submissions] ([CompetitionId], [SubmissionId]);

ALTER TABLE [competition].[AppealEvents] ADD CONSTRAINT [FK_AppealEvents_EventByUser] FOREIGN KEY ([EventByUserId]) REFERENCES [auth].[Users] ([UserId]);

ALTER TABLE [core].[AuditLogs] ADD CONSTRAINT [FK_AuditLogs_ActorUser] FOREIGN KEY ([ActorUserId]) REFERENCES [auth].[Users] ([UserId]);

ALTER TABLE [core].[AuditLogs] ADD CONSTRAINT [FK_AuditLogs_Competition] FOREIGN KEY ([CompetitionId]) REFERENCES [competition].[Competitions] ([CompetitionId]);

ALTER TABLE [competition].[CertificateTemplates] ADD CONSTRAINT [FK_CertificateTemplates_BackgroundMedia] FOREIGN KEY ([BackgroundMediaId]) REFERENCES [content].[Media] ([MediaId]);

ALTER TABLE [competition].[CertificateTemplates] ADD CONSTRAINT [FK_CertificateTemplates_CreatedByUser] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[Users] ([UserId]);

ALTER TABLE [engagement].[CompetitionComments] ADD CONSTRAINT [FK_CompetitionComments_Competition] FOREIGN KEY ([CompetitionId]) REFERENCES [competition].[Competitions] ([CompetitionId]);

ALTER TABLE [engagement].[CompetitionComments] ADD CONSTRAINT [FK_CompetitionComments_User] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([UserId]);

ALTER TABLE [competition].[CompetitionOrganizerJudges] ADD CONSTRAINT [FK_CompetitionOrganizerJudges_AssignedByUser] FOREIGN KEY ([AssignedByUserId]) REFERENCES [auth].[Users] ([UserId]);

ALTER TABLE [competition].[CompetitionOrganizerJudges] ADD CONSTRAINT [FK_CompetitionOrganizerJudges_OrganizerUser] FOREIGN KEY ([OrganizerUserId]) REFERENCES [auth].[Users] ([UserId]);

ALTER TABLE [competition].[CompetitionOrganizerJudges] ADD CONSTRAINT [FK_CompetitionOrganizerJudges_Competition] FOREIGN KEY ([CompetitionId]) REFERENCES [competition].[Competitions] ([CompetitionId]);

ALTER TABLE [competition].[CompetitionParticipants] ADD CONSTRAINT [FK_CompetitionParticipants_Competition] FOREIGN KEY ([CompetitionId]) REFERENCES [competition].[Competitions] ([CompetitionId]);

ALTER TABLE [competition].[CompetitionParticipants] ADD CONSTRAINT [FK_CompetitionParticipants_User] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([UserId]);

ALTER TABLE [competition].[Competitions] ADD CONSTRAINT [FK_Competitions_ApprovedByUser] FOREIGN KEY ([ApprovedByUserId]) REFERENCES [auth].[Users] ([UserId]);

ALTER TABLE [competition].[Competitions] ADD CONSTRAINT [FK_Competitions_CreatedByUser] FOREIGN KEY ([CreatedByUserId]) REFERENCES [auth].[Users] ([UserId]);

ALTER TABLE [competition].[Competitions] ADD CONSTRAINT [FK_Competitions_MentorReviewRequestedByUser] FOREIGN KEY ([MentorReviewRequestedByUserId]) REFERENCES [auth].[Users] ([UserId]);

ALTER TABLE [competition].[Competitions] ADD CONSTRAINT [FK_Competitions_MentorReviewedByUser] FOREIGN KEY ([MentorReviewedByUserId]) REFERENCES [auth].[Users] ([UserId]);

ALTER TABLE [competition].[Competitions] ADD CONSTRAINT [FK_Competitions_PausedByUser] FOREIGN KEY ([PausedByUserId]) REFERENCES [auth].[Users] ([UserId]);

ALTER TABLE [competition].[Competitions] ADD CONSTRAINT [FK_Competitions_UpdatedByUser] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [auth].[Users] ([UserId]);

ALTER TABLE [competition].[Competitions] ADD CONSTRAINT [FK_Competitions_Banner] FOREIGN KEY ([BannerId]) REFERENCES [content].[Media] ([MediaId]);

GO

CREATE OR ALTER VIEW [competition].[vw_SubmissionRanking]
AS
WITH [ActiveLikes] AS
(
    SELECT
        [sl].[SubmissionId],
        COUNT_BIG(*) AS [ActiveLikeCount]
    FROM [engagement].[SubmissionLikes] AS [sl]
    WHERE [sl].[IsActive] = 1
    GROUP BY [sl].[SubmissionId]
),
[LatestValidVersions] AS
(
    SELECT
        [sv].[SubmissionId],
        MAX([sv].[SubmittedAt]) AS [LatestSubmittedAt]
    FROM [competition].[SubmissionVersions] AS [sv]
    WHERE [sv].[IsValid] = 1
    GROUP BY [sv].[SubmissionId]
),
[CompetitionLikeStats] AS
(
    SELECT
        [s].[CompetitionId],
        MAX(COALESCE([al].[ActiveLikeCount], 0)) AS [MaxLikeCount]
    FROM [competition].[Submissions] AS [s]
    LEFT JOIN [ActiveLikes] AS [al]
        ON [al].[SubmissionId] = [s].[SubmissionId]
    GROUP BY [s].[CompetitionId]
)
SELECT
    [c].[CompetitionId],
    [c].[CompetitionCode],
    [s].[SubmissionId],
    [s].[OwnerTypeCode],
    [s].[ParticipantId],
    [s].[TeamId],
    COALESCE([t].[TeamName], [ownerUser].[FullName], [ownerUser].[Email]) AS [OwnerDisplayName],
    [os].[OfficialScoreId],
    [os].[OrganizerNormalizedScore] AS [StoredOrganizerNormalizedScore],
    [os].[LikeCount] AS [StoredLikeCount],
    [os].[LikeNormalizedScore] AS [StoredLikeNormalizedScore],
    [os].[FinalScore] AS [StoredFinalScore],
    COALESCE([al].[ActiveLikeCount], 0) AS [ActiveLikeCount],
    CASE
        WHEN COALESCE([cls].[MaxLikeCount], 0) = 0 THEN CAST(0.00 AS decimal(9,2))
        ELSE CAST(COALESCE([al].[ActiveLikeCount], 0) * 100.0 / [cls].[MaxLikeCount] AS decimal(9,2))
    END AS [CalculatedLikeNormalizedScore],
    CASE [c].[EvaluationModeCode]
        WHEN 'ORGANIZER_ONLY' THEN CAST(COALESCE([os].[OrganizerNormalizedScore], 0.00) AS decimal(9,2))
        WHEN 'LIKE_ONLY' THEN CAST(
            CASE
                WHEN COALESCE([cls].[MaxLikeCount], 0) = 0 THEN 0.00
                ELSE COALESCE([al].[ActiveLikeCount], 0) * 100.0 / [cls].[MaxLikeCount]
            END
            AS decimal(9,2)
        )
        ELSE CAST(
            (COALESCE([os].[OrganizerNormalizedScore], 0.00) * [c].[OrganizerWeightPct] / 100.0)
            + (
                CASE
                    WHEN COALESCE([cls].[MaxLikeCount], 0) = 0 THEN 0.00
                    ELSE COALESCE([al].[ActiveLikeCount], 0) * 100.0 / [cls].[MaxLikeCount]
                END * [c].[LikeWeightPct] / 100.0
            )
            AS decimal(9,2)
        )
    END AS [CalculatedFinalScore],
    [lv].[LatestSubmittedAt],
    ROW_NUMBER() OVER
    (
        PARTITION BY [c].[CompetitionId]
        ORDER BY
            CASE [c].[EvaluationModeCode]
                WHEN 'ORGANIZER_ONLY' THEN CAST(COALESCE([os].[OrganizerNormalizedScore], 0.00) AS decimal(9,2))
                WHEN 'LIKE_ONLY' THEN CAST(
                    CASE
                        WHEN COALESCE([cls].[MaxLikeCount], 0) = 0 THEN 0.00
                        ELSE COALESCE([al].[ActiveLikeCount], 0) * 100.0 / [cls].[MaxLikeCount]
                    END
                    AS decimal(9,2)
                )
                ELSE CAST(
                    (COALESCE([os].[OrganizerNormalizedScore], 0.00) * [c].[OrganizerWeightPct] / 100.0)
                    + (
                        CASE
                            WHEN COALESCE([cls].[MaxLikeCount], 0) = 0 THEN 0.00
                            ELSE COALESCE([al].[ActiveLikeCount], 0) * 100.0 / [cls].[MaxLikeCount]
                        END * [c].[LikeWeightPct] / 100.0
                    )
                    AS decimal(9,2)
                )
            END DESC,
            COALESCE([os].[OrganizerNormalizedScore], 0.00) DESC,
            COALESCE([al].[ActiveLikeCount], 0) DESC,
            [lv].[LatestSubmittedAt] ASC,
            [s].[SubmissionId] ASC
    ) AS [CalculatedRank]
FROM [competition].[Competitions] AS [c]
INNER JOIN [competition].[Submissions] AS [s]
    ON [s].[CompetitionId] = [c].[CompetitionId]
LEFT JOIN [competition].[CompetitionParticipants] AS [cp]
    ON [cp].[ParticipantId] = [s].[ParticipantId]
LEFT JOIN [auth].[Users] AS [ownerUser]
    ON [ownerUser].[UserId] = [cp].[UserId]
LEFT JOIN [competition].[Teams] AS [t]
    ON [t].[TeamId] = [s].[TeamId]
LEFT JOIN [competition].[OfficialScores] AS [os]
    ON [os].[SubmissionId] = [s].[SubmissionId]
LEFT JOIN [ActiveLikes] AS [al]
    ON [al].[SubmissionId] = [s].[SubmissionId]
LEFT JOIN [CompetitionLikeStats] AS [cls]
    ON [cls].[CompetitionId] = [c].[CompetitionId]
LEFT JOIN [LatestValidVersions] AS [lv]
    ON [lv].[SubmissionId] = [s].[SubmissionId];
GO

DECLARE @AdminRoleId uniqueidentifier = '00000000-0000-0000-0000-000000000001';
DECLARE @MemberRoleId uniqueidentifier = '00000000-0000-0000-0000-000000000004';
DECLARE @SeedAdminUserId uniqueidentifier = '11000000-0000-0000-0000-000000000001';
DECLARE @SeedAdminEmail nvarchar(320) = N'ducldhe173349@fpt.edu.vn';
DECLARE @SeedAdminGoogleSub nvarchar(128) = N'112638834426519206448';
DECLARE @ResolvedSeedAdminUserId uniqueidentifier;

IF NOT EXISTS (
    SELECT 1
    FROM [auth].[SystemRoles]
    WHERE [RoleCode] = 'ADMIN'
)
BEGIN
    INSERT INTO [auth].[SystemRoles] ([RoleId], [RoleCode], [RoleName], [IsAssignable], [CreatedAt])
    VALUES (@AdminRoleId, 'ADMIN', N'Admin', CAST(0 AS bit), SYSUTCDATETIME());
END;

IF NOT EXISTS (
    SELECT 1
    FROM [auth].[SystemRoles]
    WHERE [RoleCode] = 'MEMBER'
)
BEGIN
    INSERT INTO [auth].[SystemRoles] ([RoleId], [RoleCode], [RoleName], [IsAssignable], [CreatedAt])
    VALUES (@MemberRoleId, 'MEMBER', N'Member', CAST(1 AS bit), SYSUTCDATETIME());
END;

IF NOT EXISTS (
    SELECT 1
    FROM [auth].[Users]
    WHERE [Email] = @SeedAdminEmail
)
BEGIN
    INSERT INTO [auth].[Users] (
        [UserId],
        [Email],
        [FullName],
        [AvatarUrl],
        [Status],
        [Contact],
        [GoogleSub],
        [CreatedAt]
    )
    VALUES (
        @SeedAdminUserId,
        @SeedAdminEmail,
        NULL,
        NULL,
        N'ACTIVE',
        NULL,
        @SeedAdminGoogleSub,
        SYSUTCDATETIME()
    );
END;

SELECT @ResolvedSeedAdminUserId = [UserId]
FROM [auth].[Users]
WHERE [Email] = @SeedAdminEmail;

IF @ResolvedSeedAdminUserId IS NOT NULL
   AND NOT EXISTS (
       SELECT 1
       FROM [auth].[UserSystemRoles]
       WHERE [UserId] = @ResolvedSeedAdminUserId
         AND [RoleId] = @AdminRoleId
   )
BEGIN
    INSERT INTO [auth].[UserSystemRoles] (
        [UserSystemRoleId],
        [UserId],
        [RoleId],
        [GrantedAt],
        [GrantedByUserId],
        [IsActive]
    )
    VALUES (
        NEWID(),
        @ResolvedSeedAdminUserId,
        @AdminRoleId,
        SYSUTCDATETIME(),
        NULL,
        CAST(1 AS bit)
    );
END;

IF @ResolvedSeedAdminUserId IS NOT NULL
   AND NOT EXISTS (
       SELECT 1
       FROM [auth].[UserSystemRoles]
       WHERE [UserId] = @ResolvedSeedAdminUserId
         AND [RoleId] = @MemberRoleId
   )
BEGIN
    INSERT INTO [auth].[UserSystemRoles] (
        [UserSystemRoleId],
        [UserId],
        [RoleId],
        [GrantedAt],
        [GrantedByUserId],
        [IsActive]
    )
    VALUES (
        NEWID(),
        @ResolvedSeedAdminUserId,
        @MemberRoleId,
        SYSUTCDATETIME(),
        NULL,
        CAST(1 AS bit)
    );
END;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260429163704_InitialCreate', N'9.0.1');

COMMIT;
GO

