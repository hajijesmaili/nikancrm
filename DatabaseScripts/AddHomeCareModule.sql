IF OBJECT_ID(N'[HomeCarePlans]', N'U') IS NULL
BEGIN
    CREATE TABLE [HomeCarePlans] (
        [Id] int NOT NULL IDENTITY,
        [PatientId] int NOT NULL,
        [PatientReferralId] int NULL,
        [HomeCareType] nvarchar(max) NOT NULL,
        [CompanyName] nvarchar(max) NOT NULL,
        [NurseName] nvarchar(max) NOT NULL,
        [NursePhone] nvarchar(max) NULL,
        [ResponsibleUserId] int NULL,
        [StartDate] datetime2 NOT NULL,
        [EndDate] datetime2 NULL,
        [VisitFrequency] nvarchar(max) NULL,
        [Status] nvarchar(max) NOT NULL,
        [Priority] nvarchar(max) NOT NULL,
        [CareNeeds] nvarchar(max) NULL,
        [RequiredEquipment] nvarchar(max) NULL,
        [Medications] nvarchar(max) NULL,
        [Warnings] nvarchar(max) NULL,
        [Description] nvarchar(max) NULL,
        [Result] nvarchar(max) NULL,
        [CreatedByUserId] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_HomeCarePlans] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_HomeCarePlans_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_HomeCarePlans_PatientReferrals_PatientReferralId] FOREIGN KEY ([PatientReferralId]) REFERENCES [PatientReferrals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_HomeCarePlans_AppUsers_ResponsibleUserId] FOREIGN KEY ([ResponsibleUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_HomeCarePlans_AppUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_HomeCarePlans_PatientId] ON [HomeCarePlans] ([PatientId]);
    CREATE INDEX [IX_HomeCarePlans_PatientReferralId] ON [HomeCarePlans] ([PatientReferralId]);
    CREATE INDEX [IX_HomeCarePlans_ResponsibleUserId] ON [HomeCarePlans] ([ResponsibleUserId]);
    CREATE INDEX [IX_HomeCarePlans_CreatedByUserId] ON [HomeCarePlans] ([CreatedByUserId]);
END

IF OBJECT_ID(N'[HomeCareVisits]', N'U') IS NULL
BEGIN
    CREATE TABLE [HomeCareVisits] (
        [Id] int NOT NULL IDENTITY,
        [HomeCarePlanId] int NOT NULL,
        [VisitDate] datetime2 NOT NULL,
        [VisitType] nvarchar(max) NOT NULL,
        [Status] nvarchar(max) NOT NULL,
        [SystolicBloodPressure] int NULL,
        [DiastolicBloodPressure] int NULL,
        [Pulse] int NULL,
        [Temperature] decimal(18,1) NULL,
        [OxygenSaturation] int NULL,
        [BloodSugar] int NULL,
        [PainLevel] int NULL,
        [ConsciousnessLevel] nvarchar(max) NULL,
        [WoundStatus] nvarchar(max) NULL,
        [NurseReport] nvarchar(max) NULL,
        [NeedDoctorReview] bit NOT NULL DEFAULT 0,
        [Description] nvarchar(max) NULL,
        [CreatedByUserId] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_HomeCareVisits] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_HomeCareVisits_HomeCarePlans_HomeCarePlanId] FOREIGN KEY ([HomeCarePlanId]) REFERENCES [HomeCarePlans] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_HomeCareVisits_AppUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_HomeCareVisits_HomeCarePlanId] ON [HomeCareVisits] ([HomeCarePlanId]);
    CREATE INDEX [IX_HomeCareVisits_CreatedByUserId] ON [HomeCareVisits] ([CreatedByUserId]);
END
