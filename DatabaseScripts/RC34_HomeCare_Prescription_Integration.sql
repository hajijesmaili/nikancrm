IF OBJECT_ID(N'[PrescriptionRequests]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'PrescriptionRequests', N'HomeCareVisitId') IS NULL
        ALTER TABLE [PrescriptionRequests] ADD [HomeCareVisitId] int NULL;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE name = N'IX_PrescriptionRequests_HomeCareVisitId'
          AND object_id = OBJECT_ID(N'[PrescriptionRequests]'))
        CREATE INDEX [IX_PrescriptionRequests_HomeCareVisitId]
        ON [PrescriptionRequests] ([HomeCareVisitId]);

    IF OBJECT_ID(N'[HomeCareVisits]', N'U') IS NOT NULL
       AND NOT EXISTS (
           SELECT 1 FROM sys.foreign_keys
           WHERE name = N'FK_PrescriptionRequests_HomeCareVisits_HomeCareVisitId')
        ALTER TABLE [PrescriptionRequests]
        ADD CONSTRAINT [FK_PrescriptionRequests_HomeCareVisits_HomeCareVisitId]
        FOREIGN KEY ([HomeCareVisitId]) REFERENCES [HomeCareVisits] ([Id]) ON DELETE NO ACTION;
END
