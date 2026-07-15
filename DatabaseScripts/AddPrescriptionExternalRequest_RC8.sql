IF OBJECT_ID(N'[PrescriptionRequests]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'PrescriptionRequests', N'IsExternalRequest') IS NULL ALTER TABLE [PrescriptionRequests] ADD [IsExternalRequest] bit NOT NULL CONSTRAINT [DF_PrescriptionRequests_IsExternalRequest] DEFAULT CAST(0 AS bit);
    IF COL_LENGTH(N'PrescriptionRequests', N'CompanionName') IS NULL ALTER TABLE [PrescriptionRequests] ADD [CompanionName] nvarchar(120) NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'CompanionMobile') IS NULL ALTER TABLE [PrescriptionRequests] ADD [CompanionMobile] nvarchar(20) NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'CompanionRelation') IS NULL ALTER TABLE [PrescriptionRequests] ADD [CompanionRelation] nvarchar(50) NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'ExternalRequestToken') IS NULL ALTER TABLE [PrescriptionRequests] ADD [ExternalRequestToken] nvarchar(40) NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'ExternalRequestIpAddress') IS NULL ALTER TABLE [PrescriptionRequests] ADD [ExternalRequestIpAddress] nvarchar(100) NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'ExternalRequestUserAgent') IS NULL ALTER TABLE [PrescriptionRequests] ADD [ExternalRequestUserAgent] nvarchar(512) NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'ExternalReviewedAt') IS NULL ALTER TABLE [PrescriptionRequests] ADD [ExternalReviewedAt] datetime2 NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'ExternalReviewedByUserId') IS NULL ALTER TABLE [PrescriptionRequests] ADD [ExternalReviewedByUserId] int NULL;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrescriptionRequests_ExternalRequestToken' AND object_id = OBJECT_ID(N'[PrescriptionRequests]')) CREATE INDEX [IX_PrescriptionRequests_ExternalRequestToken] ON [PrescriptionRequests] ([ExternalRequestToken]);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrescriptionRequests_ExternalReviewedByUserId' AND object_id = OBJECT_ID(N'[PrescriptionRequests]')) CREATE INDEX [IX_PrescriptionRequests_ExternalReviewedByUserId] ON [PrescriptionRequests] ([ExternalReviewedByUserId]);
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PrescriptionRequests_AppUsers_ExternalReviewedByUserId') ALTER TABLE [PrescriptionRequests] ADD CONSTRAINT [FK_PrescriptionRequests_AppUsers_ExternalReviewedByUserId] FOREIGN KEY ([ExternalReviewedByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION;
END
