using Microsoft.EntityFrameworkCore;
using NikanCRM.Models;

namespace NikanCRM.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<MedicalService> MedicalServices => Set<MedicalService>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<FollowUp> FollowUps => Set<FollowUp>();
    public DbSet<PatientHospitalization> PatientHospitalizations => Set<PatientHospitalization>();
    public DbSet<PatientServiceRecord> PatientServiceRecords => Set<PatientServiceRecord>();
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<PatientMedicalHistory> PatientMedicalHistories => Set<PatientMedicalHistory>();
    public DbSet<PatientLabTest> PatientLabTests => Set<PatientLabTest>();
    public DbSet<PatientReferral> PatientReferrals => Set<PatientReferral>();
    public DbSet<HomeCarePlan> HomeCarePlans => Set<HomeCarePlan>();
    public DbSet<HomeCareVisit> HomeCareVisits => Set<HomeCareVisit>();
    public DbSet<PatientFile> PatientFiles => Set<PatientFile>();
    public DbSet<PatientContact> PatientContacts => Set<PatientContact>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    public DbSet<Referrer> Referrers => Set<Referrer>();
    public DbSet<ReferrerPayment> ReferrerPayments => Set<ReferrerPayment>();
    public DbSet<InternalNotification> InternalNotifications => Set<InternalNotification>();
    public DbSet<SettingOption> SettingOptions => Set<SettingOption>();
    public DbSet<HospitalDepartment> HospitalDepartments => Set<HospitalDepartment>();
    public DbSet<PrescriptionRequest> PrescriptionRequests => Set<PrescriptionRequest>();
    public DbSet<PrescriptionSmsLog> PrescriptionSmsLogs => Set<PrescriptionSmsLog>();
    public DbSet<PrescriptionRequestAttachment> PrescriptionRequestAttachments => Set<PrescriptionRequestAttachment>();
    public DbSet<SmsMessageLog> SmsMessageLogs => Set<SmsMessageLog>();
    public DbSet<SmsTemplate> SmsTemplates => Set<SmsTemplate>();
    public DbSet<HospitalDailyVisitStatistic> HospitalDailyVisitStatistics => Set<HospitalDailyVisitStatistic>();
    public DbSet<HospitalDailyVisitStatisticItem> HospitalDailyVisitStatisticItems => Set<HospitalDailyVisitStatisticItem>();
    public DbSet<Meeting> Meetings => Set<Meeting>();
    public DbSet<MeetingParticipant> MeetingParticipants => Set<MeetingParticipant>();
    public DbSet<MeetingReminder> MeetingReminders => Set<MeetingReminder>();
    public DbSet<MeetingReminderDelivery> MeetingReminderDeliveries => Set<MeetingReminderDelivery>();
    public DbSet<NotificationQueueItem> NotificationQueueItems => Set<NotificationQueueItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Meeting>().HasIndex(x => new { x.StartAt, x.IsDeleted });
        modelBuilder.Entity<MeetingParticipant>().HasIndex(x => new { x.MeetingId, x.UserId }).IsUnique();
        modelBuilder.Entity<MeetingReminder>().HasIndex(x => new { x.DueAt, x.IsCancelled });
        modelBuilder.Entity<MeetingReminderDelivery>().HasIndex(x => new { x.MeetingReminderId, x.UserId }).IsUnique();
        modelBuilder.Entity<Meeting>().HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Meeting>().HasOne(x => x.UpdatedByUser).WithMany().HasForeignKey(x => x.UpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Meeting>().HasOne(x => x.CancelledByUser).WithMany().HasForeignKey(x => x.CancelledByUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Meeting>().HasOne(x => x.DeletedByUser).WithMany().HasForeignKey(x => x.DeletedByUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MeetingParticipant>().HasOne(x => x.Meeting).WithMany(x => x.Participants).HasForeignKey(x => x.MeetingId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<MeetingParticipant>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MeetingReminder>().HasOne(x => x.Meeting).WithMany(x => x.Reminders).HasForeignKey(x => x.MeetingId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<MeetingReminderDelivery>().HasOne(x => x.Reminder).WithMany(x => x.Deliveries).HasForeignKey(x => x.MeetingReminderId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<MeetingReminderDelivery>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MeetingReminderDelivery>().HasOne(x => x.SmsMessageLog).WithMany().HasForeignKey(x => x.SmsMessageLogId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<NotificationQueueItem>().HasIndex(x => x.DeduplicationKey).IsUnique();
        modelBuilder.Entity<NotificationQueueItem>().HasIndex(x => new { x.Status, x.SendAt, x.NextAttemptAt });
        modelBuilder.Entity<NotificationQueueItem>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<NotificationQueueItem>().HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<NotificationQueueItem>().HasOne(x => x.SmsMessageLog).WithMany().HasForeignKey(x => x.SmsMessageLogId).OnDelete(DeleteBehavior.SetNull);


        modelBuilder.Entity<MedicalService>()
            .Property(x => x.Price)
            .HasColumnType("decimal(18,0)");

        modelBuilder.Entity<PatientServiceRecord>()
            .Property(x => x.Price)
            .HasColumnType("decimal(18,0)");

        modelBuilder.Entity<PatientServiceRecord>()
            .Property(x => x.PrivateNurseAgreedAmount)
            .HasColumnType("decimal(18,0)");

        modelBuilder.Entity<PatientServiceRecord>()
            .Property(x => x.PrivateNurseName)
            .HasMaxLength(120);

        modelBuilder.Entity<PatientServiceRecord>()
            .Property(x => x.PrivateNurseMobile)
            .HasMaxLength(20);

        modelBuilder.Entity<PatientServiceRecord>()
            .Property(x => x.PrivateNurseShift)
            .HasMaxLength(50);

        modelBuilder.Entity<PatientServiceRecord>()
            .Property(x => x.ServiceProviderName)
            .HasMaxLength(160);

        modelBuilder.Entity<PatientServiceRecord>()
            .Property(x => x.ServiceLocation)
            .HasMaxLength(80);

        modelBuilder.Entity<PatientServiceRecord>()
            .Property(x => x.ServiceLocationOther)
            .HasMaxLength(250);

        modelBuilder.Entity<Patient>()
            .Property(x => x.HomeLocationUrl)
            .HasMaxLength(600);

        modelBuilder.Entity<Patient>()
            .HasOne(x => x.ArchivedByUser)
            .WithMany()
            .HasForeignKey(x => x.ArchivedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<Patient>()
            .HasIndex(x => x.IsArchived);

        modelBuilder.Entity<AppUser>()
            .Property(x => x.HomeCareCompanyName)
            .HasMaxLength(200);

        modelBuilder.Entity<AppUser>()
            .HasIndex(x => x.Username)
            .IsUnique();

        modelBuilder.Entity<AppUser>()
            .HasIndex(x => x.HomeCareCompanyName);

        modelBuilder.Entity<HomeCareVisit>()
            .HasOne(x => x.NurseUser)
            .WithMany()
            .HasForeignKey(x => x.NurseUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<HomeCareVisit>()
            .HasIndex(x => x.NurseUserId);


        modelBuilder.Entity<HospitalDailyVisitStatistic>()
            .Property(x => x.PrivateNursePatientCount)
            .HasDefaultValue(0);

        modelBuilder.Entity<HospitalDailyVisitStatistic>()
            .HasIndex(x => new { x.HospitalOptionId, x.VisitDate })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        modelBuilder.Entity<HospitalDailyVisitStatistic>()
            .HasOne(x => x.HospitalOption).WithMany().HasForeignKey(x => x.HospitalOptionId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<HospitalDailyVisitStatistic>()
            .HasOne(x => x.Doctor).WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<HospitalDailyVisitStatistic>()
            .HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<HospitalDailyVisitStatistic>()
            .HasOne(x => x.UpdatedByUser).WithMany().HasForeignKey(x => x.UpdatedByUserId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<HospitalDailyVisitStatistic>()
            .HasOne(x => x.DeletedByUser).WithMany().HasForeignKey(x => x.DeletedByUserId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<HospitalDailyVisitStatisticItem>()
            .HasOne(x => x.Statistic).WithMany(x => x.Items).HasForeignKey(x => x.HospitalDailyVisitStatisticId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<HospitalDailyVisitStatisticItem>()
            .HasOne(x => x.HospitalDepartment).WithMany().HasForeignKey(x => x.HospitalDepartmentId).OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.Amount)
            .HasColumnType("decimal(18,0)");

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.PrescriptionNumber)
            .HasMaxLength(40);

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.PublicViewToken)
            .HasMaxLength(128);

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.SmsStatus)
            .HasMaxLength(50);

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.Status)
            .HasMaxLength(50);

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.PaymentStatus)
            .HasMaxLength(50);

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.PaymentMethod)
            .HasMaxLength(50);

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.RequestSource)
            .HasMaxLength(50);

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.Priority)
            .HasMaxLength(20);


        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.CompanionName)
            .HasMaxLength(120);

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.CompanionMobile)
            .HasMaxLength(20);

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.CompanionRelation)
            .HasMaxLength(50);

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.ExternalRequestToken)
            .HasMaxLength(40);

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.ExternalRequestIpAddress)
            .HasMaxLength(100);

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.ExternalRequestUserAgent)
            .HasMaxLength(512);



        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.InsuranceType)
            .HasMaxLength(120);

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.InsuranceOtherTitle)
            .HasMaxLength(120);

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.PaymentReceiptFileName)
            .HasMaxLength(255);

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.PaymentReceiptFilePath)
            .HasMaxLength(512);

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.PaymentReceiptContentType)
            .HasMaxLength(100);

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.FinancialAdjustmentType)
            .HasMaxLength(50);

        modelBuilder.Entity<PrescriptionRequest>()
            .Property(x => x.FinancialAdjustmentReason)
            .HasMaxLength(500);

        modelBuilder.Entity<PrescriptionRequest>()
            .HasOne(x => x.Patient)
            .WithMany(x => x.PrescriptionRequests)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionRequest>()
            .HasOne(x => x.FollowUp)
            .WithMany(x => x.PrescriptionRequests)
            .HasForeignKey(x => x.FollowUpId)
            .OnDelete(DeleteBehavior.NoAction);


        modelBuilder.Entity<PrescriptionRequest>()
            .HasOne(x => x.HomeCareVisit)
            .WithMany()
            .HasForeignKey(x => x.HomeCareVisitId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionRequest>()
            .HasOne(x => x.MedicalService)
            .WithMany()
            .HasForeignKey(x => x.MedicalServiceId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionRequest>()
            .HasOne(x => x.Doctor)
            .WithMany()
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionRequest>()
            .HasOne(x => x.RequestedByUser)
            .WithMany()
            .HasForeignKey(x => x.RequestedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionRequest>()
            .HasOne(x => x.PrescribedByUser)
            .WithMany()
            .HasForeignKey(x => x.PrescribedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionRequest>()
            .HasOne(x => x.ExternalReviewedByUser)
            .WithMany()
            .HasForeignKey(x => x.ExternalReviewedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionRequest>()
            .HasOne(x => x.FinancialHandledByUser)
            .WithMany()
            .HasForeignKey(x => x.FinancialHandledByUserId)
            .OnDelete(DeleteBehavior.NoAction);


        modelBuilder.Entity<PrescriptionRequest>()
            .HasOne(x => x.DeletedByUser)
            .WithMany()
            .HasForeignKey(x => x.DeletedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionRequest>()
            .HasIndex(x => new { x.PatientId, x.Status });

        modelBuilder.Entity<PrescriptionRequest>()
            .HasIndex(x => x.ExternalRequestToken);


        modelBuilder.Entity<PrescriptionRequest>()
            .HasIndex(x => x.PrescriptionNumber);

        modelBuilder.Entity<PrescriptionRequest>()
            .HasIndex(x => x.PublicViewToken);

        modelBuilder.Entity<PrescriptionRequest>()
            .HasIndex(x => new { x.PatientId, x.RequestDate });

        modelBuilder.Entity<PrescriptionRequest>()
            .HasIndex(x => new { x.IsDeleted, x.Status, x.SmsStatus });




        modelBuilder.Entity<PrescriptionRequestAttachment>()
            .Property(x => x.OriginalFileName)
            .HasMaxLength(255);

        modelBuilder.Entity<PrescriptionRequestAttachment>()
            .Property(x => x.FilePath)
            .HasMaxLength(512);

        modelBuilder.Entity<PrescriptionRequestAttachment>()
            .Property(x => x.ContentType)
            .HasMaxLength(100);

        modelBuilder.Entity<PrescriptionRequestAttachment>()
            .Property(x => x.AttachmentType)
            .HasMaxLength(80);

        modelBuilder.Entity<PrescriptionRequestAttachment>()
            .HasOne(x => x.PrescriptionRequest)
            .WithMany(x => x.Attachments)
            .HasForeignKey(x => x.PrescriptionRequestId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionRequestAttachment>()
            .HasOne(x => x.Patient)
            .WithMany()
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionRequestAttachment>()
            .HasIndex(x => new { x.PrescriptionRequestId, x.CreatedAt });

        modelBuilder.Entity<PrescriptionSmsLog>()
            .Property(x => x.Mobile)
            .HasMaxLength(20);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .Property(x => x.Provider)
            .HasMaxLength(80);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .Property(x => x.Status)
            .HasMaxLength(80);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .Property(x => x.TrackingCode)
            .HasMaxLength(120);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .HasOne(x => x.PrescriptionRequest)
            .WithMany(x => x.SmsLogs)
            .HasForeignKey(x => x.PrescriptionRequestId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .HasOne(x => x.Patient)
            .WithMany()
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .HasOne(x => x.SentByUser)
            .WithMany()
            .HasForeignKey(x => x.SentByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .HasIndex(x => new { x.PrescriptionRequestId, x.CreatedAt });


        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.RecipientMobile)
            .HasMaxLength(20);

        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.MessageType)
            .HasMaxLength(80);

        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.Provider)
            .HasMaxLength(80);

        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.Status)
            .HasMaxLength(80);

        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.ProviderStatusCode)
            .HasMaxLength(50);

        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.ProviderMessageId)
            .HasMaxLength(100);

        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.EntityName)
            .HasMaxLength(100);

        modelBuilder.Entity<SmsMessageLog>()
            .HasOne(x => x.Patient)
            .WithMany()
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<SmsMessageLog>()
            .HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<SmsMessageLog>()
            .HasIndex(x => x.CreatedAt);

        modelBuilder.Entity<SmsMessageLog>()
            .HasIndex(x => new { x.EntityName, x.EntityId });

        modelBuilder.Entity<SmsTemplate>()
            .Property(x => x.Code)
            .HasMaxLength(80);

        modelBuilder.Entity<SmsTemplate>()
            .HasIndex(x => x.Code)
            .IsUnique();

        modelBuilder.Entity<SmsTemplate>()
            .Property(x => x.Title)
            .HasMaxLength(120);

        modelBuilder.Entity<SmsTemplate>()
            .Property(x => x.MessageType)
            .HasMaxLength(80);

        modelBuilder.Entity<SmsTemplate>()
            .Property(x => x.ProviderPatternCode)
            .HasMaxLength(100);

        modelBuilder.Entity<Appointment>()
            .HasOne(x => x.Patient)
            .WithMany(x => x.Appointments)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.Restrict);



        modelBuilder.Entity<PrescriptionSmsLog>()
            .Property(x => x.Mobile)
            .HasMaxLength(20);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .Property(x => x.Provider)
            .HasMaxLength(80);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .Property(x => x.Status)
            .HasMaxLength(80);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .Property(x => x.TrackingCode)
            .HasMaxLength(120);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .HasOne(x => x.PrescriptionRequest)
            .WithMany(x => x.SmsLogs)
            .HasForeignKey(x => x.PrescriptionRequestId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .HasOne(x => x.Patient)
            .WithMany()
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .HasOne(x => x.SentByUser)
            .WithMany()
            .HasForeignKey(x => x.SentByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .HasIndex(x => new { x.PrescriptionRequestId, x.CreatedAt });


        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.RecipientMobile)
            .HasMaxLength(20);

        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.MessageType)
            .HasMaxLength(80);

        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.Provider)
            .HasMaxLength(80);

        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.Status)
            .HasMaxLength(80);

        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.ProviderStatusCode)
            .HasMaxLength(50);

        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.ProviderMessageId)
            .HasMaxLength(100);

        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.EntityName)
            .HasMaxLength(100);

        modelBuilder.Entity<SmsMessageLog>()
            .HasOne(x => x.Patient)
            .WithMany()
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<SmsMessageLog>()
            .HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<SmsMessageLog>()
            .HasIndex(x => x.CreatedAt);

        modelBuilder.Entity<SmsMessageLog>()
            .HasIndex(x => new { x.EntityName, x.EntityId });

        modelBuilder.Entity<SmsTemplate>()
            .Property(x => x.Code)
            .HasMaxLength(80);

        modelBuilder.Entity<SmsTemplate>()
            .HasIndex(x => x.Code)
            .IsUnique();

        modelBuilder.Entity<SmsTemplate>()
            .Property(x => x.Title)
            .HasMaxLength(120);

        modelBuilder.Entity<SmsTemplate>()
            .Property(x => x.MessageType)
            .HasMaxLength(80);

        modelBuilder.Entity<SmsTemplate>()
            .Property(x => x.ProviderPatternCode)
            .HasMaxLength(100);

        modelBuilder.Entity<Appointment>()
            .HasOne(x => x.Doctor)
            .WithMany(x => x.Appointments)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);



        modelBuilder.Entity<PrescriptionSmsLog>()
            .Property(x => x.Mobile)
            .HasMaxLength(20);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .Property(x => x.Provider)
            .HasMaxLength(80);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .Property(x => x.Status)
            .HasMaxLength(80);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .Property(x => x.TrackingCode)
            .HasMaxLength(120);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .HasOne(x => x.PrescriptionRequest)
            .WithMany(x => x.SmsLogs)
            .HasForeignKey(x => x.PrescriptionRequestId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .HasOne(x => x.Patient)
            .WithMany()
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .HasOne(x => x.SentByUser)
            .WithMany()
            .HasForeignKey(x => x.SentByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PrescriptionSmsLog>()
            .HasIndex(x => new { x.PrescriptionRequestId, x.CreatedAt });


        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.RecipientMobile)
            .HasMaxLength(20);

        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.MessageType)
            .HasMaxLength(80);

        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.Provider)
            .HasMaxLength(80);

        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.Status)
            .HasMaxLength(80);

        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.ProviderStatusCode)
            .HasMaxLength(50);

        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.ProviderMessageId)
            .HasMaxLength(100);

        modelBuilder.Entity<SmsMessageLog>()
            .Property(x => x.EntityName)
            .HasMaxLength(100);

        modelBuilder.Entity<SmsMessageLog>()
            .HasOne(x => x.Patient)
            .WithMany()
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<SmsMessageLog>()
            .HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<SmsMessageLog>()
            .HasIndex(x => x.CreatedAt);

        modelBuilder.Entity<SmsMessageLog>()
            .HasIndex(x => new { x.EntityName, x.EntityId });

        modelBuilder.Entity<SmsTemplate>()
            .Property(x => x.Code)
            .HasMaxLength(80);

        modelBuilder.Entity<SmsTemplate>()
            .HasIndex(x => x.Code)
            .IsUnique();

        modelBuilder.Entity<SmsTemplate>()
            .Property(x => x.Title)
            .HasMaxLength(120);

        modelBuilder.Entity<SmsTemplate>()
            .Property(x => x.MessageType)
            .HasMaxLength(80);

        modelBuilder.Entity<SmsTemplate>()
            .Property(x => x.ProviderPatternCode)
            .HasMaxLength(100);

        modelBuilder.Entity<Appointment>()
            .HasOne(x => x.MedicalService)
            .WithMany(x => x.Appointments)
            .HasForeignKey(x => x.MedicalServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<FollowUp>()
            .HasOne(x => x.Patient)
            .WithMany(x => x.FollowUps)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<FollowUp>()
            .HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<FollowUp>()
            .HasOne(x => x.AssignedToUser)
            .WithMany()
            .HasForeignKey(x => x.AssignedToUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<FollowUp>()
            .HasOne(x => x.ResultByUser)
            .WithMany()
            .HasForeignKey(x => x.ResultByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PatientHospitalization>()
            .HasOne(x => x.Patient)
            .WithMany(x => x.Hospitalizations)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PatientHospitalization>()
            .HasOne(x => x.Doctor)
            .WithMany()
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PatientHospitalization>()
            .HasOne(x => x.Referrer)
            .WithMany()
            .HasForeignKey(x => x.ReferrerId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PatientServiceRecord>()
            .HasOne(x => x.Patient)
            .WithMany(x => x.ServiceRecords)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PatientServiceRecord>()
            .HasOne(x => x.MedicalService)
            .WithMany()
            .HasForeignKey(x => x.MedicalServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PatientServiceRecord>()
            .HasOne(x => x.PatientReferral)
            .WithMany()
            .HasForeignKey(x => x.PatientReferralId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PatientMedicalHistory>()
            .HasOne(x => x.Patient)
            .WithOne(x => x.MedicalHistory)
            .HasForeignKey<PatientMedicalHistory>(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PatientLabTest>()
            .HasOne(x => x.Patient)
            .WithMany(x => x.LabTests)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PatientLabTest>()
            .Property(x => x.Value)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<PatientReferral>()
            .HasOne(x => x.Patient)
            .WithMany(x => x.Referrals)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PatientReferral>()
            .HasOne(x => x.AssignedToUser)
            .WithMany()
            .HasForeignKey(x => x.AssignedToUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PatientReferral>()
            .HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<FollowUp>()
            .HasOne(x => x.PatientReferral)
            .WithMany(x => x.FollowUps)
            .HasForeignKey(x => x.PatientReferralId)
            .OnDelete(DeleteBehavior.NoAction);



        modelBuilder.Entity<HomeCarePlan>()
            .HasOne(x => x.Patient)
            .WithMany(x => x.HomeCarePlans)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<HomeCarePlan>()
            .HasOne(x => x.PatientReferral)
            .WithMany()
            .HasForeignKey(x => x.PatientReferralId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<HomeCarePlan>()
            .HasOne(x => x.ResponsibleUser)
            .WithMany()
            .HasForeignKey(x => x.ResponsibleUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<HomeCarePlan>()
            .HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<HomeCareVisit>()
            .HasOne(x => x.HomeCarePlan)
            .WithMany(x => x.Visits)
            .HasForeignKey(x => x.HomeCarePlanId)
            .OnDelete(DeleteBehavior.NoAction);


        modelBuilder.Entity<HomeCareVisit>()
            .Property(x => x.ReportPriority)
            .HasMaxLength(20);

        modelBuilder.Entity<HomeCareVisit>()
            .Property(x => x.PhysicianReviewStatus)
            .HasMaxLength(50);

        modelBuilder.Entity<HomeCareVisit>()
            .HasOne(x => x.PhysicianUser)
            .WithMany()
            .HasForeignKey(x => x.PhysicianUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<HomeCareVisit>()
            .HasOne(x => x.OrderSeenByUser)
            .WithMany()
            .HasForeignKey(x => x.OrderSeenByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<HomeCareVisit>()
            .HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<HomeCareVisit>()
            .Property(x => x.Temperature)
            .HasColumnType("decimal(18,1)");





        modelBuilder.Entity<HospitalDepartment>()
            .HasOne(x => x.HospitalOption)
            .WithMany()
            .HasForeignKey(x => x.HospitalOptionId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<HospitalDepartment>()
            .HasIndex(x => new { x.HospitalOptionId, x.Title });

        modelBuilder.Entity<SettingOption>()
            .HasIndex(x => new { x.GroupKey, x.Value });

        modelBuilder.Entity<SettingOption>().HasData(
            new SettingOption { Id = 1, GroupKey = "Banks", Title = "بانک ملی", Value = "بانک ملی", SortOrder = 1, IsActive = true },
            new SettingOption { Id = 2, GroupKey = "Banks", Title = "بانک ملت", Value = "بانک ملت", SortOrder = 2, IsActive = true },
            new SettingOption { Id = 3, GroupKey = "Banks", Title = "بانک صادرات", Value = "بانک صادرات", SortOrder = 3, IsActive = true },
            new SettingOption { Id = 4, GroupKey = "Banks", Title = "بانک تجارت", Value = "بانک تجارت", SortOrder = 4, IsActive = true },
            new SettingOption { Id = 5, GroupKey = "Banks", Title = "بانک سپه", Value = "بانک سپه", SortOrder = 5, IsActive = true },
            new SettingOption { Id = 6, GroupKey = "Banks", Title = "بانک رفاه", Value = "بانک رفاه", SortOrder = 6, IsActive = true },
            new SettingOption { Id = 7, GroupKey = "Banks", Title = "بانک مسکن", Value = "بانک مسکن", SortOrder = 7, IsActive = true },
            new SettingOption { Id = 8, GroupKey = "Banks", Title = "بانک کشاورزی", Value = "بانک کشاورزی", SortOrder = 8, IsActive = true },
            new SettingOption { Id = 9, GroupKey = "Banks", Title = "بانک سامان", Value = "بانک سامان", SortOrder = 9, IsActive = true },
            new SettingOption { Id = 10, GroupKey = "Banks", Title = "بانک پاسارگاد", Value = "بانک پاسارگاد", SortOrder = 10, IsActive = true },
            new SettingOption { Id = 11, GroupKey = "Banks", Title = "بانک پارسیان", Value = "بانک پارسیان", SortOrder = 11, IsActive = true },
            new SettingOption { Id = 12, GroupKey = "Banks", Title = "بانک اقتصاد نوین", Value = "بانک اقتصاد نوین", SortOrder = 12, IsActive = true },
            new SettingOption { Id = 13, GroupKey = "Banks", Title = "بانک شهر", Value = "بانک شهر", SortOrder = 13, IsActive = true },
            new SettingOption { Id = 14, GroupKey = "Banks", Title = "بانک سینا", Value = "بانک سینا", SortOrder = 14, IsActive = true },
            new SettingOption { Id = 15, GroupKey = "Banks", Title = "سایر", Value = "سایر", SortOrder = 99, IsActive = true },
            new SettingOption { Id = 16, GroupKey = "EntrySources", Title = "شخص", Value = "شخص", SortOrder = 1, IsActive = true },
            new SettingOption { Id = 17, GroupKey = "EntrySources", Title = "وب‌سایت", Value = "وب‌سایت", SortOrder = 2, IsActive = true },
            new SettingOption { Id = 18, GroupKey = "EntrySources", Title = "اینستاگرام", Value = "اینستاگرام", SortOrder = 3, IsActive = true },
            new SettingOption { Id = 19, GroupKey = "EntrySources", Title = "گوگل", Value = "گوگل", SortOrder = 4, IsActive = true },
            new SettingOption { Id = 20, GroupKey = "EntrySources", Title = "تبلیغات", Value = "تبلیغات", SortOrder = 5, IsActive = true },
            new SettingOption { Id = 21, GroupKey = "EntrySources", Title = "تماس مستقیم", Value = "تماس مستقیم", SortOrder = 6, IsActive = true },
            new SettingOption { Id = 22, GroupKey = "EntrySources", Title = "پزشک", Value = "پزشک", SortOrder = 7, IsActive = true },
            new SettingOption { Id = 23, GroupKey = "EntrySources", Title = "مرکز درمانی", Value = "مرکز درمانی", SortOrder = 8, IsActive = true },
            new SettingOption { Id = 24, GroupKey = "EntrySources", Title = "معرف داخلی", Value = "معرف داخلی", SortOrder = 9, IsActive = true },
            new SettingOption { Id = 25, GroupKey = "EntrySources", Title = "سایر", Value = "سایر", SortOrder = 99, IsActive = true },
            new SettingOption { Id = 26, GroupKey = "ReferrerTypes", Title = "شخص", Value = "شخص", SortOrder = 1, IsActive = true },
            new SettingOption { Id = 27, GroupKey = "ReferrerTypes", Title = "پزشک", Value = "پزشک", SortOrder = 2, IsActive = true },
            new SettingOption { Id = 28, GroupKey = "ReferrerTypes", Title = "مرکز درمانی", Value = "مرکز درمانی", SortOrder = 3, IsActive = true },
            new SettingOption { Id = 29, GroupKey = "ReferrerTypes", Title = "معرف داخلی", Value = "معرف داخلی", SortOrder = 4, IsActive = true },
            new SettingOption { Id = 30, GroupKey = "ReferrerTypes", Title = "سایر", Value = "سایر", SortOrder = 99, IsActive = true },
            new SettingOption { Id = 31, GroupKey = "PaymentReasons", Title = "ارجاع بیمار", Value = "ارجاع بیمار", SortOrder = 1, IsActive = true },
            new SettingOption { Id = 32, GroupKey = "PaymentReasons", Title = "عمل جراحی", Value = "عمل جراحی", SortOrder = 2, IsActive = true },
            new SettingOption { Id = 33, GroupKey = "PaymentReasons", Title = "هوم‌کر", Value = "هوم‌کر", SortOrder = 3, IsActive = true },
            new SettingOption { Id = 34, GroupKey = "PaymentReasons", Title = "بستری", Value = "بستری", SortOrder = 4, IsActive = true },
            new SettingOption { Id = 35, GroupKey = "PaymentReasons", Title = "نمونه‌برداری", Value = "نمونه‌برداری", SortOrder = 5, IsActive = true },
            new SettingOption { Id = 36, GroupKey = "PaymentReasons", Title = "خدمات درمانی", Value = "خدمات درمانی", SortOrder = 6, IsActive = true },
            new SettingOption { Id = 37, GroupKey = "PaymentReasons", Title = "سایر", Value = "سایر", SortOrder = 99, IsActive = true },
            new SettingOption { Id = 38, GroupKey = "PaymentStatuses", Title = "در انتظار پرداخت", Value = "در انتظار پرداخت", SortOrder = 1, IsActive = true },
            new SettingOption { Id = 39, GroupKey = "PaymentStatuses", Title = "پرداخت شده", Value = "پرداخت شده", SortOrder = 2, IsActive = true },
            new SettingOption { Id = 40, GroupKey = "PaymentStatuses", Title = "لغو شده", Value = "لغو شده", SortOrder = 3, IsActive = true },
            new SettingOption { Id = 41, GroupKey = "PaymentStatuses", Title = "نیازمند بررسی", Value = "نیازمند بررسی", SortOrder = 4, IsActive = true },
            new SettingOption { Id = 42, GroupKey = "ReferralTypes", Title = "سونوگرافی", Value = "سونوگرافی", SortOrder = 1, IsActive = true },
            new SettingOption { Id = 43, GroupKey = "ReferralTypes", Title = "CT Scan", Value = "CT Scan", SortOrder = 2, IsActive = true },
            new SettingOption { Id = 44, GroupKey = "ReferralTypes", Title = "آزمایشگاه", Value = "آزمایشگاه", SortOrder = 3, IsActive = true },
            new SettingOption { Id = 45, GroupKey = "ReferralTypes", Title = "نمونه‌برداری", Value = "نمونه‌برداری", SortOrder = 4, IsActive = true },
            new SettingOption { Id = 46, GroupKey = "ReferralTypes", Title = "فیزیوتراپی", Value = "فیزیوتراپی", SortOrder = 5, IsActive = true },
            new SettingOption { Id = 47, GroupKey = "ReferralTypes", Title = "بستری", Value = "بستری", SortOrder = 6, IsActive = true },
            new SettingOption { Id = 48, GroupKey = "ReferralTypes", Title = "هوم‌کر", Value = "هوم‌کر", SortOrder = 7, IsActive = true },
            new SettingOption { Id = 49, GroupKey = "ReferralTypes", Title = "ویزیت پزشک", Value = "ویزیت پزشک", SortOrder = 8, IsActive = true },
            new SettingOption { Id = 50, GroupKey = "ReferralTypes", Title = "مشاوره", Value = "مشاوره", SortOrder = 9, IsActive = true },
            new SettingOption { Id = 51, GroupKey = "ReferralTypes", Title = "سایر", Value = "سایر", SortOrder = 99, IsActive = true },
            new SettingOption { Id = 52, GroupKey = "Priorities", Title = "عادی", Value = "عادی", SortOrder = 1, IsActive = true },
            new SettingOption { Id = 53, GroupKey = "Priorities", Title = "مهم", Value = "مهم", SortOrder = 2, IsActive = true },
            new SettingOption { Id = 54, GroupKey = "Priorities", Title = "فوری", Value = "فوری", SortOrder = 3, IsActive = true },
            new SettingOption { Id = 55, GroupKey = "Hospitals", Title = "عرفان نیایش", Value = "عرفان نیایش", SortOrder = 1, IsActive = true },
            new SettingOption { Id = 56, GroupKey = "Hospitals", Title = "عرفان سعادت", Value = "عرفان سعادت", SortOrder = 2, IsActive = true },
            new SettingOption { Id = 57, GroupKey = "Hospitals", Title = "پارسیان", Value = "پارسیان", SortOrder = 3, IsActive = true },
            new SettingOption { Id = 58, GroupKey = "Hospitals", Title = "تهران", Value = "تهران", SortOrder = 4, IsActive = true },
            new SettingOption { Id = 59, GroupKey = "Hospitals", Title = "هاشمی رفسنجانی", Value = "هاشمی رفسنجانی", SortOrder = 5, IsActive = true }
        );

        modelBuilder.Entity<Doctor>().HasData(
            new Doctor { Id = 1, FullName = "دکتر محمدرضا حاجی اسماعیلی", Specialty = "ICU", Mobile = "", IsActive = true },
            new Doctor { Id = 2, FullName = "پزشک عمومی", Specialty = "ویزیت عمومی", Mobile = "", IsActive = true }
        );

        modelBuilder.Entity<AppUser>().HasData(
            new AppUser { Id = 1, FullName = "مدیر سیستم", Username = "admin", Password = "123456", Role = "Admin", ProfileImagePath = "/images/default-avatar.svg", IsActive = true }
        );


        modelBuilder.Entity<Patient>()
            .HasOne(x => x.Referrer)
            .WithMany()
            .HasForeignKey(x => x.ReferrerId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<Patient>()
            .HasOne(x => x.NavigatorUser)
            .WithMany()
            .HasForeignKey(x => x.NavigatorUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PatientFile>()
            .HasOne(x => x.Patient)
            .WithMany(x => x.Files)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);



        modelBuilder.Entity<PatientContact>()
            .HasOne(x => x.Patient)
            .WithMany(x => x.Contacts)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<PatientContact>()
            .HasIndex(x => x.PatientId);

        modelBuilder.Entity<PatientFile>()
            .HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<ActivityLog>()
            .HasOne(x => x.Patient)
            .WithMany(x => x.ActivityLogs)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<ActivityLog>()
            .HasOne(x => x.AppUser)
            .WithMany()
            .HasForeignKey(x => x.AppUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<ActivityLog>()
            .Property(x => x.ActionType)
            .HasMaxLength(100);

        modelBuilder.Entity<ActivityLog>()
            .Property(x => x.EntityName)
            .HasMaxLength(100);

        modelBuilder.Entity<ActivityLog>()
            .Property(x => x.IpAddress)
            .HasMaxLength(100);

        modelBuilder.Entity<ActivityLog>()
            .Property(x => x.UserAgent)
            .HasMaxLength(512);

        modelBuilder.Entity<ActivityLog>()
            .Property(x => x.RequestPath)
            .HasMaxLength(512);

        modelBuilder.Entity<ActivityLog>()
            .Property(x => x.HttpMethod)
            .HasMaxLength(20);

        modelBuilder.Entity<ActivityLog>()
            .HasIndex(x => x.CreatedAt);

        modelBuilder.Entity<ActivityLog>()
            .HasIndex(x => new { x.EntityName, x.EntityId });

        modelBuilder.Entity<ReferrerPayment>()
            .Property(x => x.Amount)
            .HasColumnType("decimal(18,0)");

        modelBuilder.Entity<ReferrerPayment>()
            .HasOne(x => x.Referrer)
            .WithMany(x => x.Payments)
            .HasForeignKey(x => x.ReferrerId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<ReferrerPayment>()
            .HasOne(x => x.Patient)
            .WithMany(x => x.ReferrerPayments)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<ReferrerPayment>()
            .HasOne(x => x.PatientHospitalization)
            .WithMany()
            .HasForeignKey(x => x.PatientHospitalizationId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<ReferrerPayment>()
            .HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<InternalNotification>()
            .HasOne(x => x.Patient)
            .WithMany()
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<InternalNotification>()
            .HasOne(x => x.AssignedToUser)
            .WithMany()
            .HasForeignKey(x => x.AssignedToUserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<MedicalService>().HasData(
            new MedicalService { Id = 1, Title = "ویزیت پزشک", Price = 5000000, DurationMinutes = 30, IsActive = true },
            new MedicalService { Id = 2, Title = "مشاوره درمان", Price = 3000000, DurationMinutes = 20, IsActive = true },
            new MedicalService { Id = 3, Title = "ICU در منزل", Price = 0, DurationMinutes = 60, IsActive = true },
            new MedicalService { Id = 4, Title = "فالواپ پس از ترخیص", Price = 0, DurationMinutes = 15, IsActive = true },
            new MedicalService { Id = 5, Title = "هوم‌کر / مراقبت در منزل", Price = 0, DurationMinutes = 60, IsActive = true },
            new MedicalService { Id = 6, Title = "CT Scan", Price = 0, DurationMinutes = 30, IsActive = true },
            new MedicalService { Id = 7, Title = "نمونه‌برداری", Price = 0, DurationMinutes = 30, IsActive = true },
            new MedicalService { Id = 8, Title = "آزمایشگاه", Price = 0, DurationMinutes = 20, IsActive = true }
        );
    }
}
