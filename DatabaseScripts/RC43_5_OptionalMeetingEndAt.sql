SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'[Meetings]', N'U') IS NOT NULL
   AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[Meetings]') AND name = N'EndAt' AND is_nullable = 0)
BEGIN
    ALTER TABLE [Meetings] ALTER COLUMN [EndAt] datetime2 NULL;
END;
COMMIT TRANSACTION;
