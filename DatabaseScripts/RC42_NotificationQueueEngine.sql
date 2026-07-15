SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'[NotificationQueueItems]', N'U') IS NULL
BEGIN
    CREATE TABLE [NotificationQueueItems](
        [Id] bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [UserId] int NULL,
        [MobileSnapshot] nvarchar(30) NULL,
        [Title] nvarchar(250) NOT NULL,
        [Message] nvarchar(2000) NOT NULL,
        [Priority] nvarchar(30) NOT NULL CONSTRAINT [DF_NotificationQueueItems_Priority] DEFAULT(N'عادی'),
        [Url] nvarchar(1000) NULL,
        [SendInApp] bit NOT NULL,
        [SendSms] bit NOT NULL,
        [SendAt] datetime2 NOT NULL,
        [NextAttemptAt] datetime2 NULL,
        [Status] nvarchar(30) NOT NULL,
        [RetryCount] int NOT NULL CONSTRAINT [DF_NotificationQueueItems_RetryCount] DEFAULT(0),
        [MaxRetryCount] int NOT NULL CONSTRAINT [DF_NotificationQueueItems_MaxRetryCount] DEFAULT(3),
        [LastError] nvarchar(2000) NULL,
        [EntityName] nvarchar(100) NULL,
        [EntityId] int NULL,
        [DeduplicationKey] nvarchar(220) NOT NULL,
        [CreatedByUserId] int NULL,
        [SmsMessageLogId] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ProcessingStartedAt] datetime2 NULL,
        [CompletedAt] datetime2 NULL,
        [FailedAt] datetime2 NULL,
        CONSTRAINT [FK_NotificationQueueItems_User] FOREIGN KEY([UserId]) REFERENCES [AppUsers]([Id]),
        CONSTRAINT [FK_NotificationQueueItems_CreatedBy] FOREIGN KEY([CreatedByUserId]) REFERENCES [AppUsers]([Id]),
        CONSTRAINT [FK_NotificationQueueItems_SmsLog] FOREIGN KEY([SmsMessageLogId]) REFERENCES [SmsMessageLogs]([Id]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_NotificationQueueItems_DeduplicationKey' AND object_id=OBJECT_ID(N'[NotificationQueueItems]'))
    CREATE UNIQUE INDEX [UX_NotificationQueueItems_DeduplicationKey] ON [NotificationQueueItems]([DeduplicationKey]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_NotificationQueueItems_Status_SendAt_NextAttemptAt' AND object_id=OBJECT_ID(N'[NotificationQueueItems]'))
    CREATE INDEX [IX_NotificationQueueItems_Status_SendAt_NextAttemptAt] ON [NotificationQueueItems]([Status],[SendAt],[NextAttemptAt]);

COMMIT TRANSACTION;
