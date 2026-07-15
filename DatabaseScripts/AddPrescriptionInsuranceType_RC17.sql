IF OBJECT_ID(N'[PrescriptionRequests]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'PrescriptionRequests', N'InsuranceType') IS NULL
        ALTER TABLE [PrescriptionRequests] ADD [InsuranceType] nvarchar(100) NULL;
END
GO

IF OBJECT_ID(N'[SettingOptions]', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM [SettingOptions] WHERE [GroupKey] = N'InsuranceTypes')
    BEGIN
        INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt]) VALUES
        (N'InsuranceTypes', N'بیمه سلامت', N'بیمه سلامت', 1, 1, SYSDATETIME()),
        (N'InsuranceTypes', N'تأمین اجتماعی', N'تأمین اجتماعی', 2, 1, SYSDATETIME()),
        (N'InsuranceTypes', N'نیروهای مسلح', N'نیروهای مسلح', 3, 1, SYSDATETIME()),
        (N'InsuranceTypes', N'آزاد', N'آزاد', 4, 1, SYSDATETIME()),
        (N'InsuranceTypes', N'سایر', N'سایر', 5, 1, SYSDATETIME());
    END
END
GO
