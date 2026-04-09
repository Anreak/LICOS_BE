/*
============================================================================
  LICOS Database Migration Script
  From: TaiNA branch schema (old)
  To:   main branch schema (new)
  
  Date: 2026-04-07
  
  CHANGES:
  1. [auth].[Users]        - Add TimeZoneId, TimeZoneUpdatedAt columns
  2. [competition].[Competitions] - Add FundingSourceCode, TotalBudgetVnd,
                                     MentorReviewStatusCode, MentorReviewRequestedAt,
                                     MentorReviewRequestedByUserId, MentorReviewedAt,
                                     MentorReviewedByUserId, MentorReviewNote columns
                                   - Add FK constraints for MentorReview user references
  
  NOTE: TeamMember.State default value change is C# only, no DB change needed.
  NOTE: Run this script on the TaiNA database BEFORE deploying main branch code.
============================================================================
*/

SET XACT_ABORT ON;
BEGIN TRANSACTION;

PRINT N'=== Starting migration from TaiNA schema to main schema ===';

-- ============================================================================
-- 1. [auth].[Users] - Add TimeZoneId and TimeZoneUpdatedAt
-- ============================================================================
PRINT N'[1/4] Updating [auth].[Users] table...';

IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_SCHEMA = 'auth' AND TABLE_NAME = 'Users' AND COLUMN_NAME = 'TimeZoneId'
)
BEGIN
    ALTER TABLE [auth].[Users]
        ADD [TimeZoneId] NVARCHAR(64) NULL;
    PRINT N'  + Added column [TimeZoneId]';
END
ELSE
    PRINT N'  ~ Column [TimeZoneId] already exists, skipping.';

IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_SCHEMA = 'auth' AND TABLE_NAME = 'Users' AND COLUMN_NAME = 'TimeZoneUpdatedAt'
)
BEGIN
    ALTER TABLE [auth].[Users]
        ADD [TimeZoneUpdatedAt] DATETIME2(0) NULL;
    PRINT N'  + Added column [TimeZoneUpdatedAt]';
END
ELSE
    PRINT N'  ~ Column [TimeZoneUpdatedAt] already exists, skipping.';


-- ============================================================================
-- 2. [competition].[Competitions] - Add FundingSource & Budget columns
-- ============================================================================
PRINT N'[2/4] Updating [competition].[Competitions] table - FundingSource & Budget...';

IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_SCHEMA = 'competition' AND TABLE_NAME = 'Competitions' AND COLUMN_NAME = 'FundingSourceCode'
)
BEGIN
    ALTER TABLE [competition].[Competitions]
        ADD [FundingSourceCode] VARCHAR(16) NOT NULL 
            CONSTRAINT [DF_Competitions_FundingSourceCode] DEFAULT ('LAB');
    PRINT N'  + Added column [FundingSourceCode] with DEFAULT ''LAB''';
END
ELSE
    PRINT N'  ~ Column [FundingSourceCode] already exists, skipping.';

IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_SCHEMA = 'competition' AND TABLE_NAME = 'Competitions' AND COLUMN_NAME = 'TotalBudgetVnd'
)
BEGIN
    ALTER TABLE [competition].[Competitions]
        ADD [TotalBudgetVnd] DECIMAL(18, 2) NOT NULL 
            CONSTRAINT [DF_Competitions_TotalBudgetVnd] DEFAULT (0);
    PRINT N'  + Added column [TotalBudgetVnd] with DEFAULT 0';
END
ELSE
    PRINT N'  ~ Column [TotalBudgetVnd] already exists, skipping.';


-- ============================================================================
-- 3. [competition].[Competitions] - Add MentorReview columns & FKs
-- ============================================================================
PRINT N'[3/4] Updating [competition].[Competitions] table - MentorReview fields...';

IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_SCHEMA = 'competition' AND TABLE_NAME = 'Competitions' AND COLUMN_NAME = 'MentorReviewStatusCode'
)
BEGIN
    ALTER TABLE [competition].[Competitions]
        ADD [MentorReviewStatusCode] VARCHAR(16) NOT NULL 
            CONSTRAINT [DF_Competitions_MentorReviewStatusCode] DEFAULT ('NOT_REQUESTED');
    PRINT N'  + Added column [MentorReviewStatusCode] with DEFAULT ''NOT_REQUESTED''';
END
ELSE
    PRINT N'  ~ Column [MentorReviewStatusCode] already exists, skipping.';

IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_SCHEMA = 'competition' AND TABLE_NAME = 'Competitions' AND COLUMN_NAME = 'MentorReviewRequestedAt'
)
BEGIN
    ALTER TABLE [competition].[Competitions]
        ADD [MentorReviewRequestedAt] DATETIME2(0) NULL;
    PRINT N'  + Added column [MentorReviewRequestedAt]';
END
ELSE
    PRINT N'  ~ Column [MentorReviewRequestedAt] already exists, skipping.';

IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_SCHEMA = 'competition' AND TABLE_NAME = 'Competitions' AND COLUMN_NAME = 'MentorReviewRequestedByUserId'
)
BEGIN
    ALTER TABLE [competition].[Competitions]
        ADD [MentorReviewRequestedByUserId] UNIQUEIDENTIFIER NULL;
    PRINT N'  + Added column [MentorReviewRequestedByUserId]';
END
ELSE
    PRINT N'  ~ Column [MentorReviewRequestedByUserId] already exists, skipping.';

IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_SCHEMA = 'competition' AND TABLE_NAME = 'Competitions' AND COLUMN_NAME = 'MentorReviewedAt'
)
BEGIN
    ALTER TABLE [competition].[Competitions]
        ADD [MentorReviewedAt] DATETIME2(0) NULL;
    PRINT N'  + Added column [MentorReviewedAt]';
END
ELSE
    PRINT N'  ~ Column [MentorReviewedAt] already exists, skipping.';

IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_SCHEMA = 'competition' AND TABLE_NAME = 'Competitions' AND COLUMN_NAME = 'MentorReviewedByUserId'
)
BEGIN
    ALTER TABLE [competition].[Competitions]
        ADD [MentorReviewedByUserId] UNIQUEIDENTIFIER NULL;
    PRINT N'  + Added column [MentorReviewedByUserId]';
END
ELSE
    PRINT N'  ~ Column [MentorReviewedByUserId] already exists, skipping.';

IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_SCHEMA = 'competition' AND TABLE_NAME = 'Competitions' AND COLUMN_NAME = 'MentorReviewNote'
)
BEGIN
    ALTER TABLE [competition].[Competitions]
        ADD [MentorReviewNote] NVARCHAR(1000) NULL;
    PRINT N'  + Added column [MentorReviewNote]';
END
ELSE
    PRINT N'  ~ Column [MentorReviewNote] already exists, skipping.';


-- ============================================================================
-- 4. Add Foreign Key constraints for MentorReview user references
-- ============================================================================
PRINT N'[4/4] Adding Foreign Key constraints for MentorReview...';

IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys 
    WHERE name = 'FK_Competitions_MentorReviewRequestedByUser'
)
BEGIN
    ALTER TABLE [competition].[Competitions]
        ADD CONSTRAINT [FK_Competitions_MentorReviewRequestedByUser]
        FOREIGN KEY ([MentorReviewRequestedByUserId])
        REFERENCES [auth].[Users] ([UserId]);
    PRINT N'  + Added FK [FK_Competitions_MentorReviewRequestedByUser]';
END
ELSE
    PRINT N'  ~ FK [FK_Competitions_MentorReviewRequestedByUser] already exists, skipping.';

IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys 
    WHERE name = 'FK_Competitions_MentorReviewedByUser'
)
BEGIN
    ALTER TABLE [competition].[Competitions]
        ADD CONSTRAINT [FK_Competitions_MentorReviewedByUser]
        FOREIGN KEY ([MentorReviewedByUserId])
        REFERENCES [auth].[Users] ([UserId]);
    PRINT N'  + Added FK [FK_Competitions_MentorReviewedByUser]';
END
ELSE
    PRINT N'  ~ FK [FK_Competitions_MentorReviewedByUser] already exists, skipping.';


-- ============================================================================
-- Verification: List the newly added columns
-- ============================================================================
PRINT N'';
PRINT N'=== Verification: Checking new columns exist ===';

SELECT 
    TABLE_SCHEMA + '.' + TABLE_NAME AS [Table],
    COLUMN_NAME AS [Column],
    DATA_TYPE + ISNULL('(' + 
        CASE 
            WHEN CHARACTER_MAXIMUM_LENGTH IS NOT NULL THEN CAST(CHARACTER_MAXIMUM_LENGTH AS VARCHAR)
            WHEN NUMERIC_PRECISION IS NOT NULL THEN CAST(NUMERIC_PRECISION AS VARCHAR) + ',' + CAST(NUMERIC_SCALE AS VARCHAR)
            WHEN DATETIME_PRECISION IS NOT NULL AND DATA_TYPE LIKE 'datetime%' THEN CAST(DATETIME_PRECISION AS VARCHAR)
            ELSE NULL 
        END + ')', '') AS [DataType],
    CASE IS_NULLABLE WHEN 'YES' THEN 'NULL' ELSE 'NOT NULL' END AS [Nullable],
    COLUMN_DEFAULT AS [Default]
FROM INFORMATION_SCHEMA.COLUMNS
WHERE 
    (TABLE_SCHEMA = 'auth' AND TABLE_NAME = 'Users' AND COLUMN_NAME IN ('TimeZoneId', 'TimeZoneUpdatedAt'))
    OR
    (TABLE_SCHEMA = 'competition' AND TABLE_NAME = 'Competitions' AND COLUMN_NAME IN (
        'FundingSourceCode', 'TotalBudgetVnd',
        'MentorReviewStatusCode', 'MentorReviewRequestedAt', 
        'MentorReviewRequestedByUserId', 'MentorReviewedAt',
        'MentorReviewedByUserId', 'MentorReviewNote'
    ))
ORDER BY TABLE_SCHEMA, TABLE_NAME, COLUMN_NAME;

PRINT N'';
PRINT N'=== Migration completed successfully! ===';

COMMIT TRANSACTION;
GO
