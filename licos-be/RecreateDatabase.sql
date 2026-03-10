USE master;
GO

IF EXISTS (SELECT name FROM sys.databases WHERE name = N'LICOS_DB')
BEGIN
    ALTER DATABASE [LICOS_DB] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [LICOS_DB];
END
GO

CREATE DATABASE [LICOS_DB];
GO

USE [LICOS_DB];
GO
SET QUOTED_IDENTIFIER ON;
GO
CREATE TABLE [CompetitionStaffRole] (
    [StaffRoleID] int NOT NULL IDENTITY,
    [RoleName] nvarchar(50) NULL,
    CONSTRAINT [PK__Competit__10792D71AAB32D3A] PRIMARY KEY ([StaffRoleID])
);
GO


CREATE TABLE [SystemRole] (
    [RoleID] int NOT NULL IDENTITY,
    [RoleName] nvarchar(50) NOT NULL,
    [Description] nvarchar(255) NULL,
    CONSTRAINT [PK__SystemRo__8AFACE3A8A2D12DB] PRIMARY KEY ([RoleID])
);
GO


CREATE TABLE [User] (
    [UserID] uniqueidentifier NOT NULL DEFAULT ((newid())),
    [Email] nvarchar(255) NOT NULL,
    [FullName] nvarchar(100) NOT NULL,
    [AvatarURL] nvarchar(500) NULL,
    [PhoneNumber] nvarchar(20) NULL,
    [Status] nvarchar(20) NULL DEFAULT N'Active',
    [CreatedAt] datetime2 NULL DEFAULT ((getdate())),
    [GoogleSub] nvarchar(128) NULL,
    [Role] nvarchar(30) NOT NULL DEFAULT N'Member',
    CONSTRAINT [PK__User__1788CCACC61D0B36] PRIMARY KEY ([UserID])
);
GO


CREATE TABLE [Competition] (
    [CompetitionID] uniqueidentifier NOT NULL DEFAULT ((newid())),
    [OrganizerID] uniqueidentifier NULL,
    [Title] nvarchar(200) NOT NULL,
    [Description] nvarchar(max) NULL,
    [Status] nvarchar(20) NULL DEFAULT N'Draft',
    [IsTeamOnly] bit NULL DEFAULT CAST(0 AS bit),
    [MinTeamSize] int NULL DEFAULT 1,
    [MaxTeamSize] int NULL DEFAULT 1,
    [MaxTeams] int NULL,
    [RegistrationDeadline] datetime2 NULL,
    [StartDate] datetime2 NULL,
    [EndDate] datetime2 NULL,
    [CreatedAt] datetime2 NULL DEFAULT ((getdate())),
    CONSTRAINT [PK__Competit__8F32F4F360A42A78] PRIMARY KEY ([CompetitionID]),
    CONSTRAINT [FK__Competiti__Organ__7A672E12] FOREIGN KEY ([OrganizerID]) REFERENCES [User] ([UserID])
);
GO


CREATE TABLE [Notification] (
    [NotificationID] uniqueidentifier NOT NULL DEFAULT ((newid())),
    [ReceiverID] uniqueidentifier NULL,
    [Title] nvarchar(200) NULL,
    [Message] nvarchar(max) NULL,
    [IsRead] bit NULL DEFAULT CAST(0 AS bit),
    [Type] nvarchar(50) NULL,
    [CreatedAt] datetime2 NULL DEFAULT ((getdate())),
    CONSTRAINT [PK__Notifica__20CF2E3266747AC4] PRIMARY KEY ([NotificationID]),
    CONSTRAINT [FK__Notificat__Recei__04E4BC85] FOREIGN KEY ([ReceiverID]) REFERENCES [User] ([UserID])
);
GO


CREATE TABLE [SystemConfig] (
    [ConfigKey] nvarchar(50) NOT NULL,
    [ConfigValue] nvarchar(max) NULL,
    [UpdatedBy] uniqueidentifier NULL,
    [UpdatedAt] datetime2 NULL DEFAULT ((getdate())),
    CONSTRAINT [PK__SystemCo__4A3067858BA9AE02] PRIMARY KEY ([ConfigKey]),
    CONSTRAINT [FK__SystemCon__Updat__0F624AF8] FOREIGN KEY ([UpdatedBy]) REFERENCES [User] ([UserID])
);
GO


CREATE TABLE [UserSystemRole] (
    [UserID] uniqueidentifier NOT NULL,
    [RoleID] int NOT NULL,
    [AssignedAt] datetime2 NULL DEFAULT ((getdate())),
    CONSTRAINT [PK__UserSyst__AF27604FB67F12CF] PRIMARY KEY ([UserID], [RoleID]),
    CONSTRAINT [FK__UserSyste__RoleI__1332DBDC] FOREIGN KEY ([RoleID]) REFERENCES [SystemRole] ([RoleID]),
    CONSTRAINT [FK__UserSyste__UserI__14270015] FOREIGN KEY ([UserID]) REFERENCES [User] ([UserID])
);
GO


CREATE TABLE [AiContent] (
    [ContentID] uniqueidentifier NOT NULL DEFAULT ((newid())),
    [CompetitionID] uniqueidentifier NULL,
    [PromptUsed] nvarchar(max) NULL,
    [GeneratedOutput] nvarchar(max) NULL,
    [Type] nvarchar(20) NULL,
    [CreatedAt] datetime2 NULL DEFAULT ((getdate())),
    CONSTRAINT [PK__AiConten__2907A87EF7C4F82A] PRIMARY KEY ([ContentID]),
    CONSTRAINT [FK__AiContent__Compe__778AC167] FOREIGN KEY ([CompetitionID]) REFERENCES [Competition] ([CompetitionID])
);
GO


CREATE TABLE [CertificateTemplate] (
    [TemplateID] uniqueidentifier NOT NULL DEFAULT ((newid())),
    [CompetitionID] uniqueidentifier NULL,
    [BackgroundURL] nvarchar(500) NULL,
    [CreatedAt] datetime2 NULL DEFAULT ((getdate())),
    CONSTRAINT [PK__Certific__F87ADD07322EDF7D] PRIMARY KEY ([TemplateID]),
    CONSTRAINT [FK__Certifica__Compe__787EE5A0] FOREIGN KEY ([CompetitionID]) REFERENCES [Competition] ([CompetitionID])
);
GO


CREATE TABLE [CompetitionMedia] (
    [MediaID] uniqueidentifier NOT NULL DEFAULT ((newid())),
    [CompetitionID] uniqueidentifier NULL,
    [URL] nvarchar(500) NOT NULL,
    [Type] nvarchar(20) NOT NULL,
    [UploadedAt] datetime2 NULL DEFAULT ((getdate())),
    CONSTRAINT [PK__Competit__B2C2B5AFE5028E2E] PRIMARY KEY ([MediaID]),
    CONSTRAINT [FK__Competiti__Compe__7B5B524B] FOREIGN KEY ([CompetitionID]) REFERENCES [Competition] ([CompetitionID])
);
GO


CREATE TABLE [CompetitionRound] (
    [RoundID] uniqueidentifier NOT NULL DEFAULT ((newid())),
    [CompetitionID] uniqueidentifier NULL,
    [Title] nvarchar(100) NULL,
    [OrderIndex] int NOT NULL,
    [Description] nvarchar(max) NULL,
    [SubmissionType] nvarchar(20) NULL,
    [FileConfig] nvarchar(max) NULL,
    [StartTime] datetime2 NULL,
    [EndTime] datetime2 NULL,
    CONSTRAINT [PK__Competit__94D84E1A93580227] PRIMARY KEY ([RoundID]),
    CONSTRAINT [FK__Competiti__Compe__7C4F7684] FOREIGN KEY ([CompetitionID]) REFERENCES [Competition] ([CompetitionID])
);
GO


CREATE TABLE [CompetitionStaff] (
    [CompetitionID] uniqueidentifier NOT NULL,
    [UserID] uniqueidentifier NOT NULL,
    [StaffRoleID] int NULL,
    CONSTRAINT [PK__Competit__5E4A7839306A390D] PRIMARY KEY ([CompetitionID], [UserID]),
    CONSTRAINT [FK__Competiti__Compe__7D439ABD] FOREIGN KEY ([CompetitionID]) REFERENCES [Competition] ([CompetitionID]),
    CONSTRAINT [FK__Competiti__Staff__7E37BEF6] FOREIGN KEY ([StaffRoleID]) REFERENCES [CompetitionStaffRole] ([StaffRoleID]),
    CONSTRAINT [FK__Competiti__UserI__7F2BE32F] FOREIGN KEY ([UserID]) REFERENCES [User] ([UserID])
);
GO


CREATE TABLE [DisputeThread] (
    [ThreadID] uniqueidentifier NOT NULL DEFAULT ((newid())),
    [CompetitionID] uniqueidentifier NULL,
    [Status] nvarchar(20) NULL DEFAULT N'Open',
    [CreatedAt] datetime2 NULL DEFAULT ((getdate())),
    CONSTRAINT [PK__DisputeT__688356E471962FB0] PRIMARY KEY ([ThreadID]),
    CONSTRAINT [FK__DisputeTh__Compe__02084FDA] FOREIGN KEY ([CompetitionID]) REFERENCES [Competition] ([CompetitionID])
);
GO


CREATE TABLE [Prize] (
    [PrizeID] uniqueidentifier NOT NULL DEFAULT ((newid())),
    [CompetitionID] uniqueidentifier NULL,
    [Name] nvarchar(100) NULL,
    [Type] nvarchar(20) NULL,
    [Value] decimal(18,2) NULL,
    [Quantity] int NULL,
    [ConditionType] nvarchar(20) NULL,
    [ConditionValue] decimal(5,2) NULL,
    CONSTRAINT [PK__Prize__5C36F4BB02E753AA] PRIMARY KEY ([PrizeID]),
    CONSTRAINT [FK__Prize__Competiti__05D8E0BE] FOREIGN KEY ([CompetitionID]) REFERENCES [Competition] ([CompetitionID])
);
GO


CREATE TABLE [Team] (
    [TeamID] uniqueidentifier NOT NULL DEFAULT ((newid())),
    [CompetitionID] uniqueidentifier NULL,
    [TeamName] nvarchar(100) NOT NULL,
    [JoinCode] nvarchar(20) NULL,
    [Description] nvarchar(500) NULL,
    [Status] tinyint NULL DEFAULT CAST(0 AS tinyint),
    [CreatedAt] datetime2 NULL DEFAULT ((getdate())),
    [IsDeleted] bit NOT NULL DEFAULT CAST(0 AS bit),
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK__Team__123AE7B962C88A57] PRIMARY KEY ([TeamID]),
    CONSTRAINT [FK__Team__Competitio__10566F31] FOREIGN KEY ([CompetitionID]) REFERENCES [Competition] ([CompetitionID])
);
GO


CREATE TABLE [CertTemplateField] (
    [FieldID] uniqueidentifier NOT NULL DEFAULT ((newid())),
    [TemplateID] uniqueidentifier NULL,
    [FieldName] nvarchar(50) NULL,
    [PosX] int NULL,
    [PosY] int NULL,
    [Style] nvarchar(200) NULL,
    CONSTRAINT [PK__CertTemp__C8B6FF275353C2E7] PRIMARY KEY ([FieldID]),
    CONSTRAINT [FK__CertTempl__Templ__797309D9] FOREIGN KEY ([TemplateID]) REFERENCES [CertificateTemplate] ([TemplateID])
);
GO


CREATE TABLE [DisputeMessage] (
    [MessageID] uniqueidentifier NOT NULL DEFAULT ((newid())),
    [ThreadID] uniqueidentifier NULL,
    [SenderID] uniqueidentifier NULL,
    [Content] nvarchar(max) NULL,
    [SentAt] datetime2 NULL DEFAULT ((getdate())),
    CONSTRAINT [PK__DisputeM__C87C037C174BC212] PRIMARY KEY ([MessageID]),
    CONSTRAINT [FK__DisputeMe__Sende__00200768] FOREIGN KEY ([SenderID]) REFERENCES [User] ([UserID]),
    CONSTRAINT [FK__DisputeMe__Threa__01142BA1] FOREIGN KEY ([ThreadID]) REFERENCES [DisputeThread] ([ThreadID])
);
GO


CREATE TABLE [RoundResult] (
    [ResultID] uniqueidentifier NOT NULL DEFAULT ((newid())),
    [RoundID] uniqueidentifier NULL,
    [TeamID] uniqueidentifier NULL,
    [SubmissionURL] nvarchar(500) NULL,
    [SubmittedAt] datetime2 NULL,
    [Score] decimal(5,2) NULL,
    [Feedback] nvarchar(max) NULL,
    [RankInRound] int NULL,
    [IsQualified] bit NULL DEFAULT CAST(0 AS bit),
    [GradedBy] uniqueidentifier NULL,
    [GradedAt] datetime2 NULL,
    CONSTRAINT [PK__RoundRes__97690228A2905B04] PRIMARY KEY ([ResultID]),
    CONSTRAINT [FK__RoundResu__Grade__0C85DE4D] FOREIGN KEY ([GradedBy]) REFERENCES [User] ([UserID]),
    CONSTRAINT [FK__RoundResu__Round__0D7A0286] FOREIGN KEY ([RoundID]) REFERENCES [CompetitionRound] ([RoundID]),
    CONSTRAINT [FK__RoundResu__TeamI__0E6E26BF] FOREIGN KEY ([TeamID]) REFERENCES [Team] ([TeamID])
);
GO


CREATE TABLE [TeamInvite] (
    [InviteID] uniqueidentifier NOT NULL DEFAULT ((newid())),
    [TeamID] uniqueidentifier NOT NULL,
    [ReceiverID] uniqueidentifier NOT NULL,
    [State] tinyint NOT NULL DEFAULT CAST(0 AS tinyint),
    [InvitedAt] datetime2 NOT NULL DEFAULT ((getdate())),
    CONSTRAINT [PK_TeamInvite] PRIMARY KEY ([InviteID]),
    CONSTRAINT [FK_TeamInvite_Team] FOREIGN KEY ([TeamID]) REFERENCES [Team] ([TeamID]) ON DELETE CASCADE,
    CONSTRAINT [FK_TeamInvite_User] FOREIGN KEY ([ReceiverID]) REFERENCES [User] ([UserID]) ON DELETE CASCADE
);
GO


CREATE TABLE [TeamMember] (
    [TeamID] uniqueidentifier NOT NULL,
    [UserID] uniqueidentifier NOT NULL,
    [IsLeader] bit NULL DEFAULT CAST(0 AS bit),
    [JoinedAt] datetime2 NULL DEFAULT ((getdate())),
    [State] bit NULL DEFAULT CAST(0 AS bit),
    CONSTRAINT [PK__TeamMemb__C3426B73286DCB54] PRIMARY KEY ([TeamID], [UserID]),
    CONSTRAINT [FK__TeamMembe__TeamI__114A936A] FOREIGN KEY ([TeamID]) REFERENCES [Team] ([TeamID]),
    CONSTRAINT [FK__TeamMembe__UserI__123EB7A3] FOREIGN KEY ([UserID]) REFERENCES [User] ([UserID])
);
GO


CREATE TABLE [ResultReport] (
    [ReportID] uniqueidentifier NOT NULL DEFAULT ((newid())),
    [ResultID] uniqueidentifier NULL,
    [ReporterID] uniqueidentifier NULL,
    [Description] nvarchar(max) NULL,
    [EvidenceURL] nvarchar(500) NULL,
    [Status] nvarchar(20) NULL DEFAULT N'Pending',
    [ResolverID] uniqueidentifier NULL,
    [Response] nvarchar(max) NULL,
    [ResolvedAt] datetime2 NULL,
    [CreatedAt] datetime2 NULL DEFAULT ((getdate())),
    CONSTRAINT [PK__ResultRe__D5BD48E5EE8E7B44] PRIMARY KEY ([ReportID]),
    CONSTRAINT [FK__ResultRep__Repor__06CD04F7] FOREIGN KEY ([ReporterID]) REFERENCES [User] ([UserID]),
    CONSTRAINT [FK__ResultRep__Resol__07C12930] FOREIGN KEY ([ResolverID]) REFERENCES [User] ([UserID]),
    CONSTRAINT [FK__ResultRep__Resul__08B54D69] FOREIGN KEY ([ResultID]) REFERENCES [RoundResult] ([ResultID])
);
GO


CREATE TABLE [RewardClaim] (
    [ClaimID] uniqueidentifier NOT NULL DEFAULT ((newid())),
    [PrizeID] uniqueidentifier NULL,
    [TeamID] uniqueidentifier NULL,
    [ResultID] uniqueidentifier NULL,
    [AwardedAt] datetime2 NULL DEFAULT ((getdate())),
    CONSTRAINT [PK__RewardCl__EF2E13BBE1FBB329] PRIMARY KEY ([ClaimID]),
    CONSTRAINT [FK__RewardCla__Prize__09A971A2] FOREIGN KEY ([PrizeID]) REFERENCES [Prize] ([PrizeID]),
    CONSTRAINT [FK__RewardCla__Resul__0A9D95DB] FOREIGN KEY ([ResultID]) REFERENCES [RoundResult] ([ResultID]),
    CONSTRAINT [FK__RewardCla__TeamI__0B91BA14] FOREIGN KEY ([TeamID]) REFERENCES [Team] ([TeamID])
);
GO


CREATE TABLE [IssuedCertificate] (
    [CertID] uniqueidentifier NOT NULL DEFAULT ((newid())),
    [ClaimID] uniqueidentifier NULL,
    [UserID] uniqueidentifier NULL,
    [CertURL] nvarchar(500) NULL,
    [IssuedAt] datetime2 NULL DEFAULT ((getdate())),
    CONSTRAINT [PK__IssuedCe__E5BD38E52D287253] PRIMARY KEY ([CertID]),
    CONSTRAINT [FK__IssuedCer__Claim__02FC7413] FOREIGN KEY ([ClaimID]) REFERENCES [RewardClaim] ([ClaimID]),
    CONSTRAINT [FK__IssuedCer__UserI__03F0984C] FOREIGN KEY ([UserID]) REFERENCES [User] ([UserID])
);
GO


CREATE INDEX [IX_AiContent_CompetitionID] ON [AiContent] ([CompetitionID]);
GO


CREATE INDEX [IX_CertificateTemplate_CompetitionID] ON [CertificateTemplate] ([CompetitionID]);
GO


CREATE INDEX [IX_CertTemplateField_TemplateID] ON [CertTemplateField] ([TemplateID]);
GO


CREATE INDEX [IX_Competition_OrganizerID] ON [Competition] ([OrganizerID]);
GO


CREATE INDEX [IX_CompetitionMedia_CompetitionID] ON [CompetitionMedia] ([CompetitionID]);
GO


CREATE INDEX [IX_CompetitionRound_CompetitionID] ON [CompetitionRound] ([CompetitionID]);
GO


CREATE INDEX [IX_CompetitionStaff_StaffRoleID] ON [CompetitionStaff] ([StaffRoleID]);
GO


CREATE INDEX [IX_CompetitionStaff_UserID] ON [CompetitionStaff] ([UserID]);
GO


CREATE INDEX [IX_DisputeMessage_SenderID] ON [DisputeMessage] ([SenderID]);
GO


CREATE INDEX [IX_DisputeMessage_ThreadID] ON [DisputeMessage] ([ThreadID]);
GO


CREATE INDEX [IX_DisputeThread_CompetitionID] ON [DisputeThread] ([CompetitionID]);
GO


CREATE INDEX [IX_IssuedCertificate_ClaimID] ON [IssuedCertificate] ([ClaimID]);
GO


CREATE INDEX [IX_IssuedCertificate_UserID] ON [IssuedCertificate] ([UserID]);
GO


CREATE INDEX [IX_Notification_ReceiverID] ON [Notification] ([ReceiverID]);
GO


CREATE INDEX [IX_Prize_CompetitionID] ON [Prize] ([CompetitionID]);
GO


CREATE INDEX [IX_ResultReport_ReporterID] ON [ResultReport] ([ReporterID]);
GO


CREATE INDEX [IX_ResultReport_ResolverID] ON [ResultReport] ([ResolverID]);
GO


CREATE INDEX [IX_ResultReport_ResultID] ON [ResultReport] ([ResultID]);
GO


CREATE INDEX [IX_RewardClaim_PrizeID] ON [RewardClaim] ([PrizeID]);
GO


CREATE INDEX [IX_RewardClaim_ResultID] ON [RewardClaim] ([ResultID]);
GO


CREATE INDEX [IX_RewardClaim_TeamID] ON [RewardClaim] ([TeamID]);
GO


CREATE INDEX [IX_RoundResult_GradedBy] ON [RoundResult] ([GradedBy]);
GO


CREATE INDEX [IX_RoundResult_RoundID] ON [RoundResult] ([RoundID]);
GO


CREATE INDEX [IX_RoundResult_TeamID] ON [RoundResult] ([TeamID]);
GO


CREATE INDEX [IX_SystemConfig_UpdatedBy] ON [SystemConfig] ([UpdatedBy]);
GO


CREATE UNIQUE INDEX [UQ__SystemRo__8A2B616060370E41] ON [SystemRole] ([RoleName]);
GO


CREATE INDEX [IX_Team_CompetitionID] ON [Team] ([CompetitionID]);
GO


CREATE INDEX [IX_TeamInvite_ReceiverID] ON [TeamInvite] ([ReceiverID]);
GO


CREATE INDEX [IX_TeamInvite_TeamID] ON [TeamInvite] ([TeamID]);
GO


CREATE INDEX [IX_TeamMember_UserID] ON [TeamMember] ([UserID]);
GO


CREATE UNIQUE INDEX [UQ__User__A9D10534394DA664] ON [User] ([Email]);
GO


CREATE UNIQUE INDEX [UX_User_Email] ON [User] ([Email]);
GO


CREATE UNIQUE INDEX [UX_User_GoogleSub] ON [User] ([GoogleSub]) WHERE [GoogleSub] IS NOT NULL;
GO


CREATE INDEX [IX_UserSystemRole_RoleID] ON [UserSystemRole] ([RoleID]);
GO



