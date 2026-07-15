/*
RC32 – HomeCare Nurse Report + Physician Order Workflow
Run this script once on existing RC31.7.1 databases before/with the RC32 publish.
It is idempotent and safe to re-run.
*/

IF COL_LENGTH('HomeCareVisits', 'ReportPriority') IS NULL
BEGIN
    ALTER TABLE HomeCareVisits ADD ReportPriority nvarchar(20) NOT NULL CONSTRAINT DF_HomeCareVisits_ReportPriority DEFAULT N'عادی';
END
GO

IF COL_LENGTH('HomeCareVisits', 'PhysicianReviewStatus') IS NULL
BEGIN
    ALTER TABLE HomeCareVisits ADD PhysicianReviewStatus nvarchar(50) NOT NULL CONSTRAINT DF_HomeCareVisits_PhysicianReviewStatus DEFAULT N'بررسی لازم ندارد';
END
GO

IF COL_LENGTH('HomeCareVisits', 'PhysicianUserId') IS NULL
BEGIN
    ALTER TABLE HomeCareVisits ADD PhysicianUserId int NULL;
END
GO

IF COL_LENGTH('HomeCareVisits', 'PhysicianOrderText') IS NULL
BEGIN
    ALTER TABLE HomeCareVisits ADD PhysicianOrderText nvarchar(max) NULL;
END
GO

IF COL_LENGTH('HomeCareVisits', 'PhysicianReviewedAt') IS NULL
BEGIN
    ALTER TABLE HomeCareVisits ADD PhysicianReviewedAt datetime2 NULL;
END
GO

IF COL_LENGTH('HomeCareVisits', 'OrderSeenByUserId') IS NULL
BEGIN
    ALTER TABLE HomeCareVisits ADD OrderSeenByUserId int NULL;
END
GO

IF COL_LENGTH('HomeCareVisits', 'OrderSeenAt') IS NULL
BEGIN
    ALTER TABLE HomeCareVisits ADD OrderSeenAt datetime2 NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_HomeCareVisits_AppUsers_PhysicianUserId')
BEGIN
    ALTER TABLE HomeCareVisits WITH CHECK ADD CONSTRAINT FK_HomeCareVisits_AppUsers_PhysicianUserId
    FOREIGN KEY (PhysicianUserId) REFERENCES AppUsers(Id) ON DELETE NO ACTION;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_HomeCareVisits_AppUsers_OrderSeenByUserId')
BEGIN
    ALTER TABLE HomeCareVisits WITH CHECK ADD CONSTRAINT FK_HomeCareVisits_AppUsers_OrderSeenByUserId
    FOREIGN KEY (OrderSeenByUserId) REFERENCES AppUsers(Id) ON DELETE NO ACTION;
END
GO

UPDATE HomeCareVisits
SET PhysicianReviewStatus = CASE WHEN NeedDoctorReview = 1 THEN N'در انتظار بررسی پزشک' ELSE N'بررسی لازم ندارد' END
WHERE PhysicianReviewStatus IS NULL OR PhysicianReviewStatus = N'';
GO

UPDATE HomeCareVisits
SET ReportPriority = N'عادی'
WHERE ReportPriority IS NULL OR ReportPriority = N'';
GO
