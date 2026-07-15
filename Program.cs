using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;
using NikanCRM.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<NikanCRM.Services.IAuditLogService, NikanCRM.Services.AuditLogService>();
builder.Services.AddScoped<NikanCRM.Services.IActivityLogQueryService, NikanCRM.Services.ActivityLogQueryService>();
builder.Services.AddScoped<NikanCRM.Services.IPatientService, NikanCRM.Services.PatientService>();
builder.Services.AddScoped<NikanCRM.Services.IAdmissionService, NikanCRM.Services.AdmissionService>();
builder.Services.AddScoped<NikanCRM.Services.IFollowUpService, NikanCRM.Services.FollowUpService>();
builder.Services.AddScoped<NikanCRM.Services.IPrescriptionRequestService, NikanCRM.Services.PrescriptionRequestService>();
builder.Services.Configure<NikanCRM.Services.SmsOptions>(builder.Configuration.GetSection("Sms"));
builder.Services.AddScoped<NikanCRM.Services.ISmsSettingsService, NikanCRM.Services.SmsSettingsService>();
builder.Services.AddHttpClient<NikanCRM.Services.ISmsService, NikanCRM.Services.MelipayamakSmsService>();
builder.Services.AddScoped<NikanCRM.Services.INotificationDispatcher, NikanCRM.Services.NotificationDispatcher>();
builder.Services.AddSingleton<NikanCRM.Services.ISystemClock, NikanCRM.Services.SystemClock>();
builder.Services.AddHostedService<NikanCRM.Services.MeetingReminderWorker>();
builder.Services.AddHostedService<NikanCRM.Services.NotificationQueueWorker>();
builder.Services.AddControllersWithViews();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});


builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/Login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

// Auto-create database on first run. This is useful for Docker/Linux publish when the database is empty.
// For production with migrations, set AutoCreateDatabase=false in environment variables.
var autoCreateDatabase = builder.Configuration.GetValue<bool?>("AutoCreateDatabase") ?? true;
if (autoCreateDatabase)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    const int maxTry = 30;
    for (var i = 1; i <= maxTry; i++)
    {
        try
        {
            db.Database.EnsureCreated();
            await EnsureAdditionalSchemaAsync(db);
            await EnsureInitialAdminAsync(db, builder.Configuration);
            await EnsureOperationalUsersAsync(db);
            Console.WriteLine("Database is ready.");
            break;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Database is not ready yet. Try {i}/{maxTry}. Error: {ex.Message}");
            if (i == maxTry) throw;
            Thread.Sleep(3000);
        }
    }
}


if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

// در زمان توسعه اگر Certificate مشکل داشت، این خط را می‌توانی کامنت کنی.
// // app.UseHttpsRedirection();
app.UseForwardedHeaders();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseStatusCodePagesWithReExecute("/Error/NotFound");
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var role = context.User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        var serviceDomains = context.User.FindFirst("ServiceDomains")?.Value;
        var path = context.Request.Path;
        if (!IsPathAllowedForRole(path, role, serviceDomains))
        {
            context.Response.Redirect(GetDefaultPathForRole(role, serviceDomains));
            return;
        }
    }
    await next();
});

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");


// RC40 - Hospital daily visit statistics schema (idempotent)
using (var rc40Scope = app.Services.CreateScope())
{
    var rc40Db = rc40Scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await rc40Db.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[HospitalDailyVisitStatistics]', N'U') IS NULL
BEGIN
    CREATE TABLE [HospitalDailyVisitStatistics](
        [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [HospitalOptionId] int NOT NULL,
        [VisitDate] date NOT NULL,
        [DoctorId] int NULL,
        [Notes] nvarchar(1000) NULL,
        [TotalVisitedPatients] int NOT NULL CONSTRAINT [DF_HDVS_Total] DEFAULT(0),
        [PrivateNursePatientCount] int NOT NULL CONSTRAINT [DF_HDVS_PrivateNurse] DEFAULT(0),
        [CreatedByUserId] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedByUserId] int NULL,
        [UpdatedAt] datetime2 NULL,
        [IsDeleted] bit NOT NULL CONSTRAINT [DF_HDVS_IsDeleted] DEFAULT(0),
        [DeletedByUserId] int NULL,
        [DeletedAt] datetime2 NULL,
        [DeleteReason] nvarchar(500) NULL,
        CONSTRAINT [FK_HDVS_Hospital] FOREIGN KEY ([HospitalOptionId]) REFERENCES [SettingOptions]([Id]),
        CONSTRAINT [FK_HDVS_Doctor] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors]([Id]),
        CONSTRAINT [FK_HDVS_CreatedBy] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AppUsers]([Id]),
        CONSTRAINT [FK_HDVS_UpdatedBy] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [AppUsers]([Id]),
        CONSTRAINT [FK_HDVS_DeletedBy] FOREIGN KEY ([DeletedByUserId]) REFERENCES [AppUsers]([Id])
    );
END;
IF COL_LENGTH('HospitalDailyVisitStatistics','PrivateNursePatientCount') IS NULL
    ALTER TABLE [HospitalDailyVisitStatistics] ADD [PrivateNursePatientCount] int NOT NULL CONSTRAINT [DF_HDVS_PrivateNurse] DEFAULT(0);
IF OBJECT_ID(N'[HospitalDailyVisitStatisticItems]', N'U') IS NULL
BEGIN
    CREATE TABLE [HospitalDailyVisitStatisticItems](
        [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [HospitalDailyVisitStatisticId] int NOT NULL,
        [HospitalDepartmentId] int NOT NULL,
        [VisitedPatientCount] int NOT NULL CONSTRAINT [DF_HDVSI_Count] DEFAULT(0),
        CONSTRAINT [FK_HDVSI_Statistic] FOREIGN KEY ([HospitalDailyVisitStatisticId]) REFERENCES [HospitalDailyVisitStatistics]([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_HDVSI_Department] FOREIGN KEY ([HospitalDepartmentId]) REFERENCES [HospitalDepartments]([Id])
    );
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_HDVS_Hospital_Date_Active' AND object_id = OBJECT_ID('HospitalDailyVisitStatistics'))
    CREATE UNIQUE INDEX [UX_HDVS_Hospital_Date_Active] ON [HospitalDailyVisitStatistics]([HospitalOptionId],[VisitDate]) WHERE [IsDeleted]=0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_HDVSI_Statistic' AND object_id = OBJECT_ID('HospitalDailyVisitStatisticItems'))
    CREATE INDEX [IX_HDVSI_Statistic] ON [HospitalDailyVisitStatisticItems]([HospitalDailyVisitStatisticId]);
");
}


// RC41 - Meetings, in-app and SMS reminders (idempotent schema)
using (var rc41Scope = app.Services.CreateScope())
{
    var db = rc41Scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[Meetings]',N'U') IS NULL
BEGIN
 CREATE TABLE [Meetings]([Id]int IDENTITY PRIMARY KEY,[Title]nvarchar(250) NOT NULL,[StartAt]datetime2 NOT NULL,[EndAt]datetime2 NULL,[MeetingType]nvarchar(50) NOT NULL,[Priority]nvarchar(50) NOT NULL,[Location]nvarchar(300) NULL,[OnlineLink]nvarchar(500) NULL,[Description]nvarchar(2000) NULL,[CreatedByUserId]int NOT NULL,[CreatedAt]datetime2 NOT NULL,[UpdatedByUserId]int NULL,[UpdatedAt]datetime2 NULL,[IsCancelled]bit NOT NULL DEFAULT(0),[CancelledAt]datetime2 NULL,[CancelledByUserId]int NULL,[CancellationReason]nvarchar(500) NULL,[IsDeleted]bit NOT NULL DEFAULT(0),[DeletedAt]datetime2 NULL,[DeletedByUserId]int NULL,
 CONSTRAINT [FK_Meetings_CreatedBy] FOREIGN KEY([CreatedByUserId]) REFERENCES [AppUsers]([Id]),CONSTRAINT [FK_Meetings_UpdatedBy] FOREIGN KEY([UpdatedByUserId]) REFERENCES [AppUsers]([Id]),CONSTRAINT [FK_Meetings_CancelledBy] FOREIGN KEY([CancelledByUserId]) REFERENCES [AppUsers]([Id]),CONSTRAINT [FK_Meetings_DeletedBy] FOREIGN KEY([DeletedByUserId]) REFERENCES [AppUsers]([Id]));
 CREATE INDEX [IX_Meetings_StartAt_IsDeleted] ON [Meetings]([StartAt],[IsDeleted]);
END;
IF OBJECT_ID(N'[Meetings]',N'U') IS NOT NULL
   AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'[Meetings]') AND name=N'EndAt' AND is_nullable=0)
    ALTER TABLE [Meetings] ALTER COLUMN [EndAt] datetime2 NULL;
IF OBJECT_ID(N'[MeetingParticipants]',N'U') IS NULL
BEGIN
 CREATE TABLE [MeetingParticipants]([Id]int IDENTITY PRIMARY KEY,[MeetingId]int NOT NULL,[UserId]int NOT NULL,[ResponseStatus]nvarchar(30) NOT NULL,[CreatedAt]datetime2 NOT NULL,CONSTRAINT [FK_MeetingParticipants_Meeting] FOREIGN KEY([MeetingId]) REFERENCES [Meetings]([Id]) ON DELETE CASCADE,CONSTRAINT [FK_MeetingParticipants_User] FOREIGN KEY([UserId]) REFERENCES [AppUsers]([Id]));
 CREATE UNIQUE INDEX [UX_MeetingParticipants_Meeting_User] ON [MeetingParticipants]([MeetingId],[UserId]);
END;
IF OBJECT_ID(N'[MeetingReminders]',N'U') IS NULL
BEGIN
 CREATE TABLE [MeetingReminders]([Id]int IDENTITY PRIMARY KEY,[MeetingId]int NOT NULL,[MinutesBefore]int NOT NULL,[DueAt]datetime2 NOT NULL,[InAppEnabled]bit NOT NULL,[SmsEnabled]bit NOT NULL,[IsCancelled]bit NOT NULL DEFAULT(0),[IsProcessed]bit NOT NULL DEFAULT(0),[ProcessedAt]datetime2 NULL,[CreatedAt]datetime2 NOT NULL,CONSTRAINT [FK_MeetingReminders_Meeting] FOREIGN KEY([MeetingId]) REFERENCES [Meetings]([Id]) ON DELETE CASCADE);
 CREATE INDEX [IX_MeetingReminders_DueAt_IsCancelled] ON [MeetingReminders]([DueAt],[IsCancelled]);
END;
IF COL_LENGTH('MeetingReminders','IsProcessed') IS NULL ALTER TABLE [MeetingReminders] ADD [IsProcessed] bit NOT NULL CONSTRAINT [DF_MeetingReminders_IsProcessed] DEFAULT(0);
IF COL_LENGTH('MeetingReminders','ProcessedAt') IS NULL ALTER TABLE [MeetingReminders] ADD [ProcessedAt] datetime2 NULL;
IF OBJECT_ID(N'[MeetingReminderDeliveries]',N'U') IS NULL
BEGIN
 CREATE TABLE [MeetingReminderDeliveries]([Id]int IDENTITY PRIMARY KEY,[MeetingReminderId]int NOT NULL,[UserId]int NOT NULL,[MobileSnapshot]nvarchar(30) NULL,[InAppSentAt]datetime2 NULL,[SmsSentAt]datetime2 NULL,[SmsStatus]nvarchar(50) NOT NULL,[SmsError]nvarchar(1000) NULL,[SmsMessageLogId]int NULL,[CreatedAt]datetime2 NOT NULL,CONSTRAINT [FK_MeetingReminderDeliveries_Reminder] FOREIGN KEY([MeetingReminderId]) REFERENCES [MeetingReminders]([Id]) ON DELETE CASCADE,CONSTRAINT [FK_MeetingReminderDeliveries_User] FOREIGN KEY([UserId]) REFERENCES [AppUsers]([Id]),CONSTRAINT [FK_MeetingReminderDeliveries_SmsLog] FOREIGN KEY([SmsMessageLogId]) REFERENCES [SmsMessageLogs]([Id]) ON DELETE SET NULL);
 CREATE UNIQUE INDEX [UX_MeetingReminderDeliveries_Reminder_User] ON [MeetingReminderDeliveries]([MeetingReminderId],[UserId]);
END;
");
}


// RC42 - Unified notification queue (idempotent schema)
using (var rc42Scope = app.Services.CreateScope())
{
    var db = rc42Scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[NotificationQueueItems]', N'U') IS NULL
BEGIN
    CREATE TABLE [NotificationQueueItems](
        [Id] bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [UserId] int NULL,
        [MobileSnapshot] nvarchar(30) NULL,
        [Title] nvarchar(250) NOT NULL,
        [Message] nvarchar(2000) NOT NULL,
        [Priority] nvarchar(30) NOT NULL CONSTRAINT [DF_NotificationQueueItems_Priority] DEFAULT(N'عادی'),
        [Url] nvarchar(1000) NULL,
        [SendInApp] bit NOT NULL,
        [SendSms] bit NOT NULL,
        [SendAt] datetime2 NOT NULL,
        [NextAttemptAt] datetime2 NULL,
        [Status] nvarchar(30) NOT NULL,
        [RetryCount] int NOT NULL CONSTRAINT [DF_NotificationQueueItems_RetryCount] DEFAULT(0),
        [MaxRetryCount] int NOT NULL CONSTRAINT [DF_NotificationQueueItems_MaxRetryCount] DEFAULT(3),
        [LastError] nvarchar(2000) NULL,
        [EntityName] nvarchar(100) NULL,
        [EntityId] int NULL,
        [DeduplicationKey] nvarchar(220) NOT NULL,
        [CreatedByUserId] int NULL,
        [SmsMessageLogId] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ProcessingStartedAt] datetime2 NULL,
        [CompletedAt] datetime2 NULL,
        [FailedAt] datetime2 NULL,
        CONSTRAINT [FK_NotificationQueueItems_User] FOREIGN KEY([UserId]) REFERENCES [AppUsers]([Id]),
        CONSTRAINT [FK_NotificationQueueItems_CreatedBy] FOREIGN KEY([CreatedByUserId]) REFERENCES [AppUsers]([Id]),
        CONSTRAINT [FK_NotificationQueueItems_SmsLog] FOREIGN KEY([SmsMessageLogId]) REFERENCES [SmsMessageLogs]([Id]) ON DELETE SET NULL
    );
    CREATE UNIQUE INDEX [UX_NotificationQueueItems_DeduplicationKey] ON [NotificationQueueItems]([DeduplicationKey]);
    CREATE INDEX [IX_NotificationQueueItems_Status_SendAt_NextAttemptAt] ON [NotificationQueueItems]([Status],[SendAt],[NextAttemptAt]);
END;
");
}

app.Run();


static async Task EnsureInitialAdminAsync(AppDbContext db, IConfiguration configuration)
{
    var requestedUsername = (configuration["ADMIN_USERNAME"] ?? "admin").Trim();
    var password = configuration["ADMIN_PASSWORD"] ?? "123456";
    var fullName = configuration["ADMIN_FULLNAME"] ?? "مدیر سیستم";

    // Never use a fixed Id for seed lookup. Id=1 may belong to another operational user
    // in an existing production database.
    var admin = await db.AppUsers.FirstOrDefaultAsync(x => x.Role == AppRole.Admin && x.Username == requestedUsername)
        ?? await db.AppUsers.FirstOrDefaultAsync(x => x.Role == AppRole.Admin && x.Username == "admin")
        ?? await db.AppUsers.FirstOrDefaultAsync(x => x.Role == AppRole.Admin);

    if (admin == null)
    {
        var usernameTaken = await db.AppUsers.AnyAsync(x => x.Username == requestedUsername);
        var safeUsername = usernameTaken ? "admin" : requestedUsername;

        if (await db.AppUsers.AnyAsync(x => x.Username == safeUsername))
        {
            // An operational account already owns both requested and fallback usernames.
            // Do not mutate it or create a duplicate during startup.
            Console.WriteLine($"Admin seed skipped: username '{requestedUsername}' is already used by another account.");
            return;
        }

        db.AppUsers.Add(new AppUser
        {
            FullName = fullName,
            Username = safeUsername,
            Password = password,
            Role = AppRole.Admin,
            ProfileImagePath = "/images/default-avatar.svg",
            IsActive = true,
            CreatedAt = DateTime.Now
        });

        await db.SaveChangesAsync();
        return;
    }

    // Do not rename an existing admin to a username owned by another user.
    var canUseRequestedUsername = !await db.AppUsers.AnyAsync(x => x.Id != admin.Id && x.Username == requestedUsername);

    admin.FullName = fullName;
    admin.Role = AppRole.Admin;
    admin.IsActive = true;
    if (canUseRequestedUsername)
    {
        admin.Username = requestedUsername;
    }
    else
    {
        Console.WriteLine($"Admin username '{requestedUsername}' is already in use; existing admin username '{admin.Username}' was preserved.");
    }

    if (admin.Password == "123456" || string.IsNullOrWhiteSpace(admin.Password))
    {
        admin.Password = password;
    }

    if (string.IsNullOrWhiteSpace(admin.ProfileImagePath))
    {
        admin.ProfileImagePath = "/images/default-avatar.svg";
    }

    await db.SaveChangesAsync();
}


static async Task EnsureOperationalUsersAsync(AppDbContext db)
{
    async Task UpsertUserAsync(string fullName, string username, string password, string role, string mobile, string serviceDomains, string? homeCareCompanyName = null)
    {
        // Username is the stable identity for operational seed users. Matching by FullName
        // or an empty/shared mobile can accidentally select a different account.
        var user = await db.AppUsers.FirstOrDefaultAsync(x => x.Username == username);
        if (user == null && !string.IsNullOrWhiteSpace(mobile))
        {
            user = await db.AppUsers.FirstOrDefaultAsync(x => x.Mobile == mobile && x.Role == role);
        }

        if (user == null)
        {
            db.AppUsers.Add(new AppUser
            {
                FullName = fullName,
                Username = username,
                Password = password,
                Role = role,
                Mobile = mobile,
                ServiceDomains = serviceDomains,
                HomeCareCompanyName = homeCareCompanyName,
                ProfileImagePath = "/images/default-avatar.svg",
                IsActive = true,
                CreatedAt = DateTime.Now
            });
        }
        else
        {
            user.FullName = fullName;
            var usernameOwnedByAnotherUser = await db.AppUsers.AnyAsync(x => x.Id != user.Id && x.Username == username);
            if (!usernameOwnedByAnotherUser)
            {
                user.Username = username;
            }
            else
            {
                Console.WriteLine($"Operational seed username '{username}' is already in use; existing username '{user.Username}' was preserved.");
            }
            user.Role = role;
            user.Mobile = mobile;
            user.ServiceDomains = serviceDomains;
            user.HomeCareCompanyName = homeCareCompanyName;
            user.IsActive = true;
            if (string.IsNullOrWhiteSpace(user.Password)) user.Password = password;
            if (string.IsNullOrWhiteSpace(user.ProfileImagePath)) user.ProfileImagePath = "/images/default-avatar.svg";
        }
    }

    await UpsertUserAsync("راهبر درمان", "rahbar", "123456", AppRole.CareCoordinator, "", "");
    await UpsertUserAsync("آرمان آراسته", "arman.arasteh", "123456", AppRole.SpeechTherapist, "09331501036", "گفتاردرمانی");
    await UpsertUserAsync("کیمیا مهراندیش", "kimia.mehrandish", "123456", AppRole.NeuromodulationExpert, "+989935752551", "نورومدولیشن");
    await UpsertUserAsync("کاربر تست شرکت هوم‌کر", "homecare1", "123456", AppRole.HomeCareCompany, "09130000001", "هوم‌کر", "درمان با آرامش");

    async Task EnsureOptionAsync(string groupKey, string title, int sortOrder, bool isClosed = false, bool requiresRetryDate = false, bool createsNextFollowUp = false, bool showInOverdue = true)
    {
        var option = await db.SettingOptions.FirstOrDefaultAsync(x => x.GroupKey == groupKey && (x.Value == title || x.Title == title));
        if (option == null)
        {
            db.SettingOptions.Add(new SettingOption
            {
                GroupKey = groupKey,
                Title = title,
                Value = title,
                SortOrder = sortOrder,
                IsActive = true,
                IsFollowUpClosed = isClosed,
                RequiresRetryDate = requiresRetryDate,
                CreatesNextFollowUp = createsNextFollowUp,
                ShowInOverdue = showInOverdue
            });
        }
        else if (groupKey == "FollowUpStatuses")
        {
            option.IsFollowUpClosed = isClosed;
            option.RequiresRetryDate = requiresRetryDate;
            option.CreatesNextFollowUp = createsNextFollowUp;
            option.ShowInOverdue = showInOverdue;
        }
    }

    await EnsureOptionAsync("ServiceDomains", "گفتاردرمانی", 10);
    await EnsureOptionAsync("ServiceDomains", "نورومدولیشن", 11);
    await EnsureOptionAsync("ServiceDomains", "CT Scan", 12);
    await EnsureOptionAsync("ServiceDomains", "سی تی اسکن", 13);
    await EnsureOptionAsync("ServiceDomains", "سونوگرافی", 14);
    await EnsureOptionAsync("ServiceDomains", "فیزیوتراپی", 15);
    await EnsureOptionAsync("ServiceDomains", "آزمایشگاه", 16);
    await EnsureOptionAsync("ServiceDomains", "نمونه‌برداری", 17);
    await EnsureOptionAsync("ServiceDomains", "هوم‌کر", 18);

    // RC29.5.1: Home Care provider companies must be stored and managed as base values.
    // These defaults are inserted only when missing, so admins can edit/deactivate/add companies from Base Values.
    await EnsureOptionAsync("HomeCareCompanies", "نیکان سلامت", 10);
    await EnsureOptionAsync("HomeCareCompanies", "درمان با آرامش", 15);
    await EnsureOptionAsync("HomeCareCompanies", "شرکت همکار", 20);
    await EnsureOptionAsync("HomeCareCompanies", "سایر", 99);

    await EnsureOptionAsync("ReferralTypes", "گفتاردرمانی", 10);
    await EnsureOptionAsync("ReferralTypes", "نورومدولیشن", 11);
    await EnsureOptionAsync("ReferralTypes", "CT Scan", 12);
    await EnsureOptionAsync("DestinationUnits", "گفتاردرمانی", 10);
    await EnsureOptionAsync("DestinationUnits", "نورومدولیشن", 11);
    await EnsureOptionAsync("DestinationUnits", "CT Scan", 12);

    await EnsureOptionAsync("FollowUpReasons", "سه روز بعد از ترخیص", 10);
    await EnsureOptionAsync("FollowUpReasons", "یک هفته بعد از ترخیص", 20);
    await EnsureOptionAsync("FollowUpReasons", "دو هفته بعد از ترخیص", 30);
    await EnsureOptionAsync("FollowUpReasons", "یک ماه بعد از ترخیص", 40);
    await EnsureOptionAsync("FollowUpReasons", "پیگیری وضعیت عمومی بیمار", 50);
    await EnsureOptionAsync("FollowUpReasons", "پیگیری مصرف دارو", 60);
    await EnsureOptionAsync("FollowUpReasons", "پیگیری عوارض پس از ترخیص", 70);
    await EnsureOptionAsync("FollowUpReasons", "پیگیری نتیجه آزمایش", 80);
    await EnsureOptionAsync("FollowUpReasons", "پیگیری نتیجه CT / تصویربرداری", 90);
    await EnsureOptionAsync("FollowUpReasons", "پیگیری گزارش هوم‌کر", 100);
    await EnsureOptionAsync("FollowUpReasons", "هماهنگی ویزیت بعدی", 110);
    await EnsureOptionAsync("FollowUpReasons", "بنابر درخواست بیمار", 120);
    await EnsureOptionAsync("FollowUpReasons", "بنابر درخواست خانواده", 130);
    await EnsureOptionAsync("FollowUpReasons", "بنابر دستور پزشک", 140);
    await EnsureOptionAsync("FollowUpReasons", "تماس مجدد به علت عدم پاسخگویی", 150);
    await EnsureOptionAsync("FollowUpStatuses", "در انتظار انجام", 10, showInOverdue: true);
    await EnsureOptionAsync("FollowUpStatuses", "در حال انجام", 20, showInOverdue: false);
    await EnsureOptionAsync("FollowUpStatuses", "تماس گرفته شد", 30, isClosed: true, showInOverdue: false);
    await EnsureOptionAsync("FollowUpStatuses", "پاسخ نداد", 40, isClosed: true, showInOverdue: false);
    await EnsureOptionAsync("FollowUpStatuses", "نیاز به تماس مجدد", 50, requiresRetryDate: true, showInOverdue: false);
    await EnsureOptionAsync("FollowUpStatuses", "ارجاع به پزشک", 60, isClosed: true, showInOverdue: false);
    await EnsureOptionAsync("FollowUpStatuses", "انجام شد", 70, isClosed: true, createsNextFollowUp: true, showInOverdue: false);
    await EnsureOptionAsync("FollowUpStatuses", "لغو شد", 80, isClosed: true, showInOverdue: false);

    await EnsureOptionAsync("FollowUpSubjects", "۳ روز بعد از ترخیص", 10);
    await EnsureOptionAsync("FollowUpSubjects", "یک هفته بعد از ترخیص", 20);
    await EnsureOptionAsync("FollowUpSubjects", "دو هفته بعد از ترخیص", 30);
    await EnsureOptionAsync("FollowUpSubjects", "یک ماه بعد از ترخیص", 40);
    await EnsureOptionAsync("FollowUpSubjects", "سه ماه بعد از ترخیص", 50);
    await EnsureOptionAsync("FollowUpSubjects", "۶ ماه بعد از ترخیص", 60);
    await EnsureOptionAsync("FollowUpSubjects", "سالیانه", 70);
    await EnsureOptionAsync("FollowUpSubjects", "سایر", 99);

    // پاکسازی داده‌های قدیمی Subject در فالواپ‌ها؛ از این به بعد Subject باید دقیقاً یکی از آیتم‌های Lookup باشد.
    await db.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[FollowUps]', N'U') IS NOT NULL
BEGIN
    -- نرمال‌سازی امن موضوعات فالواپ.
    -- نکته مهم: شرط عمومی «ماه بعد» نباید قبل از «سه ماه/شش ماه» اجرا شود؛ وگرنه همه ماه‌ها به «یک ماه» تبدیل می‌شوند.
    -- برای رکوردهایی که در توضیحات ایمپورت، نوع فالواپ اصلی را دارند نیز از همان توضیحات برای اصلاح استفاده می‌کنیم.

    UPDATE [FollowUps] SET [Subject] = N'۳ روز بعد از ترخیص'
    WHERE ([Subject] IS NOT NULL AND ([Subject] LIKE N'%سه روز%' OR [Subject] LIKE N'%3 روز%' OR [Subject] LIKE N'%۳ روز%'))
       OR ([Description] IS NOT NULL AND ([Description] LIKE N'%نوع فالواپ:%سه روز%' OR [Description] LIKE N'%نوع فالواپ:%3 روز%' OR [Description] LIKE N'%نوع فالواپ:%۳ روز%'));

    UPDATE [FollowUps] SET [Subject] = N'یک هفته بعد از ترخیص'
    WHERE ([Subject] IS NOT NULL AND ([Subject] LIKE N'%یک هفته%' OR [Subject] LIKE N'%هفت روز%' OR [Subject] LIKE N'%7 روز%' OR [Subject] LIKE N'%۷ روز%'))
       OR ([Description] IS NOT NULL AND ([Description] LIKE N'%نوع فالواپ:%یک هفته%' OR [Description] LIKE N'%نوع فالواپ:%هفت روز%' OR [Description] LIKE N'%نوع فالواپ:%7 روز%' OR [Description] LIKE N'%نوع فالواپ:%۷ روز%'));

    UPDATE [FollowUps] SET [Subject] = N'دو هفته بعد از ترخیص'
    WHERE ([Subject] IS NOT NULL AND ([Subject] LIKE N'%دو هفته%' OR [Subject] LIKE N'%دوهفته%' OR [Subject] LIKE N'%چهارده%' OR [Subject] LIKE N'%14 روز%' OR [Subject] LIKE N'%۱۴ روز%'))
       OR ([Description] IS NOT NULL AND ([Description] LIKE N'%نوع فالواپ:%دو هفته%' OR [Description] LIKE N'%نوع فالواپ:%دوهفته%' OR [Description] LIKE N'%نوع فالواپ:%چهارده%' OR [Description] LIKE N'%نوع فالواپ:%14 روز%' OR [Description] LIKE N'%نوع فالواپ:%۱۴ روز%'));

    UPDATE [FollowUps] SET [Subject] = N'سه ماه بعد از ترخیص'
    WHERE ([Subject] IS NOT NULL AND [Subject] LIKE N'%سه ماه%')
       OR ([Description] IS NOT NULL AND [Description] LIKE N'%نوع فالواپ:%سه ماه%');

    UPDATE [FollowUps] SET [Subject] = N'۶ ماه بعد از ترخیص'
    WHERE ([Subject] IS NOT NULL AND ([Subject] LIKE N'%شش ماه%' OR [Subject] LIKE N'%۶ ماه%' OR [Subject] LIKE N'%6 ماه%'))
       OR ([Description] IS NOT NULL AND ([Description] LIKE N'%نوع فالواپ:%شش ماه%' OR [Description] LIKE N'%نوع فالواپ:%۶ ماه%' OR [Description] LIKE N'%نوع فالواپ:%6 ماه%'));

    UPDATE [FollowUps] SET [Subject] = N'یک ماه بعد از ترخیص'
    WHERE (([Subject] IS NOT NULL AND ([Subject] LIKE N'%یک ماه%' OR [Subject] LIKE N'%ماه بعد%'))
        OR ([Description] IS NOT NULL AND ([Description] LIKE N'%نوع فالواپ:%یک ماه%' OR [Description] LIKE N'%نوع فالواپ:%ماه بعد%')))
      AND ([Description] IS NULL OR ([Description] NOT LIKE N'%نوع فالواپ:%سه ماه%' AND [Description] NOT LIKE N'%نوع فالواپ:%شش ماه%' AND [Description] NOT LIKE N'%نوع فالواپ:%۶ ماه%' AND [Description] NOT LIKE N'%نوع فالواپ:%6 ماه%'))
      AND ([Subject] IS NULL OR ([Subject] NOT LIKE N'%سه ماه%' AND [Subject] NOT LIKE N'%شش ماه%' AND [Subject] NOT LIKE N'%۶ ماه%' AND [Subject] NOT LIKE N'%6 ماه%'));

    UPDATE [FollowUps] SET [Subject] = N'سالیانه'
    WHERE ([Subject] IS NOT NULL AND ([Subject] LIKE N'%سالیانه%' OR [Subject] LIKE N'%سال%'))
       OR ([Description] IS NOT NULL AND ([Description] LIKE N'%نوع فالواپ:%سالیانه%' OR [Description] LIKE N'%نوع فالواپ:%سال%'));
END
");

    await EnsureOptionAsync("DocumentTypes", "نتیجه آزمایش", 10);
    await EnsureOptionAsync("DocumentTypes", "CT Scan", 20);
    await EnsureOptionAsync("DocumentTypes", "سونوگرافی", 30);
    await EnsureOptionAsync("DocumentTypes", "نسخه پزشک", 40);
    await EnsureOptionAsync("DocumentTypes", "نامه ترخیص", 50);
    await EnsureOptionAsync("DocumentTypes", "خلاصه پرونده", 60);
    await EnsureOptionAsync("DocumentTypes", "شرح حال", 70);
    await EnsureOptionAsync("DocumentTypes", "تصویر زخم", 80);
    await EnsureOptionAsync("DocumentTypes", "گزارش هوم‌کر", 90);
    await EnsureOptionAsync("DocumentTypes", "گزارش پرستار", 100);
    await EnsureOptionAsync("DocumentTypes", "سایر", 999);

    // اطلاعات پرداخت پیش‌فرض نیکان سلامت؛ مدیر سیستم می‌تواند مقدارها را از بخش «مقادیر پایه > اطلاعات پرداخت» ویرایش کند.
    await EnsureOptionAsync("PaymentInfo", "نام بانک", 10);
    await EnsureOptionAsync("PaymentInfo", "نام صاحب حساب", 20);
    await EnsureOptionAsync("PaymentInfo", "شماره کارت", 30);
    await EnsureOptionAsync("PaymentInfo", "شماره شبا", 40);
    await EnsureOptionAsync("PaymentInfo", "شماره حساب", 50);
    await EnsureOptionAsync("PaymentInfo", "متن راهنمای پرداخت", 60);

    if (!await db.SettingOptions.AnyAsync(x => x.GroupKey == "FollowUpSettings" && (x.Title == "تعداد روز پیش‌فرض فالواپ بعد از ترخیص" || x.Value == "DefaultDischargeFollowUpDays")))
    {
        db.SettingOptions.Add(new SettingOption
        {
            GroupKey = "FollowUpSettings",
            Title = "تعداد روز پیش‌فرض فالواپ بعد از ترخیص",
            Value = "3",
            SortOrder = 10,
            IsActive = true,
            Description = "این عدد در فرم ترخیص به‌صورت پیش‌فرض نمایش داده می‌شود و برای هر بیمار قابل تغییر است."
        });
    }

    if (!await db.MedicalServices.AnyAsync(x => x.Title == "گفتاردرمانی"))
        db.MedicalServices.Add(new MedicalService { Title = "گفتاردرمانی", Description = "خدمت تخصصی گفتاردرمانی", Price = 0, IsActive = true });

    if (!await db.MedicalServices.AnyAsync(x => x.Title == "نورومدولیشن"))
        db.MedicalServices.Add(new MedicalService { Title = "نورومدولیشن", Description = "خدمت تخصصی نورومدولیشن", Price = 0, IsActive = true });

    if (!await db.MedicalServices.AnyAsync(x => x.Title == "CT Scan"))
        db.MedicalServices.Add(new MedicalService { Title = "CT Scan", Description = "خدمت تصویربرداری CT Scan / سی تی اسکن", Price = 0, IsActive = true });

    if (!await db.MedicalServices.AnyAsync(x => x.Title == "نسخه‌نویسی / مشاوره نسخه"))
        db.MedicalServices.Add(new MedicalService { Title = "نسخه‌نویسی / مشاوره نسخه", Description = "تعرفه پیش‌فرض درخواست نسخه و مشاوره نسخه", Price = 0, IsActive = true });

    if (!await db.MedicalServices.AnyAsync(x => x.Title == "پرستار خصوصی"))
        db.MedicalServices.Add(new MedicalService { Title = "پرستار خصوصی", Description = "ثبت استفاده از پرستار خصوصی داخل بیمارستان یا منزل", Price = 0, IsActive = true });

    if (!await db.SmsTemplates.AnyAsync(x => x.Code == "PrescriptionTrackingCode"))
        db.SmsTemplates.Add(new SmsTemplate
        {
            Code = "PrescriptionTrackingCode",
            Title = "ارسال کد رهگیری نسخه",
            MessageType = "کد رهگیری نسخه",
            Body = "بیمار گرامی، نسخه شما در سامانه ثبت شد. کد رهگیری نسخه: {{TrackingCode}} - نیکان سلامت",
            UsePattern = false,
            IsActive = true,
            CreatedAt = DateTime.Now
        });

    if (!await db.SmsTemplates.AnyAsync(x => x.Code == "PublicPrescriptionRequestReceived"))
        db.SmsTemplates.Add(new SmsTemplate
        {
            Code = "PublicPrescriptionRequestReceived",
            Title = "ثبت درخواست عمومی نسخه",
            MessageType = "ثبت درخواست عمومی نسخه",
            Body = "درخواست نسخه شما با موفقیت در سامانه نیکان سلامت ثبت شد.\nکد رهگیری: {{RequestCode}}\nبرای پیگیری وضعیت درخواست و مشاهده نسخه پس از آماده شدن، از لینک زیر استفاده کنید:\n{{TrackingLink}}\nنیکان سلامت",
            UsePattern = false,
            IsActive = true,
            CreatedAt = DateTime.Now
        });

    await db.SaveChangesAsync();
}

static async Task EnsureAdditionalSchemaAsync(AppDbContext db)
{
    await db.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'[HospitalDepartments]', N'U') IS NULL
BEGIN
    CREATE TABLE [HospitalDepartments] (
        [Id] int NOT NULL IDENTITY,
        [HospitalOptionId] int NOT NULL,
        [Title] nvarchar(max) NOT NULL,
        [SortOrder] int NOT NULL,
        [IsActive] bit NOT NULL,
        [Description] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_HospitalDepartments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_HospitalDepartments_SettingOptions_HospitalOptionId] FOREIGN KEY ([HospitalOptionId]) REFERENCES [SettingOptions] ([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_HospitalDepartments_HospitalOptionId] ON [HospitalDepartments] ([HospitalOptionId]);
END

IF COL_LENGTH('AppUsers', 'Mobile') IS NULL
BEGIN
    ALTER TABLE [AppUsers] ADD [Mobile] nvarchar(max) NULL;
END

IF COL_LENGTH('AppUsers', 'ServiceDomains') IS NULL
BEGIN
    ALTER TABLE [AppUsers] ADD [ServiceDomains] nvarchar(max) NULL;
END

IF COL_LENGTH('AppUsers', 'HospitalScope') IS NULL
BEGIN
    ALTER TABLE [AppUsers] ADD [HospitalScope] nvarchar(max) NULL;
END

IF COL_LENGTH('AppUsers', 'HomeCareCompanyName') IS NULL
BEGIN
    ALTER TABLE [AppUsers] ADD [HomeCareCompanyName] nvarchar(200) NULL;
END

IF OBJECT_ID(N'[Patients]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('Patients', 'FollowUpPreferredMobile') IS NULL
        ALTER TABLE [Patients] ADD [FollowUpPreferredMobile] nvarchar(max) NULL;
    IF COL_LENGTH('Patients', 'FollowUpContactName') IS NULL
        ALTER TABLE [Patients] ADD [FollowUpContactName] nvarchar(max) NULL;
    IF COL_LENGTH('Patients', 'FollowUpContactRelation') IS NULL
        ALTER TABLE [Patients] ADD [FollowUpContactRelation] nvarchar(max) NULL;
END


IF OBJECT_ID(N'[PatientHospitalizations]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('PatientHospitalizations', 'ReferrerId') IS NULL
        ALTER TABLE [PatientHospitalizations] ADD [ReferrerId] int NULL;
    IF COL_LENGTH('PatientHospitalizations', 'EntrySource') IS NULL
        ALTER TABLE [PatientHospitalizations] ADD [EntrySource] nvarchar(max) NULL;
    IF COL_LENGTH('PatientHospitalizations', 'ReferrerDescription') IS NULL
        ALTER TABLE [PatientHospitalizations] ADD [ReferrerDescription] nvarchar(max) NULL;
END

IF OBJECT_ID(N'[PatientHospitalizations]', N'U') IS NOT NULL AND OBJECT_ID(N'[Referrers]', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PatientHospitalizations_ReferrerId' AND object_id = OBJECT_ID('PatientHospitalizations'))
        CREATE INDEX [IX_PatientHospitalizations_ReferrerId] ON [PatientHospitalizations] ([ReferrerId]);
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_PatientHospitalizations_Referrers_ReferrerId')
        ALTER TABLE [PatientHospitalizations] ADD CONSTRAINT [FK_PatientHospitalizations_Referrers_ReferrerId] FOREIGN KEY ([ReferrerId]) REFERENCES [Referrers] ([Id]) ON DELETE NO ACTION;
END

IF OBJECT_ID(N'[ReferrerPayments]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('ReferrerPayments', 'PatientHospitalizationId') IS NULL
        ALTER TABLE [ReferrerPayments] ADD [PatientHospitalizationId] int NULL;
END

IF OBJECT_ID(N'[ReferrerPayments]', N'U') IS NOT NULL AND OBJECT_ID(N'[PatientHospitalizations]', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ReferrerPayments_PatientHospitalizationId' AND object_id = OBJECT_ID('ReferrerPayments'))
        CREATE INDEX [IX_ReferrerPayments_PatientHospitalizationId] ON [ReferrerPayments] ([PatientHospitalizationId]);
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_ReferrerPayments_PatientHospitalizations_PatientHospitalizationId')
        ALTER TABLE [ReferrerPayments] ADD CONSTRAINT [FK_ReferrerPayments_PatientHospitalizations_PatientHospitalizationId] FOREIGN KEY ([PatientHospitalizationId]) REFERENCES [PatientHospitalizations] ([Id]) ON DELETE NO ACTION;
END

IF OBJECT_ID(N'[PatientServiceRecords]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('PatientServiceRecords', 'IsRecurring') IS NULL
        ALTER TABLE [PatientServiceRecords] ADD [IsRecurring] bit NOT NULL CONSTRAINT [DF_PatientServiceRecords_IsRecurring] DEFAULT(0);
    IF COL_LENGTH('PatientServiceRecords', 'RecurrencePattern') IS NULL
        ALTER TABLE [PatientServiceRecords] ADD [RecurrencePattern] nvarchar(max) NULL;
    IF COL_LENGTH('PatientServiceRecords', 'RecurrenceStartDate') IS NULL
        ALTER TABLE [PatientServiceRecords] ADD [RecurrenceStartDate] datetime2 NULL;
    IF COL_LENGTH('PatientServiceRecords', 'RecurrenceEndDate') IS NULL
        ALTER TABLE [PatientServiceRecords] ADD [RecurrenceEndDate] datetime2 NULL;
    IF COL_LENGTH('PatientServiceRecords', 'RecurrenceCount') IS NULL
        ALTER TABLE [PatientServiceRecords] ADD [RecurrenceCount] int NULL;
    IF COL_LENGTH('PatientServiceRecords', 'RecurringGroupId') IS NULL
        ALTER TABLE [PatientServiceRecords] ADD [RecurringGroupId] nvarchar(max) NULL;
    IF COL_LENGTH('PatientServiceRecords', 'SessionNumber') IS NULL
        ALTER TABLE [PatientServiceRecords] ADD [SessionNumber] int NULL;
    IF COL_LENGTH('PatientServiceRecords', 'TotalSessions') IS NULL
        ALTER TABLE [PatientServiceRecords] ADD [TotalSessions] int NULL;
    IF COL_LENGTH('PatientServiceRecords', 'ServiceProviderName') IS NULL
        ALTER TABLE [PatientServiceRecords] ADD [ServiceProviderName] nvarchar(160) NULL;
    IF COL_LENGTH('PatientServiceRecords', 'ServiceLocation') IS NULL
        ALTER TABLE [PatientServiceRecords] ADD [ServiceLocation] nvarchar(80) NULL;
    IF COL_LENGTH('PatientServiceRecords', 'ServiceLocationOther') IS NULL
        ALTER TABLE [PatientServiceRecords] ADD [ServiceLocationOther] nvarchar(250) NULL;

    -- RC31.7.1: old service records do not have ServiceLocation.
    -- Keep new-form validation required, but make old data safe for dashboards/reports.
    IF COL_LENGTH('PatientServiceRecords', 'ServiceLocation') IS NOT NULL
        UPDATE [PatientServiceRecords]
        SET [ServiceLocation] = N'ثبت نشده'
        WHERE [ServiceLocation] IS NULL;
    IF COL_LENGTH('PatientServiceRecords', 'PrivateNurseName') IS NULL
        ALTER TABLE [PatientServiceRecords] ADD [PrivateNurseName] nvarchar(120) NULL;
    IF COL_LENGTH('PatientServiceRecords', 'PrivateNurseMobile') IS NULL
        ALTER TABLE [PatientServiceRecords] ADD [PrivateNurseMobile] nvarchar(20) NULL;
    IF COL_LENGTH('PatientServiceRecords', 'PrivateNurseShift') IS NULL
        ALTER TABLE [PatientServiceRecords] ADD [PrivateNurseShift] nvarchar(50) NULL;
    IF COL_LENGTH('PatientServiceRecords', 'PrivateNurseStartDate') IS NULL
        ALTER TABLE [PatientServiceRecords] ADD [PrivateNurseStartDate] datetime2 NULL;
    IF COL_LENGTH('PatientServiceRecords', 'PrivateNurseEndDate') IS NULL
        ALTER TABLE [PatientServiceRecords] ADD [PrivateNurseEndDate] datetime2 NULL;
    IF COL_LENGTH('PatientServiceRecords', 'PrivateNurseAgreedAmount') IS NULL
        ALTER TABLE [PatientServiceRecords] ADD [PrivateNurseAgreedAmount] decimal(18,0) NULL;
END



IF OBJECT_ID(N'[PatientReferrals]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('PatientReferrals', 'IsRecurring') IS NULL
        ALTER TABLE [PatientReferrals] ADD [IsRecurring] bit NOT NULL CONSTRAINT [DF_PatientReferrals_IsRecurring] DEFAULT(0);
    IF COL_LENGTH('PatientReferrals', 'RecurrencePattern') IS NULL
        ALTER TABLE [PatientReferrals] ADD [RecurrencePattern] nvarchar(max) NULL;
    IF COL_LENGTH('PatientReferrals', 'RecurrenceStartDate') IS NULL
        ALTER TABLE [PatientReferrals] ADD [RecurrenceStartDate] datetime2 NULL;
    IF COL_LENGTH('PatientReferrals', 'RecurrenceEndDate') IS NULL
        ALTER TABLE [PatientReferrals] ADD [RecurrenceEndDate] datetime2 NULL;
    IF COL_LENGTH('PatientReferrals', 'RecurrenceCount') IS NULL
        ALTER TABLE [PatientReferrals] ADD [RecurrenceCount] int NULL;
    IF COL_LENGTH('PatientReferrals', 'RecurringGroupId') IS NULL
        ALTER TABLE [PatientReferrals] ADD [RecurringGroupId] nvarchar(max) NULL;
END

IF OBJECT_ID(N'[PatientServiceRecords]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('PatientServiceRecords', 'PatientReferralId') IS NULL
        ALTER TABLE [PatientServiceRecords] ADD [PatientReferralId] int NULL;
END

IF OBJECT_ID(N'[PatientServiceRecords]', N'U') IS NOT NULL AND OBJECT_ID(N'[PatientReferrals]', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_PatientServiceRecords_PatientReferrals_PatientReferralId')
        ALTER TABLE [PatientServiceRecords] ADD CONSTRAINT [FK_PatientServiceRecords_PatientReferrals_PatientReferralId] FOREIGN KEY ([PatientReferralId]) REFERENCES [PatientReferrals] ([Id]) ON DELETE NO ACTION;
END

IF OBJECT_ID(N'[PatientMedicalHistories]', N'U') IS NULL
BEGIN
    CREATE TABLE [PatientMedicalHistories] (
        [Id] int NOT NULL IDENTITY,
        [PatientId] int NOT NULL,
        [ChiefComplaint] nvarchar(max) NULL,
        [PresentIllness] nvarchar(max) NULL,
        [PastMedicalHistory] nvarchar(max) NULL,
        [Medications] nvarchar(max) NULL,
        [Allergies] nvarchar(max) NULL,
        [SurgicalHistory] nvarchar(max) NULL,
        [DoctorNote] nvarchar(max) NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PatientMedicalHistories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PatientMedicalHistories_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
    CREATE UNIQUE INDEX [IX_PatientMedicalHistories_PatientId] ON [PatientMedicalHistories] ([PatientId]);
END

IF OBJECT_ID(N'[PatientLabTests]', N'U') IS NULL
BEGIN
    CREATE TABLE [PatientLabTests] (
        [Id] int NOT NULL IDENTITY,
        [PatientId] int NOT NULL,
        [TestName] nvarchar(max) NOT NULL,
        [TestDate] datetime2 NOT NULL,
        [Value] decimal(18,2) NOT NULL,
        [Unit] nvarchar(max) NULL,
        [ReferenceRange] nvarchar(max) NULL,
        [Note] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PatientLabTests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PatientLabTests_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_PatientLabTests_PatientId] ON [PatientLabTests] ([PatientId]);
END


IF OBJECT_ID(N'[PatientReferrals]', N'U') IS NULL
BEGIN
    CREATE TABLE [PatientReferrals] (
        [Id] int NOT NULL IDENTITY,
        [PatientId] int NOT NULL,
        [ReferralType] nvarchar(max) NOT NULL,
        [Title] nvarchar(max) NULL,
        [DestinationUnit] nvarchar(max) NULL,
        [AssignedToUserId] int NULL,
        [CreatedByUserId] int NULL,
        [Priority] nvarchar(20) NOT NULL,
        [Status] nvarchar(50) NOT NULL,
        [ReferralDate] datetime2 NOT NULL,
        [DueDate] datetime2 NULL,
        [CompletedAt] datetime2 NULL,
        [Description] nvarchar(max) NULL,
        [Result] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PatientReferrals] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PatientReferrals_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PatientReferrals_AppUsers_AssignedToUserId] FOREIGN KEY ([AssignedToUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PatientReferrals_AppUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_PatientReferrals_PatientId] ON [PatientReferrals] ([PatientId]);
    CREATE INDEX [IX_PatientReferrals_AssignedToUserId] ON [PatientReferrals] ([AssignedToUserId]);
    CREATE INDEX [IX_PatientReferrals_CreatedByUserId] ON [PatientReferrals] ([CreatedByUserId]);
END

IF COL_LENGTH('FollowUps', 'PatientReferralId') IS NULL
BEGIN
    ALTER TABLE [FollowUps] ADD [PatientReferralId] int NULL;
END

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_FollowUps_PatientReferralId' AND object_id = OBJECT_ID('FollowUps'))
BEGIN
    CREATE INDEX [IX_FollowUps_PatientReferralId] ON [FollowUps] ([PatientReferralId]);
END

IF OBJECT_ID('FK_FollowUps_PatientReferrals_PatientReferralId', 'F') IS NULL
BEGIN
    ALTER TABLE [FollowUps] ADD CONSTRAINT [FK_FollowUps_PatientReferrals_PatientReferralId] FOREIGN KEY ([PatientReferralId]) REFERENCES [PatientReferrals] ([Id]) ON DELETE NO ACTION;
END

IF COL_LENGTH('FollowUps', 'CreatedByUserId') IS NULL
BEGIN
    ALTER TABLE [FollowUps] ADD [CreatedByUserId] int NULL;
END

IF COL_LENGTH('FollowUps', 'AssignedToUserId') IS NULL
BEGIN
    ALTER TABLE [FollowUps] ADD [AssignedToUserId] int NULL;
END

IF COL_LENGTH('FollowUps', 'ResultByUserId') IS NULL
BEGIN
    ALTER TABLE [FollowUps] ADD [ResultByUserId] int NULL;
END

IF COL_LENGTH('FollowUps', 'ResultAt') IS NULL
BEGIN
    ALTER TABLE [FollowUps] ADD [ResultAt] datetime2 NULL;
END

IF COL_LENGTH('FollowUps', 'IsStopped') IS NULL
BEGIN
    ALTER TABLE [FollowUps] ADD [IsStopped] bit NOT NULL CONSTRAINT [DF_FollowUps_IsStopped] DEFAULT 0;
END

IF COL_LENGTH('FollowUps', 'StoppedAt') IS NULL
BEGIN
    ALTER TABLE [FollowUps] ADD [StoppedAt] datetime2 NULL;
END

IF COL_LENGTH('FollowUps', 'StoppedByUserId') IS NULL
BEGIN
    ALTER TABLE [FollowUps] ADD [StoppedByUserId] int NULL;
END

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_FollowUps_AssignedToUserId' AND object_id = OBJECT_ID('FollowUps'))
BEGIN
    CREATE INDEX [IX_FollowUps_AssignedToUserId] ON [FollowUps] ([AssignedToUserId]);
END

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_FollowUps_CreatedByUserId' AND object_id = OBJECT_ID('FollowUps'))
BEGIN
    CREATE INDEX [IX_FollowUps_CreatedByUserId] ON [FollowUps] ([CreatedByUserId]);
END

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_FollowUps_ResultByUserId' AND object_id = OBJECT_ID('FollowUps'))
BEGIN
    CREATE INDEX [IX_FollowUps_ResultByUserId] ON [FollowUps] ([ResultByUserId]);
END

IF OBJECT_ID('FK_FollowUps_AppUsers_AssignedToUserId', 'F') IS NULL
BEGIN
    ALTER TABLE [FollowUps] ADD CONSTRAINT [FK_FollowUps_AppUsers_AssignedToUserId] FOREIGN KEY ([AssignedToUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION;
END

IF OBJECT_ID('FK_FollowUps_AppUsers_CreatedByUserId', 'F') IS NULL
BEGIN
    ALTER TABLE [FollowUps] ADD CONSTRAINT [FK_FollowUps_AppUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION;
END

IF OBJECT_ID('FK_FollowUps_AppUsers_ResultByUserId', 'F') IS NULL
BEGIN
    ALTER TABLE [FollowUps] ADD CONSTRAINT [FK_FollowUps_AppUsers_ResultByUserId] FOREIGN KEY ([ResultByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION;
END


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
        [Status] nvarchar(50) NOT NULL,
        [Priority] nvarchar(20) NOT NULL,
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
        [Status] nvarchar(50) NOT NULL,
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
        [NeedDoctorReview] bit NOT NULL,
        [NurseUserId] int NULL,
        [Description] nvarchar(max) NULL,
        [CreatedByUserId] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_HomeCareVisits] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_HomeCareVisits_HomeCarePlans_HomeCarePlanId] FOREIGN KEY ([HomeCarePlanId]) REFERENCES [HomeCarePlans] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_HomeCareVisits_AppUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_HomeCareVisits_AppUsers_NurseUserId] FOREIGN KEY ([NurseUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_HomeCareVisits_HomeCarePlanId] ON [HomeCareVisits] ([HomeCarePlanId]);
    CREATE INDEX [IX_HomeCareVisits_CreatedByUserId] ON [HomeCareVisits] ([CreatedByUserId]);
    CREATE INDEX [IX_HomeCareVisits_NurseUserId] ON [HomeCareVisits] ([NurseUserId]);
END
IF OBJECT_ID(N'[HomeCareVisits]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('HomeCareVisits', 'VisitCompanyName') IS NULL
        ALTER TABLE [HomeCareVisits] ADD [VisitCompanyName] nvarchar(max) NULL;
    IF COL_LENGTH('HomeCareVisits', 'VisitNurseName') IS NULL
        ALTER TABLE [HomeCareVisits] ADD [VisitNurseName] nvarchar(max) NULL;
    IF COL_LENGTH('HomeCareVisits', 'NurseUserId') IS NULL
        ALTER TABLE [HomeCareVisits] ADD [NurseUserId] int NULL;

    -- RC32: HomeCare Nurse Report + Physician Order Workflow schema upgrade for existing RC31 databases.
    IF COL_LENGTH('HomeCareVisits', 'ReportPriority') IS NULL
        ALTER TABLE [HomeCareVisits] ADD [ReportPriority] nvarchar(20) NOT NULL CONSTRAINT [DF_HomeCareVisits_ReportPriority] DEFAULT N'عادی';
    IF COL_LENGTH('HomeCareVisits', 'PhysicianReviewStatus') IS NULL
        ALTER TABLE [HomeCareVisits] ADD [PhysicianReviewStatus] nvarchar(50) NOT NULL CONSTRAINT [DF_HomeCareVisits_PhysicianReviewStatus] DEFAULT N'بررسی لازم ندارد';
    IF COL_LENGTH('HomeCareVisits', 'PhysicianUserId') IS NULL
        ALTER TABLE [HomeCareVisits] ADD [PhysicianUserId] int NULL;
    IF COL_LENGTH('HomeCareVisits', 'PhysicianOrderText') IS NULL
        ALTER TABLE [HomeCareVisits] ADD [PhysicianOrderText] nvarchar(max) NULL;
    IF COL_LENGTH('HomeCareVisits', 'PhysicianReviewedAt') IS NULL
        ALTER TABLE [HomeCareVisits] ADD [PhysicianReviewedAt] datetime2 NULL;
    IF COL_LENGTH('HomeCareVisits', 'OrderSeenByUserId') IS NULL
        ALTER TABLE [HomeCareVisits] ADD [OrderSeenByUserId] int NULL;
    IF COL_LENGTH('HomeCareVisits', 'OrderSeenAt') IS NULL
        ALTER TABLE [HomeCareVisits] ADD [OrderSeenAt] datetime2 NULL;

    IF COL_LENGTH('HomeCareVisits', 'PhysicianReviewStatus') IS NOT NULL
        EXEC(N'UPDATE [HomeCareVisits]
               SET [PhysicianReviewStatus] = CASE WHEN [NeedDoctorReview] = CAST(1 AS bit) THEN N''در انتظار بررسی پزشک'' ELSE N''بررسی لازم ندارد'' END
               WHERE [PhysicianReviewStatus] IS NULL OR [PhysicianReviewStatus] = N''''');
    IF COL_LENGTH('HomeCareVisits', 'ReportPriority') IS NOT NULL
        EXEC(N'UPDATE [HomeCareVisits]
               SET [ReportPriority] = N''عادی''
               WHERE [ReportPriority] IS NULL OR [ReportPriority] = N''''');
END

IF OBJECT_ID(N'[HomeCareVisits]', N'U') IS NOT NULL AND OBJECT_ID(N'[AppUsers]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('HomeCareVisits', 'NurseUserId') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HomeCareVisits_NurseUserId' AND object_id = OBJECT_ID(N'[HomeCareVisits]'))
        EXEC(N'CREATE INDEX [IX_HomeCareVisits_NurseUserId] ON [HomeCareVisits] ([NurseUserId])');
    IF COL_LENGTH('HomeCareVisits', 'PhysicianUserId') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HomeCareVisits_PhysicianUserId' AND object_id = OBJECT_ID(N'[HomeCareVisits]'))
        EXEC(N'CREATE INDEX [IX_HomeCareVisits_PhysicianUserId] ON [HomeCareVisits] ([PhysicianUserId])');
    IF COL_LENGTH('HomeCareVisits', 'OrderSeenByUserId') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HomeCareVisits_OrderSeenByUserId' AND object_id = OBJECT_ID(N'[HomeCareVisits]'))
        EXEC(N'CREATE INDEX [IX_HomeCareVisits_OrderSeenByUserId] ON [HomeCareVisits] ([OrderSeenByUserId])');

    IF COL_LENGTH('HomeCareVisits', 'NurseUserId') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_HomeCareVisits_AppUsers_NurseUserId')
        EXEC(N'ALTER TABLE [HomeCareVisits] ADD CONSTRAINT [FK_HomeCareVisits_AppUsers_NurseUserId] FOREIGN KEY ([NurseUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION');
    IF COL_LENGTH('HomeCareVisits', 'PhysicianUserId') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_HomeCareVisits_AppUsers_PhysicianUserId')
        EXEC(N'ALTER TABLE [HomeCareVisits] ADD CONSTRAINT [FK_HomeCareVisits_AppUsers_PhysicianUserId] FOREIGN KEY ([PhysicianUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION');
    IF COL_LENGTH('HomeCareVisits', 'OrderSeenByUserId') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_HomeCareVisits_AppUsers_OrderSeenByUserId')
        EXEC(N'ALTER TABLE [HomeCareVisits] ADD CONSTRAINT [FK_HomeCareVisits_AppUsers_OrderSeenByUserId] FOREIGN KEY ([OrderSeenByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION');
END



-- Make optional patient identifiers truly nullable for existing databases
IF COL_LENGTH('Patients', 'Mobile') IS NOT NULL
BEGIN
    ALTER TABLE [Patients] ALTER COLUMN [Mobile] nvarchar(max) NULL;
END
IF COL_LENGTH('Patients', 'NationalCode') IS NOT NULL
BEGIN
    ALTER TABLE [Patients] ALTER COLUMN [NationalCode] nvarchar(max) NULL;
END

IF COL_LENGTH('Patients', 'HomeLocationUrl') IS NULL
BEGIN
    ALTER TABLE [Patients] ADD [HomeLocationUrl] nvarchar(600) NULL;
END

-- Professional Treatment Navigation additions
IF COL_LENGTH('Patients', 'EntrySource') IS NULL
BEGIN
    ALTER TABLE [Patients] ADD [EntrySource] nvarchar(max) NOT NULL CONSTRAINT DF_Patients_EntrySource DEFAULT N'تماس مستقیم';
END
IF COL_LENGTH('Patients', 'ReferrerId') IS NULL
BEGIN
    ALTER TABLE [Patients] ADD [ReferrerId] int NULL;
END
IF COL_LENGTH('Patients', 'NavigationStatus') IS NULL
BEGIN
    ALTER TABLE [Patients] ADD [NavigationStatus] nvarchar(max) NOT NULL CONSTRAINT DF_Patients_NavigationStatus DEFAULT N'جدید';
END
IF COL_LENGTH('Patients', 'NavigatorUserId') IS NULL
BEGIN
    ALTER TABLE [Patients] ADD [NavigatorUserId] int NULL;
END
IF COL_LENGTH('Patients', 'IsClosed') IS NULL
BEGIN
    ALTER TABLE [Patients] ADD [IsClosed] bit NOT NULL CONSTRAINT DF_Patients_IsClosed DEFAULT CAST(0 AS bit);
END
IF COL_LENGTH('Patients', 'ClosedAt') IS NULL
BEGIN
    ALTER TABLE [Patients] ADD [ClosedAt] datetime2 NULL;
END
IF COL_LENGTH('Patients', 'FinalResult') IS NULL
BEGIN
    ALTER TABLE [Patients] ADD [FinalResult] nvarchar(max) NULL;
END
IF COL_LENGTH('Patients', 'CloseReason') IS NULL
BEGIN
    ALTER TABLE [Patients] ADD [CloseReason] nvarchar(max) NULL;
END

IF COL_LENGTH('Patients', 'IsIPD') IS NULL
BEGIN
    ALTER TABLE [Patients] ADD [IsIPD] bit NOT NULL CONSTRAINT DF_Patients_IsIPD DEFAULT CAST(0 AS bit);
END
IF COL_LENGTH('Patients', 'IsArchived') IS NULL
BEGIN
    ALTER TABLE [Patients] ADD [IsArchived] bit NOT NULL CONSTRAINT DF_Patients_IsArchived DEFAULT CAST(0 AS bit);
END
IF COL_LENGTH('Patients', 'ArchivedAt') IS NULL
BEGIN
    ALTER TABLE [Patients] ADD [ArchivedAt] datetime2 NULL;
END
IF COL_LENGTH('Patients', 'ArchivedByUserId') IS NULL
BEGIN
    ALTER TABLE [Patients] ADD [ArchivedByUserId] int NULL;
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Patients_IsArchived' AND object_id = OBJECT_ID(N'[Patients]'))
BEGIN
    CREATE INDEX [IX_Patients_IsArchived] ON [Patients] ([IsArchived]);
END
IF OBJECT_ID(N'[Patients]', N'U') IS NOT NULL AND OBJECT_ID(N'[AppUsers]', N'U') IS NOT NULL
   AND COL_LENGTH('Patients', 'ArchivedByUserId') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Patients_AppUsers_ArchivedByUserId')
BEGIN
    ALTER TABLE [Patients] ADD CONSTRAINT [FK_Patients_AppUsers_ArchivedByUserId] FOREIGN KEY ([ArchivedByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION;
END

IF OBJECT_ID(N'[Referrers]', N'U') IS NULL
BEGIN
    CREATE TABLE [Referrers] (
        [Id] int NOT NULL IDENTITY,
        [FullName] nvarchar(max) NOT NULL,
        [ReferrerType] nvarchar(max) NOT NULL,
        [Mobile] nvarchar(max) NULL,
        [BankName] nvarchar(max) NULL,
        [BankAccountNumber] nvarchar(max) NULL,
        [IsPayable] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [Description] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Referrers] PRIMARY KEY ([Id])
    );
END

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Patients_ReferrerId' AND object_id = OBJECT_ID('Patients'))
BEGIN
    CREATE INDEX [IX_Patients_ReferrerId] ON [Patients] ([ReferrerId]);
END
IF OBJECT_ID('FK_Patients_Referrers_ReferrerId', 'F') IS NULL
BEGIN
    ALTER TABLE [Patients] ADD CONSTRAINT [FK_Patients_Referrers_ReferrerId] FOREIGN KEY ([ReferrerId]) REFERENCES [Referrers] ([Id]) ON DELETE NO ACTION;
END

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Patients_NavigatorUserId' AND object_id = OBJECT_ID('Patients'))
BEGIN
    CREATE INDEX [IX_Patients_NavigatorUserId] ON [Patients] ([NavigatorUserId]);
END
IF OBJECT_ID('FK_Patients_AppUsers_NavigatorUserId', 'F') IS NULL
BEGIN
    ALTER TABLE [Patients] ADD CONSTRAINT [FK_Patients_AppUsers_NavigatorUserId] FOREIGN KEY ([NavigatorUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION;
END

IF OBJECT_ID(N'[ReferrerPayments]', N'U') IS NULL
BEGIN
    CREATE TABLE [ReferrerPayments] (
        [Id] int NOT NULL IDENTITY,
        [ReferrerId] int NOT NULL,
        [PatientId] int NOT NULL,
        [PatientHospitalizationId] int NULL,
        [PaymentReason] nvarchar(max) NOT NULL,
        [Amount] decimal(18,0) NOT NULL,
        [PaymentDate] datetime2 NULL,
        [BankName] nvarchar(max) NULL,
        [TrackingCode] nvarchar(max) NULL,
        [Status] nvarchar(50) NOT NULL,
        [Description] nvarchar(max) NULL,
        [CreatedByUserId] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ReferrerPayments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ReferrerPayments_Referrers_ReferrerId] FOREIGN KEY ([ReferrerId]) REFERENCES [Referrers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ReferrerPayments_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ReferrerPayments_PatientHospitalizations_PatientHospitalizationId] FOREIGN KEY ([PatientHospitalizationId]) REFERENCES [PatientHospitalizations] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ReferrerPayments_AppUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_ReferrerPayments_ReferrerId] ON [ReferrerPayments] ([ReferrerId]);
    CREATE INDEX [IX_ReferrerPayments_PatientId] ON [ReferrerPayments] ([PatientId]);
    CREATE INDEX [IX_ReferrerPayments_PatientHospitalizationId] ON [ReferrerPayments] ([PatientHospitalizationId]);
    CREATE INDEX [IX_ReferrerPayments_CreatedByUserId] ON [ReferrerPayments] ([CreatedByUserId]);
END


IF OBJECT_ID(N'[PatientContacts]', N'U') IS NULL
BEGIN
    CREATE TABLE [PatientContacts] (
        [Id] int NOT NULL IDENTITY,
        [PatientId] int NOT NULL,
        [FullName] nvarchar(max) NOT NULL,
        [Relationship] nvarchar(max) NULL,
        [Mobile] nvarchar(max) NOT NULL,
        [Phone] nvarchar(max) NULL,
        [Priority] int NOT NULL CONSTRAINT [DF_PatientContacts_Priority] DEFAULT(1),
        [IsPrimary] bit NOT NULL CONSTRAINT [DF_PatientContacts_IsPrimary] DEFAULT(0),
        [IsActive] bit NOT NULL CONSTRAINT [DF_PatientContacts_IsActive] DEFAULT(1),
        [Description] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL CONSTRAINT [DF_PatientContacts_CreatedAt] DEFAULT(GETDATE()),
        CONSTRAINT [PK_PatientContacts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PatientContacts_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_PatientContacts_PatientId] ON [PatientContacts] ([PatientId]);
END

IF OBJECT_ID(N'[PatientContacts]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('PatientContacts', 'PatientId') IS NULL
        ALTER TABLE [PatientContacts] ADD [PatientId] int NULL;
    IF COL_LENGTH('PatientContacts', 'FullName') IS NULL
        ALTER TABLE [PatientContacts] ADD [FullName] nvarchar(max) NULL;
    IF COL_LENGTH('PatientContacts', 'Relationship') IS NULL
        ALTER TABLE [PatientContacts] ADD [Relationship] nvarchar(max) NULL;
    IF COL_LENGTH('PatientContacts', 'Mobile') IS NULL
        ALTER TABLE [PatientContacts] ADD [Mobile] nvarchar(max) NULL;
    IF COL_LENGTH('PatientContacts', 'Phone') IS NULL
        ALTER TABLE [PatientContacts] ADD [Phone] nvarchar(max) NULL;
    IF COL_LENGTH('PatientContacts', 'Priority') IS NULL
        ALTER TABLE [PatientContacts] ADD [Priority] int NOT NULL CONSTRAINT [DF_PatientContacts_Priority_Add] DEFAULT(1);
    IF COL_LENGTH('PatientContacts', 'IsPrimary') IS NULL
        ALTER TABLE [PatientContacts] ADD [IsPrimary] bit NOT NULL CONSTRAINT [DF_PatientContacts_IsPrimary_Add] DEFAULT(0);
    IF COL_LENGTH('PatientContacts', 'IsActive') IS NULL
        ALTER TABLE [PatientContacts] ADD [IsActive] bit NOT NULL CONSTRAINT [DF_PatientContacts_IsActive_Add] DEFAULT(1);
    IF COL_LENGTH('PatientContacts', 'Description') IS NULL
        ALTER TABLE [PatientContacts] ADD [Description] nvarchar(max) NULL;
    IF COL_LENGTH('PatientContacts', 'CreatedAt') IS NULL
        ALTER TABLE [PatientContacts] ADD [CreatedAt] datetime2 NOT NULL CONSTRAINT [DF_PatientContacts_CreatedAt_Add] DEFAULT(GETDATE());
END

IF OBJECT_ID(N'[Patients]', N'U') IS NOT NULL AND OBJECT_ID(N'[PatientContacts]', N'U') IS NOT NULL
BEGIN
    -- این INSERT به‌صورت Dynamic SQL اجرا می‌شود تا اگر ستون Relationship همین چند خط قبل
    -- با ALTER TABLE ساخته شده باشد، SQL Server قبل از اجرا خطای Invalid column name ندهد.
    EXEC(N'
    INSERT INTO [PatientContacts] ([PatientId], [FullName], [Relationship], [Mobile], [Phone], [Priority], [IsPrimary], [IsActive], [Description], [CreatedAt])
    SELECT p.[Id], LTRIM(RTRIM(ISNULL(p.[FirstName], N'''') + N'' '' + ISNULL(p.[LastName], N''''))), N''خود بیمار'', p.[Mobile], NULL, 1, 1, 1, N''ایجاد خودکار از شماره موبایل قبلی بیمار'', GETDATE()
    FROM [Patients] p
    WHERE p.[Mobile] IS NOT NULL
      AND LTRIM(RTRIM(p.[Mobile])) <> N''''
      AND NOT EXISTS (
          SELECT 1 FROM [PatientContacts] c
          WHERE c.[PatientId] = p.[Id]
            AND REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(c.[Mobile])), N''۰'', N''0''), N''۱'', N''1''), N''۲'', N''2''), N''۳'', N''3''), N''۴'', N''4''), N''۵'', N''5''), N''۶'', N''6''), N''۷'', N''7''), N''۸'', N''8''), N''۹'', N''9''), N'' '', N''''), N''-'', N'''') =
                REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(p.[Mobile])), N''۰'', N''0''), N''۱'', N''1''), N''۲'', N''2''), N''۳'', N''3''), N''۴'', N''4''), N''۵'', N''5''), N''۶'', N''6''), N''۷'', N''7''), N''۸'', N''8''), N''۹'', N''9''), N'' '', N''''), N''-'', N'''')
      );');

    UPDATE c
    SET c.[IsPrimary] = 1
    FROM [PatientContacts] c
    WHERE c.[IsPrimary] = 0
      AND c.[Id] = (
        SELECT TOP 1 c2.[Id]
        FROM [PatientContacts] c2
        WHERE c2.[PatientId] = c.[PatientId]
        ORDER BY c2.[IsActive] DESC, c2.[Priority], c2.[Id]
      )
      AND NOT EXISTS (SELECT 1 FROM [PatientContacts] cp WHERE cp.[PatientId] = c.[PatientId] AND cp.[IsPrimary] = 1);
END

IF OBJECT_ID(N'[PatientFiles]', N'U') IS NULL
BEGIN
    CREATE TABLE [PatientFiles] (
        [Id] int NOT NULL IDENTITY,
        [PatientId] int NOT NULL,
        [Title] nvarchar(max) NOT NULL,
        [FileCategory] nvarchar(max) NOT NULL,
        [FileName] nvarchar(max) NOT NULL,
        [FilePath] nvarchar(max) NOT NULL,
        [ContentType] nvarchar(max) NULL,
        [Description] nvarchar(max) NULL,
        [CreatedByUserId] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PatientFiles] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PatientFiles_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PatientFiles_AppUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_PatientFiles_PatientId] ON [PatientFiles] ([PatientId]);
    CREATE INDEX [IX_PatientFiles_CreatedByUserId] ON [PatientFiles] ([CreatedByUserId]);
END

IF OBJECT_ID(N'[ActivityLogs]', N'U') IS NULL
BEGIN
    CREATE TABLE [ActivityLogs] (
        [Id] int NOT NULL IDENTITY,
        [PatientId] int NULL,
        [AppUserId] int NULL,
        [ActionType] nvarchar(100) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [EntityName] nvarchar(100) NULL,
        [EntityId] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ActivityLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ActivityLogs_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ActivityLogs_AppUsers_AppUserId] FOREIGN KEY ([AppUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_ActivityLogs_PatientId] ON [ActivityLogs] ([PatientId]);
    CREATE INDEX [IX_ActivityLogs_AppUserId] ON [ActivityLogs] ([AppUserId]);
END

IF COL_LENGTH(N'ActivityLogs', N'IpAddress') IS NULL ALTER TABLE [ActivityLogs] ADD [IpAddress] nvarchar(100) NULL;
IF COL_LENGTH(N'ActivityLogs', N'UserAgent') IS NULL ALTER TABLE [ActivityLogs] ADD [UserAgent] nvarchar(512) NULL;
IF COL_LENGTH(N'ActivityLogs', N'RequestPath') IS NULL ALTER TABLE [ActivityLogs] ADD [RequestPath] nvarchar(512) NULL;
IF COL_LENGTH(N'ActivityLogs', N'HttpMethod') IS NULL ALTER TABLE [ActivityLogs] ADD [HttpMethod] nvarchar(20) NULL;

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[ActivityLogs]') AND name = N'EntityName' AND max_length = -1) ALTER TABLE [ActivityLogs] ALTER COLUMN [EntityName] nvarchar(100) NULL;
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[ActivityLogs]') AND name = N'ActionType' AND max_length = -1) ALTER TABLE [ActivityLogs] ALTER COLUMN [ActionType] nvarchar(100) NOT NULL;
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[ActivityLogs]') AND name = N'IpAddress' AND max_length = -1) ALTER TABLE [ActivityLogs] ALTER COLUMN [IpAddress] nvarchar(100) NULL;
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[ActivityLogs]') AND name = N'UserAgent' AND max_length = -1) ALTER TABLE [ActivityLogs] ALTER COLUMN [UserAgent] nvarchar(512) NULL;
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[ActivityLogs]') AND name = N'RequestPath' AND max_length = -1) ALTER TABLE [ActivityLogs] ALTER COLUMN [RequestPath] nvarchar(512) NULL;
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[ActivityLogs]') AND name = N'HttpMethod' AND max_length = -1) ALTER TABLE [ActivityLogs] ALTER COLUMN [HttpMethod] nvarchar(20) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ActivityLogs_CreatedAt' AND object_id = OBJECT_ID(N'[ActivityLogs]')) CREATE INDEX [IX_ActivityLogs_CreatedAt] ON [ActivityLogs] ([CreatedAt]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ActivityLogs_EntityName_EntityId' AND object_id = OBJECT_ID(N'[ActivityLogs]')) CREATE INDEX [IX_ActivityLogs_EntityName_EntityId] ON [ActivityLogs] ([EntityName], [EntityId]);

IF OBJECT_ID(N'[InternalNotifications]', N'U') IS NULL
BEGIN
    CREATE TABLE [InternalNotifications] (
        [Id] int NOT NULL IDENTITY,
        [Title] nvarchar(max) NOT NULL,
        [Message] nvarchar(max) NOT NULL,
        [PatientId] int NULL,
        [AssignedToUserId] int NULL,
        [Priority] nvarchar(20) NOT NULL,
        [IsRead] bit NOT NULL,
        [Url] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_InternalNotifications] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InternalNotifications_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InternalNotifications_AppUsers_AssignedToUserId] FOREIGN KEY ([AssignedToUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_InternalNotifications_PatientId] ON [InternalNotifications] ([PatientId]);
    CREATE INDEX [IX_InternalNotifications_AssignedToUserId] ON [InternalNotifications] ([AssignedToUserId]);
END


IF OBJECT_ID(N'[SettingOptions]', N'U') IS NULL
BEGIN
    CREATE TABLE [SettingOptions] (
        [Id] int NOT NULL IDENTITY,
        [GroupKey] nvarchar(100) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Value] nvarchar(200) NOT NULL,
        [SortOrder] int NOT NULL,
        [IsActive] bit NOT NULL,
        [Description] nvarchar(max) NULL,
        [IsFollowUpClosed] bit NOT NULL DEFAULT 0,
        [RequiresRetryDate] bit NOT NULL DEFAULT 0,
        [CreatesNextFollowUp] bit NOT NULL DEFAULT 0,
        [ShowInOverdue] bit NOT NULL DEFAULT 1,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SettingOptions] PRIMARY KEY ([Id])
    );
    CREATE INDEX [IX_SettingOptions_GroupKey_Value] ON [SettingOptions] ([GroupKey], [Value]);
END

IF COL_LENGTH(N'SettingOptions', N'IsFollowUpClosed') IS NULL
    ALTER TABLE [SettingOptions] ADD [IsFollowUpClosed] bit NOT NULL CONSTRAINT [DF_SettingOptions_IsFollowUpClosed] DEFAULT 0;
IF COL_LENGTH(N'SettingOptions', N'RequiresRetryDate') IS NULL
    ALTER TABLE [SettingOptions] ADD [RequiresRetryDate] bit NOT NULL CONSTRAINT [DF_SettingOptions_RequiresRetryDate] DEFAULT 0;
IF COL_LENGTH(N'SettingOptions', N'CreatesNextFollowUp') IS NULL
    ALTER TABLE [SettingOptions] ADD [CreatesNextFollowUp] bit NOT NULL CONSTRAINT [DF_SettingOptions_CreatesNextFollowUp] DEFAULT 0;
IF COL_LENGTH(N'SettingOptions', N'ShowInOverdue') IS NULL
    ALTER TABLE [SettingOptions] ADD [ShowInOverdue] bit NOT NULL CONSTRAINT [DF_SettingOptions_ShowInOverdue] DEFAULT 1;

IF NOT EXISTS (SELECT 1 FROM [SettingOptions])
BEGIN
    INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt]) VALUES
    (N'Banks', N'بانک ملی', N'بانک ملی', 1, 1, GETDATE()),
    (N'Banks', N'بانک ملت', N'بانک ملت', 2, 1, GETDATE()),
    (N'Banks', N'بانک صادرات', N'بانک صادرات', 3, 1, GETDATE()),
    (N'Banks', N'بانک تجارت', N'بانک تجارت', 4, 1, GETDATE()),
    (N'Banks', N'بانک سپه', N'بانک سپه', 5, 1, GETDATE()),
    (N'Banks', N'بانک رفاه', N'بانک رفاه', 6, 1, GETDATE()),
    (N'Banks', N'بانک مسکن', N'بانک مسکن', 7, 1, GETDATE()),
    (N'Banks', N'بانک کشاورزی', N'بانک کشاورزی', 8, 1, GETDATE()),
    (N'Banks', N'بانک سامان', N'بانک سامان', 9, 1, GETDATE()),
    (N'Banks', N'بانک پاسارگاد', N'بانک پاسارگاد', 10, 1, GETDATE()),
    (N'Banks', N'بانک پارسیان', N'بانک پارسیان', 11, 1, GETDATE()),
    (N'Banks', N'بانک اقتصاد نوین', N'بانک اقتصاد نوین', 12, 1, GETDATE()),
    (N'Banks', N'بانک شهر', N'بانک شهر', 13, 1, GETDATE()),
    (N'Banks', N'بانک سینا', N'بانک سینا', 14, 1, GETDATE()),
    (N'Banks', N'سایر', N'سایر', 99, 1, GETDATE()),
    (N'EntrySources', N'شخص', N'شخص', 1, 1, GETDATE()),
    (N'EntrySources', N'وب‌سایت', N'وب‌سایت', 2, 1, GETDATE()),
    (N'EntrySources', N'اینستاگرام', N'اینستاگرام', 3, 1, GETDATE()),
    (N'EntrySources', N'گوگل', N'گوگل', 4, 1, GETDATE()),
    (N'EntrySources', N'تبلیغات', N'تبلیغات', 5, 1, GETDATE()),
    (N'EntrySources', N'تماس مستقیم', N'تماس مستقیم', 6, 1, GETDATE()),
    (N'EntrySources', N'پزشک', N'پزشک', 7, 1, GETDATE()),
    (N'EntrySources', N'مرکز درمانی', N'مرکز درمانی', 8, 1, GETDATE()),
    (N'EntrySources', N'معرف داخلی', N'معرف داخلی', 9, 1, GETDATE()),
    (N'EntrySources', N'سایر', N'سایر', 99, 1, GETDATE()),
    (N'ReferrerTypes', N'شخص', N'شخص', 1, 1, GETDATE()),
    (N'ReferrerTypes', N'پزشک', N'پزشک', 2, 1, GETDATE()),
    (N'ReferrerTypes', N'مرکز درمانی', N'مرکز درمانی', 3, 1, GETDATE()),
    (N'ReferrerTypes', N'معرف داخلی', N'معرف داخلی', 4, 1, GETDATE()),
    (N'ReferrerTypes', N'سایر', N'سایر', 99, 1, GETDATE()),
    (N'PaymentReasons', N'ارجاع بیمار', N'ارجاع بیمار', 1, 1, GETDATE()),
    (N'PaymentReasons', N'عمل جراحی', N'عمل جراحی', 2, 1, GETDATE()),
    (N'PaymentReasons', N'هوم‌کر', N'هوم‌کر', 3, 1, GETDATE()),
    (N'PaymentReasons', N'بستری', N'بستری', 4, 1, GETDATE()),
    (N'PaymentReasons', N'نمونه‌برداری', N'نمونه‌برداری', 5, 1, GETDATE()),
    (N'PaymentReasons', N'خدمات درمانی', N'خدمات درمانی', 6, 1, GETDATE()),
    (N'PaymentReasons', N'سایر', N'سایر', 99, 1, GETDATE()),
    (N'PaymentStatuses', N'در انتظار پرداخت', N'در انتظار پرداخت', 1, 1, GETDATE()),
    (N'PaymentStatuses', N'پرداخت شده', N'پرداخت شده', 2, 1, GETDATE()),
    (N'PaymentStatuses', N'لغو شده', N'لغو شده', 3, 1, GETDATE()),
    (N'PaymentStatuses', N'نیازمند بررسی', N'نیازمند بررسی', 4, 1, GETDATE()),
    (N'ReferralTypes', N'سونوگرافی', N'سونوگرافی', 1, 1, GETDATE()),
    (N'ReferralTypes', N'CT Scan', N'CT Scan', 2, 1, GETDATE()),
    (N'ReferralTypes', N'آزمایشگاه', N'آزمایشگاه', 3, 1, GETDATE()),
    (N'ReferralTypes', N'نمونه‌برداری', N'نمونه‌برداری', 4, 1, GETDATE()),
    (N'ReferralTypes', N'فیزیوتراپی', N'فیزیوتراپی', 5, 1, GETDATE()),
    (N'ReferralTypes', N'بستری', N'بستری', 6, 1, GETDATE()),
    (N'ReferralTypes', N'هوم‌کر', N'هوم‌کر', 7, 1, GETDATE()),
    (N'ReferralTypes', N'ویزیت پزشک', N'ویزیت پزشک', 8, 1, GETDATE()),
    (N'ReferralTypes', N'مشاوره', N'مشاوره', 9, 1, GETDATE()),
    (N'ReferralTypes', N'سایر', N'سایر', 99, 1, GETDATE()),
    (N'Priorities', N'عادی', N'عادی', 1, 1, GETDATE()),
    (N'Priorities', N'مهم', N'مهم', 2, 1, GETDATE()),
    (N'Priorities', N'فوری', N'فوری', 3, 1, GETDATE()),
    (N'Hospitals', N'عرفان نیایش', N'عرفان نیایش', 1, 1, GETDATE()),
    (N'Hospitals', N'عرفان سعادت', N'عرفان سعادت', 2, 1, GETDATE()),
    (N'Hospitals', N'پارسیان', N'پارسیان', 3, 1, GETDATE()),
    (N'Hospitals', N'تهران', N'تهران', 4, 1, GETDATE()),
    (N'Hospitals', N'هاشمی رفسنجانی', N'هاشمی رفسنجانی', 5, 1, GETDATE());
END




-- Ensure hospital base values exist even when SettingOptions table already has other values
IF NOT EXISTS (SELECT 1 FROM [SettingOptions] WHERE [GroupKey] = N'Hospitals' AND [Value] = N'عرفان نیایش')
BEGIN
    INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt])
    VALUES (N'Hospitals', N'عرفان نیایش', N'عرفان نیایش', 1, 1, GETDATE());
END
IF NOT EXISTS (SELECT 1 FROM [SettingOptions] WHERE [GroupKey] = N'Hospitals' AND [Value] = N'عرفان سعادت')
BEGIN
    INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt])
    VALUES (N'Hospitals', N'عرفان سعادت', N'عرفان سعادت', 2, 1, GETDATE());
END
IF NOT EXISTS (SELECT 1 FROM [SettingOptions] WHERE [GroupKey] = N'Hospitals' AND [Value] = N'پارسیان')
BEGIN
    INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt])
    VALUES (N'Hospitals', N'پارسیان', N'پارسیان', 3, 1, GETDATE());
END
IF NOT EXISTS (SELECT 1 FROM [SettingOptions] WHERE [GroupKey] = N'Hospitals' AND [Value] = N'تهران')
BEGIN
    INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt])
    VALUES (N'Hospitals', N'تهران', N'تهران', 4, 1, GETDATE());
END
IF NOT EXISTS (SELECT 1 FROM [SettingOptions] WHERE [GroupKey] = N'Hospitals' AND [Value] = N'هاشمی رفسنجانی')
BEGIN
    INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt])
    VALUES (N'Hospitals', N'هاشمی رفسنجانی', N'هاشمی رفسنجانی', 5, 1, GETDATE());
END

IF NOT EXISTS (SELECT 1 FROM [SettingOptions] WHERE [GroupKey] = N'HospitalizationStatuses' AND [Value] = N'در حال بستری')
BEGIN
    INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt])
    VALUES (N'HospitalizationStatuses', N'در حال بستری', N'در حال بستری', 1, 1, GETDATE());
END
IF NOT EXISTS (SELECT 1 FROM [SettingOptions] WHERE [GroupKey] = N'HospitalizationStatuses' AND [Value] = N'ترخیص شده')
BEGIN
    INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt])
    VALUES (N'HospitalizationStatuses', N'ترخیص شده', N'ترخیص شده', 2, 1, GETDATE());
END
IF NOT EXISTS (SELECT 1 FROM [SettingOptions] WHERE [GroupKey] = N'HospitalizationStatuses' AND [Value] = N'انتقال به بیمارستان دیگر')
BEGIN
    INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt])
    VALUES (N'HospitalizationStatuses', N'انتقال به بیمارستان دیگر', N'انتقال به بیمارستان دیگر', 3, 1, GETDATE());
END
IF NOT EXISTS (SELECT 1 FROM [SettingOptions] WHERE [GroupKey] = N'HospitalizationStatuses' AND [Value] = N'فوت شده')
BEGIN
    INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt])
    VALUES (N'HospitalizationStatuses', N'فوت شده', N'فوت شده', 4, 1, GETDATE());
END

IF NOT EXISTS (SELECT 1 FROM [SettingOptions] WHERE [GroupKey] = N'ReferralTypes' AND [Value] = N'گفتاردرمانی')
BEGIN
    INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt])
    VALUES (N'ReferralTypes', N'گفتاردرمانی', N'گفتاردرمانی', 10, 1, GETDATE());
END

IF NOT EXISTS (SELECT 1 FROM [SettingOptions] WHERE [GroupKey] = N'ReferralTypes' AND [Value] = N'نورومدولیشن')
BEGIN
    INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt])
    VALUES (N'ReferralTypes', N'نورومدولیشن', N'نورومدولیشن', 11, 1, GETDATE());
END

IF NOT EXISTS (SELECT 1 FROM [SettingOptions] WHERE [GroupKey] = N'DestinationUnits' AND [Value] = N'گفتاردرمانی')
BEGIN
    INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt])
    VALUES (N'DestinationUnits', N'گفتاردرمانی', N'گفتاردرمانی', 10, 1, GETDATE());
END

IF NOT EXISTS (SELECT 1 FROM [SettingOptions] WHERE [GroupKey] = N'DestinationUnits' AND [Value] = N'نورومدولیشن')
BEGIN
    INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt])
    VALUES (N'DestinationUnits', N'نورومدولیشن', N'نورومدولیشن', 11, 1, GETDATE());
END


IF OBJECT_ID(N'[PrescriptionRequests]', N'U') IS NULL
BEGIN
    CREATE TABLE [PrescriptionRequests] (
        [Id] int NOT NULL IDENTITY,
        [PatientId] int NOT NULL,
        [FollowUpId] int NULL,
        [MedicalServiceId] int NULL,
        [DoctorId] int NULL,
        [RequestedByUserId] int NULL,
        [PrescribedByUserId] int NULL,
        [Title] nvarchar(max) NOT NULL,
        [RequestSource] nvarchar(50) NOT NULL,
        [IsExternalRequest] bit NOT NULL DEFAULT CAST(0 AS bit),
        [CompanionName] nvarchar(120) NULL,
        [CompanionMobile] nvarchar(20) NULL,
        [CompanionRelation] nvarchar(50) NULL,
        [ExternalRequestToken] nvarchar(40) NULL,
        [ExternalRequestIpAddress] nvarchar(100) NULL,
        [ExternalRequestUserAgent] nvarchar(512) NULL,
        [ExternalReviewedAt] datetime2 NULL,
        [ExternalReviewedByUserId] int NULL,
        [Status] nvarchar(50) NOT NULL,
        [Priority] nvarchar(20) NOT NULL,
        [RequestDate] datetime2 NOT NULL,
        [RequestDescription] nvarchar(max) NULL,
        [InsuranceType] nvarchar(120) NULL,
        [InsuranceOtherTitle] nvarchar(120) NULL,
        [Amount] decimal(18,0) NOT NULL,
        [PaymentMethod] nvarchar(50) NOT NULL,
        [PaymentStatus] nvarchar(50) NOT NULL,
        [DestinationCardNumber] nvarchar(max) NULL,
        [PaymentTrackingNumber] nvarchar(max) NULL,
        [PaymentReceiptFileName] nvarchar(255) NULL,
        [PaymentReceiptFilePath] nvarchar(512) NULL,
        [PaymentReceiptContentType] nvarchar(100) NULL,
        [PaymentReceiptFileSize] bigint NULL,
        [PaymentDate] datetime2 NULL,
        [PaymentDescription] nvarchar(max) NULL,
        [FinancialAdjustmentType] nvarchar(50) NOT NULL DEFAULT N'دریافت کامل',
        [DiscountAmount] decimal(18,0) NULL,
        [FinancialAdjustmentReason] nvarchar(500) NULL,
        [FinancialHandledByUserId] int NULL,
        [FinancialHandledAt] datetime2 NULL,
        [PrescriptionTrackingCode] nvarchar(max) NULL,
        [PrescribedAt] datetime2 NULL,
        [DoctorNote] nvarchar(max) NULL,
        [SmsStatus] nvarchar(50) NOT NULL,
        [SmsSentAt] datetime2 NULL,
        [SmsText] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_PrescriptionRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PrescriptionRequests_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PrescriptionRequests_FollowUps_FollowUpId] FOREIGN KEY ([FollowUpId]) REFERENCES [FollowUps] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PrescriptionRequests_MedicalServices_MedicalServiceId] FOREIGN KEY ([MedicalServiceId]) REFERENCES [MedicalServices] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PrescriptionRequests_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PrescriptionRequests_AppUsers_RequestedByUserId] FOREIGN KEY ([RequestedByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PrescriptionRequests_AppUsers_PrescribedByUserId] FOREIGN KEY ([PrescribedByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PrescriptionRequests_AppUsers_ExternalReviewedByUserId] FOREIGN KEY ([ExternalReviewedByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PrescriptionRequests_AppUsers_FinancialHandledByUserId] FOREIGN KEY ([FinancialHandledByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_PrescriptionRequests_PatientId_Status] ON [PrescriptionRequests] ([PatientId], [Status]);
    CREATE INDEX [IX_PrescriptionRequests_FollowUpId] ON [PrescriptionRequests] ([FollowUpId]);
    CREATE INDEX [IX_PrescriptionRequests_MedicalServiceId] ON [PrescriptionRequests] ([MedicalServiceId]);
    CREATE INDEX [IX_PrescriptionRequests_DoctorId] ON [PrescriptionRequests] ([DoctorId]);
    CREATE INDEX [IX_PrescriptionRequests_RequestedByUserId] ON [PrescriptionRequests] ([RequestedByUserId]);
    CREATE INDEX [IX_PrescriptionRequests_PrescribedByUserId] ON [PrescriptionRequests] ([PrescribedByUserId]);
    CREATE INDEX [IX_PrescriptionRequests_ExternalReviewedByUserId] ON [PrescriptionRequests] ([ExternalReviewedByUserId]);
    CREATE INDEX [IX_PrescriptionRequests_ExternalRequestToken] ON [PrescriptionRequests] ([ExternalRequestToken]);
END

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
    IF COL_LENGTH(N'PrescriptionRequests', N'InsuranceType') IS NULL ALTER TABLE [PrescriptionRequests] ADD [InsuranceType] nvarchar(120) NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'InsuranceOtherTitle') IS NULL ALTER TABLE [PrescriptionRequests] ADD [InsuranceOtherTitle] nvarchar(120) NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'PaymentReceiptFileName') IS NULL ALTER TABLE [PrescriptionRequests] ADD [PaymentReceiptFileName] nvarchar(255) NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'PaymentReceiptFilePath') IS NULL ALTER TABLE [PrescriptionRequests] ADD [PaymentReceiptFilePath] nvarchar(512) NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'PaymentReceiptContentType') IS NULL ALTER TABLE [PrescriptionRequests] ADD [PaymentReceiptContentType] nvarchar(100) NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'PaymentReceiptFileSize') IS NULL ALTER TABLE [PrescriptionRequests] ADD [PaymentReceiptFileSize] bigint NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'FinancialAdjustmentType') IS NULL ALTER TABLE [PrescriptionRequests] ADD [FinancialAdjustmentType] nvarchar(50) NOT NULL CONSTRAINT [DF_PrescriptionRequests_FinancialAdjustmentType] DEFAULT N'دریافت کامل';
    IF COL_LENGTH(N'PrescriptionRequests', N'DiscountAmount') IS NULL ALTER TABLE [PrescriptionRequests] ADD [DiscountAmount] decimal(18,0) NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'FinancialAdjustmentReason') IS NULL ALTER TABLE [PrescriptionRequests] ADD [FinancialAdjustmentReason] nvarchar(500) NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'FinancialHandledByUserId') IS NULL ALTER TABLE [PrescriptionRequests] ADD [FinancialHandledByUserId] int NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'FinancialHandledAt') IS NULL ALTER TABLE [PrescriptionRequests] ADD [FinancialHandledAt] datetime2 NULL;
    -- RC34: HomeCare prescription integration
    IF COL_LENGTH(N'PrescriptionRequests', N'HomeCareVisitId') IS NULL ALTER TABLE [PrescriptionRequests] ADD [HomeCareVisitId] int NULL;
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrescriptionRequests_HomeCareVisitId' AND object_id = OBJECT_ID(N'[PrescriptionRequests]')) CREATE INDEX [IX_PrescriptionRequests_HomeCareVisitId] ON [PrescriptionRequests] ([HomeCareVisitId]);
    IF OBJECT_ID(N'[HomeCareVisits]', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PrescriptionRequests_HomeCareVisits_HomeCareVisitId') ALTER TABLE [PrescriptionRequests] ADD CONSTRAINT [FK_PrescriptionRequests_HomeCareVisits_HomeCareVisitId] FOREIGN KEY ([HomeCareVisitId]) REFERENCES [HomeCareVisits] ([Id]) ON DELETE NO ACTION;
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrescriptionRequests_ExternalRequestToken' AND object_id = OBJECT_ID(N'[PrescriptionRequests]')) CREATE INDEX [IX_PrescriptionRequests_ExternalRequestToken] ON [PrescriptionRequests] ([ExternalRequestToken]);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrescriptionRequests_ExternalReviewedByUserId' AND object_id = OBJECT_ID(N'[PrescriptionRequests]')) CREATE INDEX [IX_PrescriptionRequests_ExternalReviewedByUserId] ON [PrescriptionRequests] ([ExternalReviewedByUserId]);
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PrescriptionRequests_AppUsers_ExternalReviewedByUserId') ALTER TABLE [PrescriptionRequests] ADD CONSTRAINT [FK_PrescriptionRequests_AppUsers_ExternalReviewedByUserId] FOREIGN KEY ([ExternalReviewedByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION;
    -- RC27: Final Prescription Module - automatic schema upgrade (no manual SQL script needed)
    IF COL_LENGTH(N'PrescriptionRequests', N'PrescriptionNumber') IS NULL ALTER TABLE [PrescriptionRequests] ADD [PrescriptionNumber] nvarchar(40) NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'PrescriptionStatus') IS NULL ALTER TABLE [PrescriptionRequests] ADD [PrescriptionStatus] int NOT NULL CONSTRAINT [DF_PrescriptionRequests_PrescriptionStatus] DEFAULT(0);
    IF COL_LENGTH(N'PrescriptionRequests', N'PrescriptionSmsStatus') IS NULL ALTER TABLE [PrescriptionRequests] ADD [PrescriptionSmsStatus] int NOT NULL CONSTRAINT [DF_PrescriptionRequests_PrescriptionSmsStatus] DEFAULT(0);
    IF COL_LENGTH(N'PrescriptionRequests', N'PublicViewToken') IS NULL ALTER TABLE [PrescriptionRequests] ADD [PublicViewToken] nvarchar(128) NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'PublicViewTokenExpiresAt') IS NULL ALTER TABLE [PrescriptionRequests] ADD [PublicViewTokenExpiresAt] datetime2 NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'IsPublicViewTokenRevoked') IS NULL ALTER TABLE [PrescriptionRequests] ADD [IsPublicViewTokenRevoked] bit NOT NULL CONSTRAINT [DF_PrescriptionRequests_IsPublicViewTokenRevoked] DEFAULT CAST(0 AS bit);
    IF COL_LENGTH(N'PrescriptionRequests', N'IsDeleted') IS NULL ALTER TABLE [PrescriptionRequests] ADD [IsDeleted] bit NOT NULL CONSTRAINT [DF_PrescriptionRequests_IsDeleted] DEFAULT CAST(0 AS bit);
    IF COL_LENGTH(N'PrescriptionRequests', N'DeletedAt') IS NULL ALTER TABLE [PrescriptionRequests] ADD [DeletedAt] datetime2 NULL;
    IF COL_LENGTH(N'PrescriptionRequests', N'DeletedByUserId') IS NULL ALTER TABLE [PrescriptionRequests] ADD [DeletedByUserId] int NULL;
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrescriptionRequests_PrescriptionNumber' AND object_id = OBJECT_ID(N'[PrescriptionRequests]')) CREATE INDEX [IX_PrescriptionRequests_PrescriptionNumber] ON [PrescriptionRequests] ([PrescriptionNumber]);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrescriptionRequests_PublicViewToken' AND object_id = OBJECT_ID(N'[PrescriptionRequests]')) CREATE INDEX [IX_PrescriptionRequests_PublicViewToken] ON [PrescriptionRequests] ([PublicViewToken]);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrescriptionRequests_IsDeleted_Status_SmsStatus' AND object_id = OBJECT_ID(N'[PrescriptionRequests]')) CREATE INDEX [IX_PrescriptionRequests_IsDeleted_Status_SmsStatus] ON [PrescriptionRequests] ([IsDeleted], [Status], [SmsStatus]);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrescriptionRequests_PatientId_RequestDate' AND object_id = OBJECT_ID(N'[PrescriptionRequests]')) CREATE INDEX [IX_PrescriptionRequests_PatientId_RequestDate] ON [PrescriptionRequests] ([PatientId], [RequestDate]);
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PrescriptionRequests_AppUsers_DeletedByUserId') ALTER TABLE [PrescriptionRequests] ADD CONSTRAINT [FK_PrescriptionRequests_AppUsers_DeletedByUserId] FOREIGN KEY ([DeletedByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION;
END

IF OBJECT_ID(N'[PrescriptionSmsLogs]', N'U') IS NULL
BEGIN
    CREATE TABLE [PrescriptionSmsLogs] (
        [Id] int IDENTITY(1,1) NOT NULL,
        [PrescriptionRequestId] int NOT NULL,
        [PatientId] int NOT NULL,
        [Mobile] nvarchar(20) NOT NULL,
        [Message] nvarchar(max) NOT NULL,
        [Provider] nvarchar(80) NOT NULL,
        [Status] nvarchar(80) NOT NULL,
        [ErrorMessage] nvarchar(max) NULL,
        [TrackingCode] nvarchar(120) NULL,
        [ProviderResponse] nvarchar(max) NULL,
        [SentByUserId] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PrescriptionSmsLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PrescriptionSmsLogs_PrescriptionRequests_PrescriptionRequestId] FOREIGN KEY ([PrescriptionRequestId]) REFERENCES [PrescriptionRequests] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PrescriptionSmsLogs_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PrescriptionSmsLogs_AppUsers_SentByUserId] FOREIGN KEY ([SentByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION
    );
END
IF OBJECT_ID(N'[PrescriptionSmsLogs]', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrescriptionSmsLogs_PrescriptionRequestId_CreatedAt' AND object_id = OBJECT_ID(N'[PrescriptionSmsLogs]')) CREATE INDEX [IX_PrescriptionSmsLogs_PrescriptionRequestId_CreatedAt] ON [PrescriptionSmsLogs] ([PrescriptionRequestId], [CreatedAt]);
END


-- RC27.3: Public prescription files / Kardex attachments
IF OBJECT_ID(N'[PrescriptionRequestAttachments]', N'U') IS NULL
BEGIN
    CREATE TABLE [PrescriptionRequestAttachments] (
        [Id] int IDENTITY(1,1) NOT NULL,
        [PrescriptionRequestId] int NOT NULL,
        [PatientId] int NOT NULL,
        [OriginalFileName] nvarchar(255) NOT NULL,
        [FilePath] nvarchar(512) NOT NULL,
        [ContentType] nvarchar(100) NULL,
        [FileSize] bigint NOT NULL,
        [AttachmentType] nvarchar(80) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PrescriptionRequestAttachments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PrescriptionRequestAttachments_PrescriptionRequests_PrescriptionRequestId] FOREIGN KEY ([PrescriptionRequestId]) REFERENCES [PrescriptionRequests] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PrescriptionRequestAttachments_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION
    );
END
IF OBJECT_ID(N'[PrescriptionRequestAttachments]', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrescriptionRequestAttachments_PrescriptionRequestId_CreatedAt' AND object_id = OBJECT_ID(N'[PrescriptionRequestAttachments]')) CREATE INDEX [IX_PrescriptionRequestAttachments_PrescriptionRequestId_CreatedAt] ON [PrescriptionRequestAttachments] ([PrescriptionRequestId], [CreatedAt]);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PrescriptionRequestAttachments_PatientId' AND object_id = OBJECT_ID(N'[PrescriptionRequestAttachments]')) CREATE INDEX [IX_PrescriptionRequestAttachments_PatientId] ON [PrescriptionRequestAttachments] ([PatientId]);
END

-- RC20: پایه‌های بیمه برای فرم درخواست نسخه
IF NOT EXISTS (SELECT 1 FROM [SettingOptions] WHERE [GroupKey] = N'InsuranceTypes' AND [Value] = N'تامین اجتماعی')
BEGIN
    INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt])
    VALUES (N'InsuranceTypes', N'تامین اجتماعی', N'تامین اجتماعی', 1, 1, GETDATE());
END
IF NOT EXISTS (SELECT 1 FROM [SettingOptions] WHERE [GroupKey] = N'InsuranceTypes' AND [Value] = N'خدمات درمانی')
BEGIN
    INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt])
    VALUES (N'InsuranceTypes', N'خدمات درمانی', N'خدمات درمانی', 2, 1, GETDATE());
END
IF NOT EXISTS (SELECT 1 FROM [SettingOptions] WHERE [GroupKey] = N'InsuranceTypes' AND [Value] = N'نیروهای مسلح')
BEGIN
    INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt])
    VALUES (N'InsuranceTypes', N'نیروهای مسلح', N'نیروهای مسلح', 3, 1, GETDATE());
END
IF NOT EXISTS (SELECT 1 FROM [SettingOptions] WHERE [GroupKey] = N'InsuranceTypes' AND [Value] = N'سلامت')
BEGIN
    INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt])
    VALUES (N'InsuranceTypes', N'سلامت', N'سلامت', 4, 1, GETDATE());
END
IF NOT EXISTS (SELECT 1 FROM [SettingOptions] WHERE [GroupKey] = N'InsuranceTypes' AND [Value] = N'سایر')
BEGIN
    INSERT INTO [SettingOptions] ([GroupKey], [Title], [Value], [SortOrder], [IsActive], [CreatedAt])
    VALUES (N'InsuranceTypes', N'سایر', N'سایر', 5, 1, GETDATE());
END

IF OBJECT_ID(N'[SmsMessageLogs]', N'U') IS NULL
BEGIN
    CREATE TABLE [SmsMessageLogs] (
        [Id] int NOT NULL IDENTITY,
        [RecipientMobile] nvarchar(20) NOT NULL,
        [MessageText] nvarchar(max) NOT NULL,
        [MessageType] nvarchar(80) NOT NULL,
        [Provider] nvarchar(80) NOT NULL,
        [Status] nvarchar(80) NOT NULL,
        [ProviderStatusCode] nvarchar(50) NULL,
        [ProviderMessageId] nvarchar(100) NULL,
        [ProviderResponse] nvarchar(max) NULL,
        [ErrorMessage] nvarchar(max) NULL,
        [EntityName] nvarchar(100) NULL,
        [EntityId] int NULL,
        [PatientId] int NULL,
        [CreatedByUserId] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        [SentAt] datetime2 NULL,
        CONSTRAINT [PK_SmsMessageLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SmsMessageLogs_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SmsMessageLogs_AppUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AppUsers] ([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_SmsMessageLogs_CreatedAt] ON [SmsMessageLogs] ([CreatedAt]);
    CREATE INDEX [IX_SmsMessageLogs_EntityName_EntityId] ON [SmsMessageLogs] ([EntityName], [EntityId]);
    CREATE INDEX [IX_SmsMessageLogs_PatientId] ON [SmsMessageLogs] ([PatientId]);
    CREATE INDEX [IX_SmsMessageLogs_CreatedByUserId] ON [SmsMessageLogs] ([CreatedByUserId]);
END

IF OBJECT_ID(N'[SmsTemplates]', N'U') IS NULL
BEGIN
    CREATE TABLE [SmsTemplates] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(80) NOT NULL,
        [Title] nvarchar(120) NOT NULL,
        [MessageType] nvarchar(80) NOT NULL,
        [Body] nvarchar(max) NOT NULL,
        [ProviderPatternCode] nvarchar(100) NULL,
        [UsePattern] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SmsTemplates] PRIMARY KEY ([Id])
    );
    CREATE UNIQUE INDEX [IX_SmsTemplates_Code] ON [SmsTemplates] ([Code]);
END

IF NOT EXISTS (SELECT 1 FROM [MedicalServices] WHERE [Title] = N'نسخه‌نویسی / مشاوره نسخه')
BEGIN
    INSERT INTO [MedicalServices] ([Title], [Price], [DurationMinutes], [Description], [IsActive])
    VALUES (N'نسخه‌نویسی / مشاوره نسخه', 0, 0, N'تعرفه پیش‌فرض درخواست نسخه و مشاوره نسخه', 1);
END

IF OBJECT_ID(N'[SmsTemplates]', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [SmsTemplates] WHERE [Code] = N'PrescriptionTrackingCode')
BEGIN
    INSERT INTO [SmsTemplates] ([Code], [Title], [MessageType], [Body], [ProviderPatternCode], [UsePattern], [IsActive], [CreatedAt])
    VALUES (N'PrescriptionTrackingCode', N'ارسال کد رهگیری نسخه', N'کد رهگیری نسخه', N'بیمار گرامی، نسخه شما در سامانه ثبت شد. کد رهگیری نسخه: {{TrackingCode}} - نیکان سلامت', NULL, 0, 1, GETDATE());
END

IF OBJECT_ID(N'[SmsTemplates]', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [SmsTemplates] WHERE [Code] = N'PublicPrescriptionRequestReceived')
BEGIN
    INSERT INTO [SmsTemplates] ([Code], [Title], [MessageType], [Body], [ProviderPatternCode], [UsePattern], [IsActive], [CreatedAt])
    VALUES (N'PublicPrescriptionRequestReceived', N'ثبت درخواست عمومی نسخه', N'ثبت درخواست عمومی نسخه', N'درخواست نسخه شما در نیکان سلامت ثبت شد. کد پیگیری: {{RequestCode}}', NULL, 0, 1, GETDATE());
END

");
}

static bool IsPathAllowedForRole(PathString path, string? role, string? serviceDomains)
{
    var p = path.Value ?? "/";
    // مسیرهای عمومی و Aliasهای کوتاه ماژول نسخه/درگاه خدمات
    if (p.StartsWith("/Meetings", StringComparison.OrdinalIgnoreCase)) return true;
    if (p.StartsWith("/api/system/time", StringComparison.OrdinalIgnoreCase)) return true;
    if (p.StartsWith("/PrescriptionRequests/Public", StringComparison.OrdinalIgnoreCase)
        || p.StartsWith("/PrescriptionRequests/PublicThanks", StringComparison.OrdinalIgnoreCase)
        || p.StartsWith("/rx", StringComparison.OrdinalIgnoreCase)
        || p.StartsWith("/services", StringComparison.OrdinalIgnoreCase)
        || p.StartsWith("/public", StringComparison.OrdinalIgnoreCase)) return true;
    if (string.IsNullOrWhiteSpace(role)) return false;
    if (role is AppRole.Admin or AppRole.TreatmentManager) return true;

    // کاربران خدماتی به صورت داینامیک از روی ServiceDomains محدود می‌شوند، نه اسم شخص یا Role ثابت.
    // نقش‌های هوم‌کر قبل از این محدودیت، مسیرهای اختصاصی خودشان را دارند.
    if (role is not AppRole.HomeCareNurse and not AppRole.HomeCareCompany && HasServiceDomains(serviceDomains))
    {
        return p.StartsWith("/Account", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/PatientServices", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/PatientReferrals/MyWork", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/PatientReferrals/Result", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/Patients", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/PrescriptionRequests", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/prescriptions", StringComparison.OrdinalIgnoreCase);
    }

    // کارشناس فالواپ فقط فالواپ‌های خودش و پروفایل را دارد.
    if (role is AppRole.FollowUpExpert)
    {
        return p == "/"
            || p.StartsWith("/Home", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/Account", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/FollowUps", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/Patients/Details", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/PrescriptionRequests", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/prescriptions", StringComparison.OrdinalIgnoreCase);
    }

    if (role is AppRole.Finance)
    {
        return p == "/"
            || p.StartsWith("/Home", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/Account", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/Referrers", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/ReferrerPayments", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/PrescriptionRequests", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/prescriptions", StringComparison.OrdinalIgnoreCase);
    }

    if (role is AppRole.HospitalPhysicianAssistant)
    {
        return p == "/" || p.StartsWith("/Home", StringComparison.OrdinalIgnoreCase) || p.StartsWith("/Account", StringComparison.OrdinalIgnoreCase) || p.StartsWith("/HospitalVisitStatistics", StringComparison.OrdinalIgnoreCase);
    }

    if (role is AppRole.HomeCareCompany or AppRole.HomeCareNurse)
    {
        return p == "/"
            || p.StartsWith("/Home", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/Account", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/HomeCarePlans", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("/HomeCareVisits", StringComparison.OrdinalIgnoreCase)
            || (role is AppRole.HomeCareCompany && p.StartsWith("/HomeCareNurses", StringComparison.OrdinalIgnoreCase));
    }

    return true;
}

static string GetDefaultPathForRole(string? role, string? serviceDomains)
{
    if (role is not AppRole.HomeCareNurse and not AppRole.HomeCareCompany && HasServiceDomains(serviceDomains)) return "/PatientReferrals/MyWork";

    return role switch
    {
        AppRole.SpeechTherapist or AppRole.NeuromodulationExpert or AppRole.ServiceExpert => "/PatientReferrals/MyWork",
        AppRole.FollowUpExpert => "/FollowUps?filter=mine",
        AppRole.HomeCareCompany => "/HomeCarePlans?filter=mine",
        AppRole.HomeCareNurse => "/HomeCarePlans?filter=mine",
        AppRole.HospitalPhysicianAssistant => "/HospitalVisitStatistics",
        AppRole.Finance => "/ReferrerPayments",
        _ => "/Home"
    };
}

static bool HasServiceDomains(string? serviceDomains) => !string.IsNullOrWhiteSpace(serviceDomains)
    && serviceDomains.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Any();
