IF COL_LENGTH('HospitalDailyVisitStatistics','PrivateNursePatientCount') IS NULL
BEGIN
    ALTER TABLE [HospitalDailyVisitStatistics]
    ADD [PrivateNursePatientCount] int NOT NULL
        CONSTRAINT [DF_HDVS_PrivateNurse] DEFAULT(0);
END;
