IF OBJECT_ID(N'[dbo].[AppUsers]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AppUsers](
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [FullName] NVARCHAR(MAX) NOT NULL,
        [Username] NVARCHAR(450) NOT NULL,
        [Password] NVARCHAR(MAX) NOT NULL,
        [Role] NVARCHAR(MAX) NOT NULL,
        [IsActive] BIT NOT NULL,
        [CreatedAt] DATETIME2 NOT NULL
    );
    CREATE UNIQUE INDEX [IX_AppUsers_Username] ON [dbo].[AppUsers]([Username]);
END

IF NOT EXISTS (SELECT 1 FROM [dbo].[AppUsers] WHERE [Username] = N'admin')
BEGIN
    INSERT INTO [dbo].[AppUsers] ([FullName], [Username], [Password], [Role], [IsActive], [CreatedAt])
    VALUES (N'مدیر سیستم', N'admin', N'123456', N'Admin', 1, GETDATE());
END

IF OBJECT_ID(N'[dbo].[PatientServiceRecords]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PatientServiceRecords](
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [PatientId] INT NOT NULL,
        [MedicalServiceId] INT NOT NULL,
        [ServiceDate] DATETIME2 NOT NULL,
        [Status] NVARCHAR(MAX) NOT NULL,
        [Price] DECIMAL(18,0) NULL,
        [Result] NVARCHAR(MAX) NULL,
        [Description] NVARCHAR(MAX) NULL,
        [CreatedBy] NVARCHAR(MAX) NULL,
        [CreatedAt] DATETIME2 NOT NULL,
        CONSTRAINT [FK_PatientServiceRecords_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [dbo].[Patients]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PatientServiceRecords_MedicalServices_MedicalServiceId] FOREIGN KEY ([MedicalServiceId]) REFERENCES [dbo].[MedicalServices]([Id])
    );
    CREATE INDEX [IX_PatientServiceRecords_PatientId] ON [dbo].[PatientServiceRecords]([PatientId]);
    CREATE INDEX [IX_PatientServiceRecords_MedicalServiceId] ON [dbo].[PatientServiceRecords]([MedicalServiceId]);
END
