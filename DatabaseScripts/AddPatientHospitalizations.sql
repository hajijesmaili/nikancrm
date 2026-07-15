IF OBJECT_ID(N'[dbo].[PatientHospitalizations]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PatientHospitalizations]
    (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_PatientHospitalizations] PRIMARY KEY,
        [PatientId] INT NOT NULL,
        [HospitalName] NVARCHAR(MAX) NOT NULL,
        [WardName] NVARCHAR(MAX) NULL,
        [Reason] NVARCHAR(MAX) NULL,
        [AdmissionDate] DATETIME2 NULL,
        [DischargeDate] DATETIME2 NULL,
        [DoctorId] INT NOT NULL,
        [FinalDiagnosis] NVARCHAR(MAX) NULL,
        [Status] NVARCHAR(MAX) NOT NULL DEFAULT N'ترخیص شده',
        [Description] NVARCHAR(MAX) NULL,
        [CreatedAt] DATETIME2 NOT NULL DEFAULT GETDATE(),
        CONSTRAINT [FK_PatientHospitalizations_Patients_PatientId]
            FOREIGN KEY ([PatientId]) REFERENCES [dbo].[Patients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PatientHospitalizations_Doctors_DoctorId]
            FOREIGN KEY ([DoctorId]) REFERENCES [dbo].[Doctors] ([Id]) ON DELETE NO ACTION
    );

    CREATE INDEX [IX_PatientHospitalizations_PatientId]
        ON [dbo].[PatientHospitalizations] ([PatientId]);

    CREATE INDEX [IX_PatientHospitalizations_DoctorId]
        ON [dbo].[PatientHospitalizations] ([DoctorId]);
END
GO
