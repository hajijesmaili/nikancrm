using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _context;
    public HomeController(AppDbContext context) => _context = context;

    private static readonly string[] ClosedFollowUpStatuses = { "انجام شد", "لغو شد", "پاسخ نداد", "پاسخ نداد - مختومه" };

    public async Task<IActionResult> Index(string? managerHospitalName, string? managerWardName)
    {
        // RC40.2.2: The hospital physician assistant has a focused workspace and
        // should not enter the general CRM dashboard after login or by opening /.
        if (User.IsInRole(AppRole.HospitalPhysicianAssistant)
            && !User.IsInRole(AppRole.Admin)
            && !User.IsInRole(AppRole.TreatmentManager))
        {
            return RedirectToAction("Index", "HospitalVisitStatistics");
        }

        var currentUser = User.Identity?.Name;
        var currentUserIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int.TryParse(currentUserIdText, out var currentUserId);
        var isAdmin = User.IsInRole(AppRole.Admin) || User.IsInRole(AppRole.TreatmentManager);
        var closedFollowUpStatuses = await GetClosedFollowUpStatusesAsync();
        var overdueFollowUpStatuses = await GetOverdueFollowUpStatusesAsync();

        ViewBag.PatientCount = await ScopedPatients().CountAsync();
        ViewBag.TodayAppointmentCount = await _context.Appointments.CountAsync(x => x.AppointmentDate.Date == DateTime.Today);
        ViewBag.TodayFollowUpCount = isAdmin
            ? await ScopedFollowUps().CountAsync(x => x.FollowUpDate.Date == DateTime.Today)
            : await ScopedFollowUps().CountAsync(x => x.FollowUpDate.Date == DateTime.Today && (x.AssignedToUserId == currentUserId || x.AssignedToUserId == null));
        ViewBag.ServiceCount = await _context.MedicalServices.CountAsync(x => x.IsActive);
        ViewBag.PatientServiceRecordCount = await ScopedPatientServiceRecords().CountAsync();
        ViewBag.MyServiceCount = await ScopedPatientServiceRecords().CountAsync(x => x.CreatedBy == currentUser);
        ViewBag.MyOpenReferralCount = isAdmin
            ? await ScopedPatientReferrals().CountAsync(x => !ClosedFollowUpStatuses.Contains(x.Status))
            : await ScopedPatientReferrals().CountAsync(x => !ClosedFollowUpStatuses.Contains(x.Status) && (x.AssignedToUserId == currentUserId || x.AssignedToUserId == null));
        ViewBag.ActiveHomeCareCount = isAdmin
            ? await ActiveHomeCareQuery(ScopedHomeCarePlans()).CountAsync()
            : await ActiveHomeCareQuery(ScopedHomeCarePlans()).CountAsync(x => x.ResponsibleUserId == currentUserId || x.ResponsibleUserId == null);
        ViewBag.WaitingHomeCarePhysicianReviewCount = await _context.HomeCareVisits
            .CountAsync(x => x.NeedDoctorReview && x.PhysicianReviewStatus == "در انتظار بررسی پزشک");
        ViewBag.UnassignedHomeCareCount = await ActiveHomeCareQuery(ScopedHomeCarePlans())
            .CountAsync(x => x.ResponsibleUserId == null);
        var scopedHomeCarePlanIds = ScopedHomeCarePlans().Select(x => x.Id);
        ViewBag.UnseenHomeCareOrderCount = await _context.HomeCareVisits
            .CountAsync(x => scopedHomeCarePlanIds.Contains(x.HomeCarePlanId)
                && x.PhysicianOrderText != null
                && x.PhysicianOrderText != ""
                && x.OrderSeenAt == null);

        if (User.IsInRole(AppRole.HomeCareCompany))
        {
            var partnerCompanyName = User.FindFirstValue("HomeCareCompanyName") ?? string.Empty;
            var partnerHomeCarePlans = ScopedHomeCarePlans();
            var activePartnerHomeCarePlans = ActiveHomeCareQuery(partnerHomeCarePlans);
            var todayPartnerHomeCarePlans = activePartnerHomeCarePlans.Where(x => x.StartDate.Date <= DateTime.Today);

            ViewBag.PartnerCompanyName = string.IsNullOrWhiteSpace(partnerCompanyName) ? "شرکت هوم‌کر" : partnerCompanyName;
            ViewBag.PartnerActiveHomeCareCount = await activePartnerHomeCarePlans.CountAsync();
            ViewBag.PartnerTodayHomeCareCount = await todayPartnerHomeCarePlans.CountAsync();
            ViewBag.PartnerPendingReportCount = await todayPartnerHomeCarePlans.CountAsync(x => !x.Visits.Any(v => v.VisitDate.Date == DateTime.Today));
            ViewBag.PartnerCompletedHomeCareCount = await partnerHomeCarePlans.CountAsync(x => x.EndDate != null || x.Status == "پایان یافته" || x.Status == "تکمیل شده");
            ViewBag.PartnerNeedDoctorReviewCount = await _context.HomeCareVisits
                .Include(x => x.HomeCarePlan)
                .Where(x => x.HomeCarePlan != null && x.NeedDoctorReview && x.PhysicianReviewStatus == "در انتظار بررسی پزشک" && x.HomeCarePlan.CompanyName == partnerCompanyName)
                .CountAsync();
            ViewBag.PartnerUnassignedNurseCount = await activePartnerHomeCarePlans.CountAsync(x => x.ResponsibleUserId == null);
            ViewBag.PartnerUnseenOrderCount = await _context.HomeCareVisits
                .Include(x => x.HomeCarePlan)
                .CountAsync(x => x.HomeCarePlan != null
                    && x.HomeCarePlan.CompanyName == partnerCompanyName
                    && x.PhysicianOrderText != null
                    && x.PhysicianOrderText != ""
                    && x.OrderSeenAt == null);

            ViewBag.PartnerTodayVisits = await _context.HomeCareVisits
                .Include(x => x.HomeCarePlan).ThenInclude(x => x!.Patient)
                .Include(x => x.CreatedByUser)
                .Where(x => x.VisitDate.Date == DateTime.Today && x.HomeCarePlan != null && x.HomeCarePlan.CompanyName == partnerCompanyName)
                .OrderByDescending(x => x.VisitDate)
                .Take(6)
                .ToListAsync();

            ViewBag.PartnerRecentVisits = await _context.HomeCareVisits
                .Include(x => x.HomeCarePlan).ThenInclude(x => x!.Patient)
                .Include(x => x.CreatedByUser)
                .Where(x => x.HomeCarePlan != null && x.HomeCarePlan.CompanyName == partnerCompanyName)
                .OrderByDescending(x => x.VisitDate)
                .ThenByDescending(x => x.Id)
                .Take(6)
                .ToListAsync();

            ViewBag.PartnerDashboardHomeCares = await activePartnerHomeCarePlans
                .Include(x => x.Patient)
                .Include(x => x.Visits)
                .OrderBy(x => x.EndDate ?? DateTime.MaxValue)
                .ThenBy(x => x.StartDate)
                .Take(8)
                .ToListAsync();
        }

        // RC42.2: load upcoming meetings using Tehran local time. Admin/TreatmentManager
        // can see all upcoming meetings; other users only see meetings they created or joined.
        var dashboardNow = GetTehranNow();
        var dashboardTomorrow = dashboardNow.Date.AddDays(1);
        var dashboardDayAfterTomorrow = dashboardNow.Date.AddDays(2);

        var dashboardMeetingsQuery = _context.Meetings
            .AsNoTracking()
            .Include(x => x.CreatedByUser)
            .Where(x => !x.IsDeleted
                && !x.IsCancelled
                && x.StartAt >= dashboardNow);

        if (!isAdmin)
        {
            dashboardMeetingsQuery = dashboardMeetingsQuery
                .Where(x => x.CreatedByUserId == currentUserId
                    || x.Participants.Any(p => p.UserId == currentUserId));
        }

        var canLoadDashboardMeetings = isAdmin || currentUserId > 0;
        ViewBag.UpcomingMeetings = canLoadDashboardMeetings
            ? await dashboardMeetingsQuery.OrderBy(x => x.StartAt).Take(3).ToListAsync()
            : new List<Meeting>();
        ViewBag.TodayMeetingCount = canLoadDashboardMeetings
            ? await dashboardMeetingsQuery.CountAsync(x => x.StartAt >= dashboardNow && x.StartAt < dashboardTomorrow)
            : 0;
        ViewBag.TomorrowMeetingCount = canLoadDashboardMeetings
            ? await dashboardMeetingsQuery.CountAsync(x => x.StartAt >= dashboardTomorrow && x.StartAt < dashboardDayAfterTomorrow)
            : 0;
        ViewBag.NextMeetingWithinHour = canLoadDashboardMeetings
            ? await dashboardMeetingsQuery
                .Where(x => x.StartAt <= dashboardNow.AddHours(1))
                .OrderBy(x => x.StartAt)
                .FirstOrDefaultAsync()
            : null;
        ViewBag.DashboardTehranNow = dashboardNow;

        ViewBag.UnreadNotificationCount = await _context.InternalNotifications.CountAsync(x => !x.IsRead && (isAdmin || x.AssignedToUserId == currentUserId || x.AssignedToUserId == null));
        ViewBag.PendingReferrerPaymentCount = await ScopedReferrerPayments().CountAsync(x => x.Status == "در انتظار پرداخت" || x.Status == "نیازمند بررسی");

        ViewBag.RecentPatients = await ScopedPatients()
            .Include(x => x.Referrals)
            .Include(x => x.Referrer)
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Take(6)
            .ToListAsync();

        ViewBag.TodayAppointments = await _context.Appointments
            .Include(x => x.Patient)
            .Include(x => x.MedicalService)
            .Where(x => x.AppointmentDate.Date == DateTime.Today)
            .OrderBy(x => x.AppointmentDate)
            .Take(6)
            .ToListAsync();

        ViewBag.MyOpenReferrals = await ScopedPatientReferrals()
            .Include(x => x.Patient)
            .Include(x => x.AssignedToUser)
            .Where(x => !ClosedFollowUpStatuses.Contains(x.Status) && (isAdmin || x.AssignedToUserId == currentUserId || x.AssignedToUserId == null))
            .OrderBy(x => x.DueDate ?? x.ReferralDate)
            .Take(5)
            .ToListAsync();

        ViewBag.MyActiveHomeCares = await ScopedHomeCarePlans()
            .Include(x => x.Patient)
            .Include(x => x.ResponsibleUser)
            .Where(x => x.EndDate == null && x.Status != "پایان یافته" && x.Status != "تکمیل شده" && x.Status != "لغو شده" && (isAdmin || x.ResponsibleUserId == currentUserId || x.ResponsibleUserId == null))
            .OrderBy(x => x.StartDate)
            .Take(5)
            .ToListAsync();

        ViewBag.WaitingHomeCarePhysicianReviews = await _context.HomeCareVisits
            .Include(x => x.HomeCarePlan).ThenInclude(x => x!.Patient)
            .Include(x => x.CreatedByUser)
            .Where(x => x.NeedDoctorReview && x.PhysicianReviewStatus == "در انتظار بررسی پزشک")
            .OrderByDescending(x => x.ReportPriority == "فوری")
            .ThenByDescending(x => x.ReportPriority == "مهم")
            .ThenByDescending(x => x.VisitDate)
            .Take(5)
            .ToListAsync();

        ViewBag.MyRecentServices = await ScopedPatientServiceRecords()
            .Include(x => x.Patient)
            .Include(x => x.MedicalService)
            .Where(x => x.CreatedBy == currentUser)
            .OrderByDescending(x => x.CreatedAt)
            .Take(5)
            .ToListAsync();

        ViewBag.Notifications = await _context.InternalNotifications
            .Include(x => x.Patient)
            .Where(x => !x.IsRead && (isAdmin || x.AssignedToUserId == currentUserId || x.AssignedToUserId == null))
            .OrderByDescending(x => x.Priority == "فوری")
            .ThenByDescending(x => x.CreatedAt)
            .Take(5)
            .ToListAsync();

        ViewBag.PendingReferrerPayments = await ScopedReferrerPayments()
            .Include(x => x.Referrer)
            .Include(x => x.Patient)
            .Where(x => x.Status == "در انتظار پرداخت" || x.Status == "نیازمند بررسی")
            .OrderByDescending(x => x.CreatedAt)
            .Take(5)
            .ToListAsync();

        var activeHospitalizationCount = await ScopedPatientHospitalizations()
            .CountAsync(x => x.DischargeDate == null || x.Status == "در حال بستری");
        var todayFollowUpAlertCount = isAdmin
            ? await ScopedFollowUps().CountAsync(x => x.FollowUpDate.Date == DateTime.Today && !closedFollowUpStatuses.Contains(x.Status))
            : await ScopedFollowUps().CountAsync(x => x.FollowUpDate.Date == DateTime.Today && !closedFollowUpStatuses.Contains(x.Status) && (x.AssignedToUserId == currentUserId || x.AssignedToUserId == null));
        var pendingReferrerPaymentCountForAlert = await ScopedReferrerPayments().CountAsync(x => x.Status == "در انتظار پرداخت" || x.Status == "نیازمند بررسی");
        var overdueFollowUpCount = isAdmin
            ? await ScopedFollowUps().CountAsync(x => x.FollowUpDate.Date < DateTime.Today && overdueFollowUpStatuses.Contains(x.Status))
            : await ScopedFollowUps().CountAsync(x => x.FollowUpDate.Date < DateTime.Today && overdueFollowUpStatuses.Contains(x.Status) && (x.AssignedToUserId == currentUserId || x.AssignedToUserId == null));
        var overdueReferralCount = isAdmin
            ? await ScopedPatientReferrals().CountAsync(x => x.DueDate.HasValue && x.DueDate.Value.Date < DateTime.Today && !ClosedFollowUpStatuses.Contains(x.Status))
            : await ScopedPatientReferrals().CountAsync(x => x.DueDate.HasValue && x.DueDate.Value.Date < DateTime.Today && !ClosedFollowUpStatuses.Contains(x.Status) && (x.AssignedToUserId == currentUserId || x.AssignedToUserId == null));
        var pendingServiceCount = await ScopedPatientServiceRecords().CountAsync(x => x.Status != "انجام شده" && x.Status != "انجام شد" && x.Status != "لغو شده");
        var activeHomeCareCountForAlert = isAdmin
            ? await ActiveHomeCareQuery(ScopedHomeCarePlans()).CountAsync()
            : await ActiveHomeCareQuery(ScopedHomeCarePlans()).CountAsync(x => x.ResponsibleUserId == currentUserId || x.ResponsibleUserId == null);

        var smartAlerts = new List<InternalNotification>();
        if (overdueFollowUpCount > 0) smartAlerts.Add(new InternalNotification { Title = "فالواپ عقب‌افتاده", Message = $"{overdueFollowUpCount} فالواپ از موعد مقرر گذشته است.", Priority = "فوری", Url = "/FollowUps?filter=overdue" });
        if (todayFollowUpAlertCount > 0) smartAlerts.Add(new InternalNotification { Title = "فالواپ‌های امروز", Message = $"{todayFollowUpAlertCount} فالواپ برای امروز ثبت شده است.", Priority = "مهم", Url = "/FollowUps?filter=today" });
        if (overdueReferralCount > 0) smartAlerts.Add(new InternalNotification { Title = "ارجاعات عقب‌افتاده", Message = $"{overdueReferralCount} ارجاع یا مسیر درمان از موعد عبور کرده است.", Priority = "فوری", Url = "/PatientReferrals?filter=overdue" });
        if (pendingServiceCount > 0) smartAlerts.Add(new InternalNotification { Title = "خدمات در انتظار", Message = $"{pendingServiceCount} خدمت هنوز نتیجه نهایی ندارد.", Priority = "مهم", Url = "/PatientServices" });
        if (activeHomeCareCountForAlert > 0) smartAlerts.Add(new InternalNotification { Title = "هوم‌کر فعال", Message = $"{activeHomeCareCountForAlert} برنامه هوم‌کر فعال در جریان است.", Priority = "عادی", Url = "/HomeCarePlans?filter=active" });
        if ((int)ViewBag.WaitingHomeCarePhysicianReviewCount > 0) smartAlerts.Add(new InternalNotification { Title = "گزارش هوم‌کر منتظر بررسی", Message = $"{ViewBag.WaitingHomeCarePhysicianReviewCount} گزارش پرستار منتظر دستور پزشک است.", Priority = "فوری", Url = "/HomeCareVisits/PhysicianDashboard" });
        if (pendingReferrerPaymentCountForAlert > 0) smartAlerts.Add(new InternalNotification { Title = "پرداخت معرف", Message = $"{pendingReferrerPaymentCountForAlert} پرداخت معرف در انتظار بررسی است.", Priority = "مهم", Url = "/ReferrerPayments" });
        ViewBag.SmartAlerts = smartAlerts.Take(6).ToList();

        ViewBag.ReportsDashboard = new ReportsDashboardViewModel
        {
            TotalPatients = await ScopedPatients().CountAsync(),
            ActivePatients = await ScopedPatients().CountAsync(x => !x.IsClosed),
            ClosedPatients = await ScopedPatients().CountAsync(x => x.IsClosed),
            ActiveHospitalizations = activeHospitalizationCount,
            ActiveHomeCares = await ActiveHomeCareQuery(ScopedHomeCarePlans()).CountAsync(),
            PendingFollowUps = await ScopedFollowUps().CountAsync(x => !closedFollowUpStatuses.Contains(x.Status)),
            OverdueFollowUps = overdueFollowUpCount,
            OpenReferrals = await ScopedPatientReferrals().CountAsync(x => !ClosedFollowUpStatuses.Contains(x.Status)),
            PendingServices = pendingServiceCount,
            CompletedServices = await ScopedPatientServiceRecords().CountAsync(x => x.Status == "انجام شده" || x.Status == "انجام شد"),
            PendingReferrerPayments = pendingReferrerPaymentCountForAlert
        };

        var reports = (ReportsDashboardViewModel)ViewBag.ReportsDashboard;
        reports.PatientsBySource = await ScopedPatients()
            .GroupBy(x => string.IsNullOrWhiteSpace(x.EntrySource) ? "نامشخص" : x.EntrySource)
            .Select(g => new ReportCountItem { Title = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).Take(6).ToListAsync();
        reports.HospitalizationsByHospital = await ScopedPatientHospitalizations()
            .Where(x => x.DischargeDate == null || x.Status == "در حال بستری")
            .GroupBy(x => string.IsNullOrWhiteSpace(x.HospitalName) ? "نامشخص" : x.HospitalName)
            .Select(g => new ReportCountItem { Title = g.Key, Count = g.Select(x => x.PatientId).Distinct().Count() })
            .OrderByDescending(x => x.Count).Take(6).ToListAsync();

        foreach (var item in reports.HospitalizationsByHospital)
            item.Url = $"/PatientHospitalizations/Report?hospitalName={Uri.EscapeDataString(item.Title)}";

        var hospitalizationDepartmentRows = await ScopedPatientHospitalizations()
            .Where(x => x.DischargeDate == null || x.Status == "در حال بستری")
            .GroupBy(x => new
            {
                Hospital = string.IsNullOrWhiteSpace(x.HospitalName) ? "نامشخص" : x.HospitalName,
                Ward = string.IsNullOrWhiteSpace(x.WardName) ? "بخش نامشخص" : x.WardName
            })
            .Select(g => new
            {
                g.Key.Hospital,
                g.Key.Ward,
                Count = g.Select(x => x.PatientId).Distinct().Count()
            })
            .OrderBy(x => x.Hospital)
            .ThenByDescending(x => x.Count)
            .ToListAsync();

        reports.HospitalizationsByHospitalDepartment = hospitalizationDepartmentRows
            .Select(x => new ReportCountItem
            {
                Title = $"{x.Hospital} / {x.Ward}",
                Count = x.Count,
                Url = $"/PatientHospitalizations/Report?hospitalName={Uri.EscapeDataString(x.Hospital)}&wardName={Uri.EscapeDataString(x.Ward)}"
            })
            .ToList();

        reports.HospitalizationDepartmentGroups = hospitalizationDepartmentRows
            .GroupBy(x => x.Hospital)
            .Select(g => new ReportGroupItem
            {
                Title = g.Key,
                Count = g.Sum(x => x.Count),
                Url = $"/PatientHospitalizations/Report?hospitalName={Uri.EscapeDataString(g.Key)}",
                Children = g.OrderByDescending(x => x.Count).Select(x => new ReportCountItem
                {
                    Title = x.Ward,
                    Count = x.Count,
                    Url = $"/PatientHospitalizations/Report?hospitalName={Uri.EscapeDataString(x.Hospital)}&wardName={Uri.EscapeDataString(x.Ward)}"
                }).ToList()
            })
            .OrderByDescending(x => x.Count)
            .Take(6)
            .ToList();

        await PopulateManagementDoctorAdmissionCardAsync(reports, managerHospitalName, managerWardName);
        reports.HomeCareByStatus = await ScopedHomeCarePlans()
            .GroupBy(x => string.IsNullOrWhiteSpace(x.Status) ? "نامشخص" : x.Status)
            .Select(g => new ReportCountItem { Title = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).Take(6).ToListAsync();
        reports.FollowUpsByStatus = await ScopedFollowUps()
            .GroupBy(x => string.IsNullOrWhiteSpace(x.Status) ? "نامشخص" : x.Status)
            .Select(g => new ReportCountItem { Title = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).Take(6).ToListAsync();
        reports.ServicesByType = await ScopedPatientServiceRecords()
            .Include(x => x.MedicalService)
            .GroupBy(x => x.MedicalService != null ? x.MedicalService.Title : "نامشخص")
            .Select(g => new ReportCountItem { Title = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).Take(6).ToListAsync();
        reports.ReferralsByType = await ScopedPatientReferrals()
            .GroupBy(x => string.IsNullOrWhiteSpace(x.ReferralType) ? "نامشخص" : x.ReferralType)
            .Select(g => new ReportCountItem { Title = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).Take(6).ToListAsync();

        var todayFollowUpsQuery = ScopedFollowUps()
            .Include(x => x.Patient)
            .Include(x => x.AssignedToUser)
            .Include(x => x.PatientReferral)
            .Where(x => x.FollowUpDate.Date == DateTime.Today);
        if (!isAdmin)
            todayFollowUpsQuery = todayFollowUpsQuery.Where(x => x.AssignedToUserId == currentUserId || x.AssignedToUserId == null);

        ViewBag.TodayFollowUps = await todayFollowUpsQuery
            .OrderBy(x => x.FollowUpDate)
            .Take(6)
            .ToListAsync();

        var importantFollowUpsQuery = ScopedFollowUps()
            .Include(x => x.Patient)
            .Include(x => x.AssignedToUser)
            .Where(x => !closedFollowUpStatuses.Contains(x.Status));
        if (!isAdmin)
            importantFollowUpsQuery = importantFollowUpsQuery.Where(x => x.AssignedToUserId == currentUserId || x.AssignedToUserId == null);

        ViewBag.ImportantFollowUps = await importantFollowUpsQuery
            .OrderBy(x => x.FollowUpDate)
            .Take(5)
            .ToListAsync();

        return View();
    }


    [HttpGet]
    public async Task<IActionResult> ManagementDoctorAdmissionsCard(string? managerHospitalName, string? managerWardName)
    {
        var reports = new ReportsDashboardViewModel();
        await PopulateManagementDoctorAdmissionCardAsync(reports, managerHospitalName, managerWardName);
        return PartialView("_ManagementDoctorAdmissionsCard", reports);
    }

    private async Task PopulateManagementDoctorAdmissionCardAsync(ReportsDashboardViewModel reports, string? managerHospitalName, string? managerWardName)
    {
        reports.SelectedManagementHospitalName = managerHospitalName;
        reports.SelectedManagementWardName = managerWardName;

        ViewBag.ManagementHospitals = await ScopedPatientHospitalizations()
            .Where(x => x.DischargeDate == null || x.Status == "در حال بستری")
            .Select(x => string.IsNullOrWhiteSpace(x.HospitalName) ? "نامشخص" : x.HospitalName)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync();

        ViewBag.ManagementDepartments = string.IsNullOrWhiteSpace(managerHospitalName)
            ? await ScopedPatientHospitalizations()
                .Where(x => x.DischargeDate == null || x.Status == "در حال بستری")
                .Select(x => string.IsNullOrWhiteSpace(x.WardName) ? "بخش نامشخص" : x.WardName!)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync()
            : await ScopedPatientHospitalizations()
                .Where(x => (x.DischargeDate == null || x.Status == "در حال بستری") && x.HospitalName == managerHospitalName)
                .Select(x => string.IsNullOrWhiteSpace(x.WardName) ? "بخش نامشخص" : x.WardName!)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync();

        var managerDoctorQuery = ScopedPatientHospitalizations()
            .Include(x => x.Doctor)
            .Where(x => x.DischargeDate == null || x.Status == "در حال بستری")
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(managerHospitalName))
            managerDoctorQuery = managerDoctorQuery.Where(x => x.HospitalName == managerHospitalName);

        if (!string.IsNullOrWhiteSpace(managerWardName))
        {
            if (managerWardName == "بخش نامشخص")
                managerDoctorQuery = managerDoctorQuery.Where(x => string.IsNullOrWhiteSpace(x.WardName));
            else
                managerDoctorQuery = managerDoctorQuery.Where(x => x.WardName == managerWardName);
        }

        reports.SelectedManagementHospitalizationCount = await managerDoctorQuery
            .Select(x => x.PatientId)
            .Distinct()
            .CountAsync();

        reports.HospitalizationsByDoctor = await managerDoctorQuery
            .GroupBy(x => new
            {
                Hospital = string.IsNullOrWhiteSpace(x.HospitalName) ? "نامشخص" : x.HospitalName,
                Ward = string.IsNullOrWhiteSpace(x.WardName) ? "بخش نامشخص" : x.WardName!,
                x.DoctorId,
                DoctorName = x.Doctor != null ? x.Doctor.FullName : "پزشک نامشخص"
            })
            .Select(g => new DoctorHospitalizationReportItem
            {
                HospitalName = g.Key.Hospital,
                WardName = g.Key.Ward,
                DoctorId = g.Key.DoctorId,
                DoctorName = g.Key.DoctorName,
                PatientCount = g.Select(x => x.PatientId).Distinct().Count(),
                RecordCount = g.Count()
            })
            .OrderBy(x => x.HospitalName)
            .ThenByDescending(x => x.PatientCount)
            .ThenBy(x => x.WardName)
            .ThenBy(x => x.DoctorName)
            .Take(50)
            .ToListAsync();

        foreach (var item in reports.HospitalizationsByDoctor)
        {
            item.Url = $"/PatientHospitalizations/Report?hospitalName={Uri.EscapeDataString(item.HospitalName)}&wardName={Uri.EscapeDataString(item.WardName)}&doctorId={item.DoctorId}&status={Uri.EscapeDataString("فعال")}";
        }
    }


    private record FollowUpStatusRule(string Value, bool IsFollowUpClosed, bool RequiresRetryDate, bool CreatesNextFollowUp, bool ShowInOverdue);

    private async Task<List<FollowUpStatusRule>> GetFollowUpStatusRulesAsync()
    {
        var rawStatuses = await _context.SettingOptions
            .Where(x => x.GroupKey == "FollowUpStatuses" && x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Title)
            .Select(x => new
            {
                x.Title,
                x.Value,
                x.IsFollowUpClosed,
                x.RequiresRetryDate,
                x.CreatesNextFollowUp,
                x.ShowInOverdue
            })
            .ToListAsync();

        var rules = rawStatuses
            .Select(x => new FollowUpStatusRule(
                string.IsNullOrWhiteSpace(x.Value) ? x.Title.Trim() : x.Value.Trim(),
                x.IsFollowUpClosed,
                x.RequiresRetryDate,
                x.CreatesNextFollowUp,
                x.ShowInOverdue))
            .Where(x => !string.IsNullOrWhiteSpace(x.Value))
            .GroupBy(x => x.Value)
            .Select(g => g.First())
            .ToList();

        if (!rules.Any())
        {
            rules = new List<FollowUpStatusRule>
            {
                new("در انتظار انجام", false, false, false, true),
                new("در حال انجام", false, false, false, false),
                new("تماس گرفته شد", true, false, false, false),
                new("پاسخ نداد", true, false, false, false),
                new("نیاز به تماس مجدد", false, true, false, false),
                new("پاسخ نداد - مختومه", true, false, false, false),
                new("پاسخ نداد - نیاز به تماس مجدد", false, true, false, false),
                new("ارجاع به پزشک", true, false, false, false),
                new("انجام شد", true, false, true, false),
                new("لغو شد", true, false, false, false)
            };
        }

        return rules;
    }


    private List<string> GetCurrentHospitalScopes()
    {
        var value = User.FindFirst("HospitalScope")?.Value;
        if (string.IsNullOrWhiteSpace(value)) return new List<string>();
        var raw = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct()
            .ToList();
        var expanded = new List<string>();
        foreach (var item in raw)
        {
            expanded.Add(item);
            if (item.StartsWith("بیمارستان ")) expanded.Add(item.Replace("بیمارستان ", "").Trim());
            else expanded.Add($"بیمارستان {item}");
        }
        return expanded.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
    }

    private static IQueryable<HomeCarePlan> ActiveHomeCareQuery(IQueryable<HomeCarePlan> query)
        => query.Where(x => x.EndDate == null && x.Status != "پایان یافته" && x.Status != "تکمیل شده" && x.Status != "لغو شده");

    private IQueryable<Patient> ScopedPatients()
    {
        var scopes = GetCurrentHospitalScopes();
        var companyScopes = GetCurrentHomeCareCompanyScopes();
        var query = _context.Patients.AsQueryable();
        if (companyScopes.Any())
            query = query.Where(x => x.HomeCarePlans.Any(h => companyScopes.Contains(h.CompanyName)));
        return scopes.Any() ? query.Where(x => x.Hospitalizations.Any(h => scopes.Contains(h.HospitalName))) : query;
    }

    private IQueryable<PatientHospitalization> ScopedPatientHospitalizations()
    {
        var scopes = GetCurrentHospitalScopes();
        var query = _context.PatientHospitalizations.AsQueryable();
        return scopes.Any() ? query.Where(x => scopes.Contains(x.HospitalName)) : query;
    }

    private IQueryable<FollowUp> ScopedFollowUps()
    {
        var scopes = GetCurrentHospitalScopes();
        var query = _context.FollowUps.AsQueryable();
        return scopes.Any() ? query.Where(x => x.Patient != null && x.Patient.Hospitalizations.Any(h => scopes.Contains(h.HospitalName))) : query;
    }

    private IQueryable<PatientReferral> ScopedPatientReferrals()
    {
        var scopes = GetCurrentHospitalScopes();
        var query = _context.PatientReferrals.AsQueryable();
        return scopes.Any() ? query.Where(x => x.Patient != null && x.Patient.Hospitalizations.Any(h => scopes.Contains(h.HospitalName))) : query;
    }


    private List<string> GetCurrentHomeCareCompanyScopes()
    {
        if (!User.IsInRole(AppRole.HomeCareCompany)) return new List<string>();
        var value = User.FindFirstValue("HomeCareCompanyName");
        if (string.IsNullOrWhiteSpace(value)) return new List<string>();
        return value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => !string.IsNullOrWhiteSpace(x) && !string.Equals(x, "on", StringComparison.OrdinalIgnoreCase) && !string.Equals(x, "true", StringComparison.OrdinalIgnoreCase))
            .Select(x => x.Trim())
            .Distinct()
            .ToList();
    }

    private IQueryable<HomeCarePlan> ScopedHomeCarePlans()
    {
        var scopes = GetCurrentHospitalScopes();
        var companyScopes = GetCurrentHomeCareCompanyScopes();
        var query = _context.HomeCarePlans.AsQueryable();
        if (companyScopes.Any()) query = query.Where(x => companyScopes.Contains(x.CompanyName));
        return scopes.Any() ? query.Where(x => x.Patient != null && x.Patient.Hospitalizations.Any(h => scopes.Contains(h.HospitalName))) : query;
    }

    private IQueryable<ReferrerPayment> ScopedReferrerPayments()
    {
        var scopes = GetCurrentHospitalScopes();
        var query = _context.ReferrerPayments.AsQueryable();
        return scopes.Any() ? query.Where(x => (x.PatientHospitalization != null && scopes.Contains(x.PatientHospitalization.HospitalName)) || (x.Patient != null && x.Patient.Hospitalizations.Any(h => scopes.Contains(h.HospitalName)))) : query;
    }

    private IQueryable<PatientServiceRecord> ScopedPatientServiceRecords()
    {
        var scopes = GetCurrentHospitalScopes();
        var query = _context.PatientServiceRecords.AsQueryable();
        return scopes.Any() ? query.Where(x => x.Patient != null && x.Patient.Hospitalizations.Any(h => scopes.Contains(h.HospitalName))) : query;
    }

    private IQueryable<PatientFile> ScopedPatientFiles()
    {
        var scopes = GetCurrentHospitalScopes();
        var query = _context.PatientFiles.AsQueryable();
        return scopes.Any() ? query.Where(x => x.Patient != null && x.Patient.Hospitalizations.Any(h => scopes.Contains(h.HospitalName))) : query;
    }

    private async Task<List<string>> GetClosedFollowUpStatusesAsync()
    {
        var rules = await GetFollowUpStatusRulesAsync();
        var values = rules.Where(x => x.IsFollowUpClosed).Select(x => x.Value).ToList();
        foreach (var fallback in ClosedFollowUpStatuses)
            if (!values.Contains(fallback)) values.Add(fallback);
        return values;
    }

    private async Task<List<string>> GetOverdueFollowUpStatusesAsync()
    {
        var rules = await GetFollowUpStatusRulesAsync();
        var values = rules.Where(x => x.ShowInOverdue && !x.IsFollowUpClosed).Select(x => x.Value).ToList();
        if (!values.Any()) values.Add("در انتظار انجام");
        return values;
    }


    private static DateTime GetTehranNow()
    {
        try
        {
            var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran");
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone);
        }
        catch (TimeZoneNotFoundException)
        {
            return DateTime.UtcNow.AddHours(3).AddMinutes(30);
        }
        catch (InvalidTimeZoneException)
        {
            return DateTime.UtcNow.AddHours(3).AddMinutes(30);
        }
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
