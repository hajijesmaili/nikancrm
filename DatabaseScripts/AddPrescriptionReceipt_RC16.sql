IF OBJECT_ID(N'[PrescriptionRequests]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'PrescriptionRequests', N'PaymentReceiptFileName') IS NULL ALTER TABLE [PrescriptionRequests] ADD [PaymentReceiptFileName] nvarchar(255) NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'PaymentReceiptFilePath') IS NULL ALTER TABLE [PrescriptionRequests] ADD [PaymentReceiptFilePath] nvarchar(512) NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'PaymentReceiptContentType') IS NULL ALTER TABLE [PrescriptionRequests] ADD [PaymentReceiptContentType] nvarchar(100) NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'PaymentReceiptFileSize') IS NULL ALTER TABLE [PrescriptionRequests] ADD [PaymentReceiptFileSize] bigint NULL;
END
