
IF OBJECT_ID(N'[Meetings]',N'U') IS NULL
BEGIN
 CREATE TABLE [Meetings]([Id]int IDENTITY PRIMARY KEY,[Title]nvarchar(250) NOT NULL,[StartAt]datetime2 NOT NULL,[EndAt]datetime2 NOT NULL,[MeetingType]nvarchar(50) NOT NULL,[Priority]nvarchar(50) NOT NULL,[Location]nvarchar(300) NULL,[OnlineLink]nvarchar(500) NULL,[Description]nvarchar(2000) NULL,[CreatedByUserId]int NOT NULL,[CreatedAt]datetime2 NOT NULL,[UpdatedByUserId]int NULL,[UpdatedAt]datetime2 NULL,[IsCancelled]bit NOT NULL DEFAULT(0),[CancelledAt]datetime2 NULL,[CancelledByUserId]int NULL,[CancellationReason]nvarchar(500) NULL,[IsDeleted]bit NOT NULL DEFAULT(0),[DeletedAt]datetime2 NULL,[DeletedByUserId]int NULL,
 CONSTRAINT [FK_Meetings_CreatedBy] FOREIGN KEY([CreatedByUserId]) REFERENCES [AppUsers]([Id]),CONSTRAINT [FK_Meetings_UpdatedBy] FOREIGN KEY([UpdatedByUserId]) REFERENCES [AppUsers]([Id]),CONSTRAINT [FK_Meetings_CancelledBy] FOREIGN KEY([CancelledByUserId]) REFERENCES [AppUsers]([Id]),CONSTRAINT [FK_Meetings_DeletedBy] FOREIGN KEY([DeletedByUserId]) REFERENCES [AppUsers]([Id]));
 CREATE INDEX [IX_Meetings_StartAt_IsDeleted] ON [Meetings]([StartAt],[IsDeleted]);
END;
IF OBJECT_ID(N'[MeetingParticipants]',N'U') IS NULL
BEGIN
 CREATE TABLE [MeetingParticipants]([Id]int IDENTITY PRIMARY KEY,[MeetingId]int NOT NULL,[UserId]int NOT NULL,[ResponseStatus]nvarchar(30) NOT NULL,[CreatedAt]datetime2 NOT NULL,CONSTRAINT [FK_MeetingParticipants_Meeting] FOREIGN KEY([MeetingId]) REFERENCES [Meetings]([Id]) ON DELETE CASCADE,CONSTRAINT [FK_MeetingParticipants_User] FOREIGN KEY([UserId]) REFERENCES [AppUsers]([Id]));
 CREATE UNIQUE INDEX [UX_MeetingParticipants_Meeting_User] ON [MeetingParticipants]([MeetingId],[UserId]);
END;
IF OBJECT_ID(N'[MeetingReminders]',N'U') IS NULL
BEGIN
 CREATE TABLE [MeetingReminders]([Id]int IDENTITY PRIMARY KEY,[MeetingId]int NOT NULL,[MinutesBefore]int NOT NULL,[DueAt]datetime2 NOT NULL,[InAppEnabled]bit NOT NULL,[SmsEnabled]bit NOT NULL,[IsCancelled]bit NOT NULL DEFAULT(0),[IsProcessed]bit NOT NULL DEFAULT(0),[ProcessedAt]datetime2 NULL,[CreatedAt]datetime2 NOT NULL,CONSTRAINT [FK_MeetingReminders_Meeting] FOREIGN KEY([MeetingId]) REFERENCES [Meetings]([Id]) ON DELETE CASCADE);
 CREATE INDEX [IX_MeetingReminders_DueAt_IsCancelled] ON [MeetingReminders]([DueAt],[IsCancelled]);
END;
IF COL_LENGTH('MeetingReminders','IsProcessed') IS NULL ALTER TABLE [MeetingReminders] ADD [IsProcessed] bit NOT NULL CONSTRAINT [DF_MeetingReminders_IsProcessed] DEFAULT(0);
IF COL_LENGTH('MeetingReminders','ProcessedAt') IS NULL ALTER TABLE [MeetingReminders] ADD [ProcessedAt] datetime2 NULL;
IF OBJECT_ID(N'[MeetingReminderDeliveries]',N'U') IS NULL
BEGIN
 CREATE TABLE [MeetingReminderDeliveries]([Id]int IDENTITY PRIMARY KEY,[MeetingReminderId]int NOT NULL,[UserId]int NOT NULL,[MobileSnapshot]nvarchar(30) NULL,[InAppSentAt]datetime2 NULL,[SmsSentAt]datetime2 NULL,[SmsStatus]nvarchar(50) NOT NULL,[SmsError]nvarchar(1000) NULL,[SmsMessageLogId]int NULL,[CreatedAt]datetime2 NOT NULL,CONSTRAINT [FK_MeetingReminderDeliveries_Reminder] FOREIGN KEY([MeetingReminderId]) REFERENCES [MeetingReminders]([Id]) ON DELETE CASCADE,CONSTRAINT [FK_MeetingReminderDeliveries_User] FOREIGN KEY([UserId]) REFERENCES [AppUsers]([Id]),CONSTRAINT [FK_MeetingReminderDeliveries_SmsLog] FOREIGN KEY([SmsMessageLogId]) REFERENCES [SmsMessageLogs]([Id]) ON DELETE SET NULL);
 CREATE UNIQUE INDEX [UX_MeetingReminderDeliveries_Reminder_User] ON [MeetingReminderDeliveries]([MeetingReminderId],[UserId]);
END;
