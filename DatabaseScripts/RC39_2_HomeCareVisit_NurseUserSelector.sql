IF OBJECT_ID(N'[dbo].[HomeCareVisits]', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.HomeCareVisits', 'NurseUserId') IS NULL
BEGIN
    ALTER TABLE [dbo].[HomeCareVisits] ADD [NurseUserId] int NULL;
END;
GO

IF OBJECT_ID(N'[dbo].[HomeCareVisits]', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.HomeCareVisits', 'NurseUserId') IS NOT NULL
   AND NOT EXISTS (
       SELECT 1 FROM sys.indexes
       WHERE name = N'IX_HomeCareVisits_NurseUserId'
         AND object_id = OBJECT_ID(N'[dbo].[HomeCareVisits]')
   )
BEGIN
    CREATE INDEX [IX_HomeCareVisits_NurseUserId]
        ON [dbo].[HomeCareVisits] ([NurseUserId]);
END;
GO

IF OBJECT_ID(N'[dbo].[HomeCareVisits]', N'U') IS NOT NULL
   AND OBJECT_ID(N'[dbo].[AppUsers]', N'U') IS NOT NULL
   AND COL_LENGTH('dbo.HomeCareVisits', 'NurseUserId') IS NOT NULL
   AND NOT EXISTS (
       SELECT 1 FROM sys.foreign_keys
       WHERE name = N'FK_HomeCareVisits_AppUsers_NurseUserId'
   )
BEGIN
    ALTER TABLE [dbo].[HomeCareVisits]
    ADD CONSTRAINT [FK_HomeCareVisits_AppUsers_NurseUserId]
        FOREIGN KEY ([NurseUserId]) REFERENCES [dbo].[AppUsers] ([Id])
        ON DELETE NO ACTION;
END;
GO
