IF OBJECT_ID(N'[ActivityLogs]', N'U') IS NULL
BEGIN
    CREATE TABLE [ActivityLogs] (
        [Id] int NOT NULL IDENTITY,
        [PatientId] int NULL,
        [AppUserId] int NULL,
        [ActionType] nvarchar(100) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [EntityName] nvarchar(100) NULL,
        [EntityId] int NULL,
        [IpAddress] nvarchar(100) NULL,
        [RequestPath] nvarchar(512) NULL,
        [HttpMethod] nvarchar(20) NULL,
        [UserAgent] nvarchar(512) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ActivityLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ActivityLogs_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ActivityLogs_AppUsers_AppUserId] FOREIGN KEY ([AppUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_ActivityLogs_PatientId] ON [ActivityLogs] ([PatientId]);
    CREATE INDEX [IX_ActivityLogs_AppUserId] ON [ActivityLogs] ([AppUserId]);
END

IF OBJECT_ID(N'[ActivityLogs]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('ActivityLogs', 'IpAddress') IS NULL
        ALTER TABLE [ActivityLogs] ADD [IpAddress] nvarchar(100) NULL;
    IF COL_LENGTH('ActivityLogs', 'RequestPath') IS NULL
        ALTER TABLE [ActivityLogs] ADD [RequestPath] nvarchar(512) NULL;
    IF COL_LENGTH('ActivityLogs', 'HttpMethod') IS NULL
        ALTER TABLE [ActivityLogs] ADD [HttpMethod] nvarchar(20) NULL;
    IF COL_LENGTH('ActivityLogs', 'UserAgent') IS NULL
        ALTER TABLE [ActivityLogs] ADD [UserAgent] nvarchar(512) NULL;
END


-- v0.9.40 AuditLogDatabaseIndexFix
IF OBJECT_ID(N'[ActivityLogs]', N'U') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[ActivityLogs]') AND name = N'EntityName' AND max_length = -1)
        ALTER TABLE [ActivityLogs] ALTER COLUMN [EntityName] nvarchar(100) NULL;
    IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[ActivityLogs]') AND name = N'ActionType' AND max_length = -1)
        ALTER TABLE [ActivityLogs] ALTER COLUMN [ActionType] nvarchar(100) NOT NULL;
    IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[ActivityLogs]') AND name = N'IpAddress' AND max_length = -1)
        ALTER TABLE [ActivityLogs] ALTER COLUMN [IpAddress] nvarchar(100) NULL;
    IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[ActivityLogs]') AND name = N'UserAgent' AND max_length = -1)
        ALTER TABLE [ActivityLogs] ALTER COLUMN [UserAgent] nvarchar(512) NULL;
    IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[ActivityLogs]') AND name = N'RequestPath' AND max_length = -1)
        ALTER TABLE [ActivityLogs] ALTER COLUMN [RequestPath] nvarchar(512) NULL;
    IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[ActivityLogs]') AND name = N'HttpMethod' AND max_length = -1)
        ALTER TABLE [ActivityLogs] ALTER COLUMN [HttpMethod] nvarchar(20) NULL;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ActivityLogs_CreatedAt' AND object_id = OBJECT_ID(N'[ActivityLogs]'))
        CREATE INDEX [IX_ActivityLogs_CreatedAt] ON [ActivityLogs] ([CreatedAt]);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ActivityLogs_EntityName_EntityId' AND object_id = OBJECT_ID(N'[ActivityLogs]'))
        CREATE INDEX [IX_ActivityLogs_EntityName_EntityId] ON [ActivityLogs] ([EntityName], [EntityId]);
END
