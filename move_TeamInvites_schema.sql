/*
============================================================================
  LICOS Database Migration Script
  Task: Move [TeamInvites] table from [dbo] to [competition] schema
  
  Date: 2026-04-07
============================================================================
*/

SET XACT_ABORT ON;
BEGIN TRANSACTION;

PRINT N'=== Moving [TeamInvites] from dbo to competition schema ===';

-- 1. Ensure the target schema exists
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'competition')
BEGIN
    EXEC('CREATE SCHEMA [competition]');
    PRINT N'  + Created schema [competition]';
END

-- 2. Move the table if it currently exists in dbo
IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = 'TeamInvites')
BEGIN
    -- Check if the target table already exists in competition (should not happen if migration is clean)
    IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'competition' AND TABLE_NAME = 'TeamInvites')
    BEGIN
        PRINT N'  ! Warning: [competition].[TeamInvites] already exists. Skipping ALTER SCHEMA.';
    END
    ELSE
    BEGIN
        ALTER SCHEMA [competition] TRANSFER [dbo].[TeamInvites];
        PRINT N'  + Successfully moved [dbo].[TeamInvites] to [competition].[TeamInvites]';
    END
END
ELSE IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'competition' AND TABLE_NAME = 'TeamInvites')
BEGIN
    PRINT N'  ~ [TeamInvites] is already in the [competition] schema.';
END
ELSE
BEGIN
    PRINT N'  ! Error: [TeamInvites] table not found in [dbo] or [competition].';
END

PRINT N'';
PRINT N'=== Verification ===';

SELECT 
    TABLE_SCHEMA + '.' + TABLE_NAME AS [Table],
    TABLE_TYPE
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_NAME = 'TeamInvites';

PRINT N'';
PRINT N'=== Operation completed! ===';

COMMIT TRANSACTION;
GO
