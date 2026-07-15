IF OBJECT_ID(N'[SmsMessageLogs]', N'U') IS NULL
BEGIN
    CREATE TABLE [SmsMessageLogs] (
        [Id] int NOT NULL IDENTITY,
        [RecipientMobile] nvarchar(20) NOT NULL,
        [MessageText] nvarchar(max) NOT NULL,
        [MessageType] nvarchar(80) NOT NULL,
        [Provider] nvarchar(80) NOT NULL,
        [Status] nvarchar(80) NOT NULL,
        [ProviderStatusCode] nvarchar(50) NULL,
        [ProviderMessageId] nvarchar(100) NULL,
        [ProviderResponse] nvarchar(max) NULL,
        [ErrorMessage] nvarchar(max) NULL,
        [EntityName] nvarchar(100) NULL,
        [EntityId] int NULL,
        [PatientId] int NULL,
        [CreatedByUserId] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        [SentAt] datetime2 NULL,
        CONSTRAINT [PK_SmsMessageLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SmsMessageLogs_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SmsMessageLogs_AppUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_SmsMessageLogs_CreatedAt] ON [SmsMessageLogs] ([CreatedAt]);
    CREATE INDEX [IX_SmsMessageLogs_EntityName_EntityId] ON [SmsMessageLogs] ([EntityName], [EntityId]);
    CREATE INDEX [IX_SmsMessageLogs_PatientId] ON [SmsMessageLogs] ([PatientId]);
    CREATE INDEX [IX_SmsMessageLogs_CreatedByUserId] ON [SmsMessageLogs] ([CreatedByUserId]);
END

IF OBJECT_ID(N'[SmsTemplates]', N'U') IS NULL
BEGIN
    CREATE TABLE [SmsTemplates] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(80) NOT NULL,
        [Title] nvarchar(120) NOT NULL,
        [MessageType] nvarchar(80) NOT NULL,
        [Body] nvarchar(max) NOT NULL,
        [ProviderPatternCode] nvarchar(100) NULL,
        [UsePattern] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SmsTemplates] PRIMARY KEY ([Id])
    );
    CREATE UNIQUE INDEX [IX_SmsTemplates_Code] ON [SmsTemplates] ([Code]);
END

IF OBJECT_ID(N'[SmsTemplates]', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [SmsTemplates] WHERE [Code] = N'PrescriptionTrackingCode')
BEGIN
    INSERT INTO [SmsTemplates] ([Code], [Title], [MessageType], [Body], [ProviderPatternCode], [UsePattern], [IsActive], [CreatedAt])
    VALUES (N'PrescriptionTrackingCode', N'ارسال کد رهگیری نسخه', N'کد رهگیری نسخه', N'بیمار گرامی، نسخه شما در سامانه ثبت شد. کد رهگیری نسخه: {{TrackingCode}} - نیکان سلامت', NULL, 0, 1, GETDATE());
END

IF OBJECT_ID(N'[SmsTemplates]', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [SmsTemplates] WHERE [Code] = N'PublicPrescriptionRequestReceived')
BEGIN
    INSERT INTO [SmsTemplates] ([Code], [Title], [MessageType], [Body], [ProviderPatternCode], [UsePattern], [IsActive], [CreatedAt])
    VALUES (N'PublicPrescriptionRequestReceived', N'ثبت درخواست عمومی نسخه', N'ثبت درخواست عمومی نسخه', N'درخواست نسخه شما در نیکان سلامت ثبت شد. کد پیگیری: {{RequestCode}}', NULL, 0, 1, GETDATE());
END
