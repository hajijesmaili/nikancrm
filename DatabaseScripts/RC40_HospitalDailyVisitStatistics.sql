IF OBJECT_ID(N'[HospitalDailyVisitStatistics]', N'U') IS NULL
BEGIN
    CREATE TABLE [HospitalDailyVisitStatistics](
        [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [HospitalOptionId] int NOT NULL,
        [VisitDate] date NOT NULL,
        [DoctorId] int NULL,
        [Notes] nvarchar(1000) NULL,
        [TotalVisitedPatients] int NOT NULL CONSTRAINT [DF_HDVS_Total] DEFAULT(0),
        [CreatedByUserId] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedByUserId] int NULL,
        [UpdatedAt] datetime2 NULL,
        [IsDeleted] bit NOT NULL CONSTRAINT [DF_HDVS_IsDeleted] DEFAULT(0),
        [DeletedByUserId] int NULL,
        [DeletedAt] datetime2 NULL,
        [DeleteReason] nvarchar(500) NULL
    );
END;
IF OBJECT_ID(N'[HospitalDailyVisitStatisticItems]', N'U') IS NULL
BEGIN
    CREATE TABLE [HospitalDailyVisitStatisticItems](
        [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [HospitalDailyVisitStatisticId] int NOT NULL,
        [HospitalDepartmentId] int NOT NULL,
        [VisitedPatientCount] int NOT NULL CONSTRAINT [DF_HDVSI_Count] DEFAULT(0)
    );
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='UX_HDVS_Hospital_Date_Active' AND object_id=OBJECT_ID('HospitalDailyVisitStatistics'))
CREATE UNIQUE INDEX [UX_HDVS_Hospital_Date_Active] ON [HospitalDailyVisitStatistics]([HospitalOptionId],[VisitDate]) WHERE [IsDeleted]=0;
