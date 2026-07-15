using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Helpers;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

[Authorize]
public class ReportsController : Controller
{
    private readonly AppDbContext _context;
    public ReportsController(AppDbContext context) => _context = context;

    private string? CurrentRole => User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
    private bool CanSeeManagementReports => CurrentRole is AppRole.Admin or AppRole.TreatmentManager;
    private bool CanSeeCareReports => CurrentRole is AppRole.Admin or AppRole.TreatmentManager or AppRole.CareCoordinator or AppRole.Reception or AppRole.Doctor;
    private bool CanSeeFinanceReports => CurrentRole is AppRole.Admin or AppRole.TreatmentManager or AppRole.Finance;

    public IActionResult Index()
    {
        // داشبورد گزارشات دیگر صفحه جداگانه ندارد؛ خلاصه مدیریتی داخل داشبورد اصلی نمایش داده می‌شود.
        // گزارشات فقط برای گزارش‌های جزئی و قابل فیلتر استفاده می‌شوند.
        return RedirectToAction("Index", "Home");
    }

    public async Task<IActionResult> Patients(string? entrySource, string? status, DateTime? fromDate, DateTime? toDate, string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        if (!CanSeeCareReports) return RedirectToAction("Index", "Home");
        var query = ScopedPatients().Include(x => x.NavigatorUser).AsQueryable();
        if (!string.IsNullOrWhiteSpace(entrySource)) query = query.Where(x => x.EntrySource == entrySource);
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (status == "بسته شده") query = query.Where(x => x.IsClosed);
            else if (status == "فعال") query = query.Where(x => !x.IsClosed);
            else query = query.Where(x => x.NavigationStatus == status);
        }
        if (fromDate.HasValue) query = query.Where(x => x.CreatedAt >= fromDate.Value.Date);
        if (toDate.HasValue) query = query.Where(x => x.CreatedAt < toDate.Value.Date.AddDays(1));
        await FillCommonLists(entrySource, status);
        ViewBag.FromDate = fromDate;
        ViewBag.ToDate = toDate;
        ViewBag.BySource = await query
            .GroupBy(x => x.EntrySource == null || x.EntrySource == "" ? "نامشخص" : x.EntrySource)
            .Select(g => new ReportCountItem { Title = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToListAsync();
        ViewBag.ByStatus = await query
            .GroupBy(x => x.IsClosed ? "بسته شده" : x.NavigationStatus)
            .Select(g => new ReportCountItem { Title = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToListAsync();
        var items = await query.ApplyNikanSort(sortBy, sortDir, q => q.OrderByDescending(x => x.CreatedAt)).ToPagedResultAsync(page, pageSize);
        return View(items);
    }

    public async Task<IActionResult> FollowUps(string? status, int? assignedToUserId, DateTime? fromDate, DateTime? toDate, string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        if (!CanSeeCareReports) return RedirectToAction("Index", "Home");
        var query = ScopedFollowUps().Include(x => x.Patient).Include(x => x.AssignedToUser).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        if (assignedToUserId.HasValue) query = query.Where(x => x.AssignedToUserId == assignedToUserId.Value);
        if (fromDate.HasValue) query = query.Where(x => x.FollowUpDate >= fromDate.Value.Date);
        if (toDate.HasValue) query = query.Where(x => x.FollowUpDate < toDate.Value.Date.AddDays(1));
        ViewBag.Statuses = new SelectList(await ScopedFollowUps().Select(x => x.Status).Distinct().ToListAsync(), status);
        ViewBag.Users = new SelectList(await _context.AppUsers.Where(x => x.IsActive).OrderBy(x => x.FullName).ToListAsync(), "Id", "FullNameWithNationalCode", assignedToUserId);
        ViewBag.FromDate = fromDate; ViewBag.ToDate = toDate;
        ViewBag.ByStatus = await query.GroupBy(x => x.Status).Select(g => new ReportCountItem { Title = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count).ToListAsync();
        var items = await query.ApplyNikanSort(sortBy, sortDir, q => q.OrderBy(x => x.FollowUpDate)).ToPagedResultAsync(page, pageSize);
        return View(items);
    }

    public async Task<IActionResult> Services(int? serviceId, string? status, string? createdBy, DateTime? fromDate, DateTime? toDate, string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        if (!CanSeeCareReports) return RedirectToAction("Index", "Home");
        var query = ScopedPatientServiceRecords().Include(x => x.Patient).Include(x => x.MedicalService).AsQueryable();
        if (serviceId.HasValue) query = query.Where(x => x.MedicalServiceId == serviceId.Value);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        if (!string.IsNullOrWhiteSpace(createdBy)) query = query.Where(x => x.CreatedBy == createdBy);
        if (fromDate.HasValue) query = query.Where(x => x.ServiceDate >= fromDate.Value.Date);
        if (toDate.HasValue) query = query.Where(x => x.ServiceDate < toDate.Value.Date.AddDays(1));
        ViewBag.Services = new SelectList(await _context.MedicalServices.Where(x => x.IsActive).OrderBy(x => x.Title).ToListAsync(), "Id", "Title", serviceId);
        ViewBag.Statuses = new SelectList(await ScopedPatientServiceRecords().Select(x => x.Status).Distinct().ToListAsync(), status);
        ViewBag.Users = new SelectList(await ScopedPatientServiceRecords().Where(x => x.CreatedBy != null).Select(x => x.CreatedBy!).Distinct().ToListAsync(), createdBy);
        ViewBag.FromDate = fromDate; ViewBag.ToDate = toDate;
        ViewBag.ByService = await query.GroupBy(x => x.MedicalService != null ? x.MedicalService.Title : "نامشخص").Select(g => new ReportCountItem { Title = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count).ToListAsync();
        var items = await query.ApplyNikanSort(sortBy, sortDir, q => q.OrderByDescending(x => x.ServiceDate)).ToPagedResultAsync(page, pageSize);
        return View(items);
    }

    public async Task<IActionResult> Referrals(string? type, string? status, int? assignedToUserId, DateTime? fromDate, DateTime? toDate, string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        if (!CanSeeCareReports) return RedirectToAction("Index", "Home");
        var query = ScopedPatientReferrals().Include(x => x.Patient).Include(x => x.AssignedToUser).AsQueryable();
        if (!string.IsNullOrWhiteSpace(type)) query = query.Where(x => x.ReferralType == type);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        if (assignedToUserId.HasValue) query = query.Where(x => x.AssignedToUserId == assignedToUserId.Value);
        if (fromDate.HasValue) query = query.Where(x => x.ReferralDate >= fromDate.Value.Date);
        if (toDate.HasValue) query = query.Where(x => x.ReferralDate < toDate.Value.Date.AddDays(1));
        ViewBag.Types = new SelectList(await ScopedPatientReferrals().Select(x => x.ReferralType).Distinct().ToListAsync(), type);
        ViewBag.Statuses = new SelectList(await ScopedPatientReferrals().Select(x => x.Status).Distinct().ToListAsync(), status);
        ViewBag.Users = new SelectList(await _context.AppUsers.Where(x => x.IsActive).OrderBy(x => x.FullName).ToListAsync(), "Id", "FullNameWithNationalCode", assignedToUserId);
        ViewBag.FromDate = fromDate; ViewBag.ToDate = toDate;
        ViewBag.ByType = await query.GroupBy(x => x.ReferralType).Select(g => new ReportCountItem { Title = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count).ToListAsync();
        var items = await query.ApplyNikanSort(sortBy, sortDir, q => q.OrderByDescending(x => x.ReferralDate)).ToPagedResultAsync(page, pageSize);
        return View(items);
    }

    public async Task<IActionResult> HomeCare(string? status, int? responsibleUserId, DateTime? fromDate, DateTime? toDate, string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        if (!CanSeeCareReports) return RedirectToAction("Index", "Home");
        var query = ScopedHomeCarePlans().Include(x => x.Patient).Include(x => x.ResponsibleUser).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        if (responsibleUserId.HasValue) query = query.Where(x => x.ResponsibleUserId == responsibleUserId.Value);
        if (fromDate.HasValue) query = query.Where(x => x.StartDate >= fromDate.Value.Date);
        if (toDate.HasValue) query = query.Where(x => x.StartDate < toDate.Value.Date.AddDays(1));
        ViewBag.Statuses = new SelectList(await ScopedHomeCarePlans().Select(x => x.Status).Distinct().ToListAsync(), status);
        ViewBag.Users = new SelectList(await _context.AppUsers.Where(x => x.IsActive).OrderBy(x => x.FullName).ToListAsync(), "Id", "FullNameWithNationalCode", responsibleUserId);
        ViewBag.FromDate = fromDate; ViewBag.ToDate = toDate;
        ViewBag.ByStatus = await query.GroupBy(x => x.Status).Select(g => new ReportCountItem { Title = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count).ToListAsync();
        ViewBag.ByCompany = await query.GroupBy(x => x.CompanyName).Select(g => new ReportCountItem { Title = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count).ToListAsync();
        var items = await query.ApplyNikanSort(sortBy, sortDir, q => q.OrderByDescending(x => x.StartDate)).ToPagedResultAsync(page, pageSize);
        return View(items);
    }

    public async Task<IActionResult> Finance(string? status, DateTime? fromDate, DateTime? toDate, string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        if (!CanSeeFinanceReports) return RedirectToAction("Index", "Home");
        var query = ScopedReferrerPayments().Include(x => x.Patient).Include(x => x.Referrer).Include(x => x.PatientHospitalization).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        if (fromDate.HasValue) query = query.Where(x => (x.PaymentDate ?? x.CreatedAt) >= fromDate.Value.Date);
        if (toDate.HasValue) query = query.Where(x => (x.PaymentDate ?? x.CreatedAt) < toDate.Value.Date.AddDays(1));
        ViewBag.Statuses = new SelectList(await ScopedReferrerPayments().Select(x => x.Status).Distinct().ToListAsync(), status);
        ViewBag.FromDate = fromDate; ViewBag.ToDate = toDate;
        ViewBag.ByStatus = await query.GroupBy(x => x.Status).Select(g => new ReportCountItem { Title = g.Key, Count = g.Count(), Amount = g.Sum(x => x.Amount) }).OrderByDescending(x => x.Amount).ToListAsync();
        var items = await query.ApplyNikanSort(sortBy, sortDir, q => q.OrderByDescending(x => x.PaymentDate ?? x.CreatedAt)).ToPagedResultAsync(page, pageSize);
        return View(items);
    }

    public async Task<IActionResult> Files(string? category, string? q, DateTime? fromDate, DateTime? toDate, bool? isIpd, string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        if (!CanSeeCareReports) return RedirectToAction("Index", "Home");

        var query = ScopedPatientFiles()
            .Include(x => x.Patient)
            .Include(x => x.CreatedByUser)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(x => x.FileCategory == category);

        foreach (var term in SearchTextHelper.GetTerms(q))
        {
            query = query.Where(x =>
                x.Title.Contains(term) ||
                (x.Description != null && x.Description.Contains(term)) ||
                (x.Patient != null && (
                    x.Patient.FirstName.Contains(term) ||
                    x.Patient.LastName.Contains(term) ||
                    ((x.Patient.FirstName + " " + x.Patient.LastName).Contains(term)) ||
                    ((x.Patient.LastName + " " + x.Patient.FirstName).Contains(term)) ||
                    (x.Patient.Mobile != null && x.Patient.Mobile.Contains(term)) ||
                    (x.Patient.NationalCode != null && x.Patient.NationalCode.Contains(term)))));
        }

        if (fromDate.HasValue) query = query.Where(x => x.CreatedAt >= fromDate.Value.Date);
        if (toDate.HasValue) query = query.Where(x => x.CreatedAt < toDate.Value.Date.AddDays(1));
        if (isIpd.HasValue) query = query.Where(x => x.Patient != null && x.Patient.IsIPD == isIpd.Value);

        ViewBag.Category = category;
        ViewBag.Q = q;
        ViewBag.FromDate = fromDate;
        ViewBag.ToDate = toDate;
        ViewBag.IsIPD = isIpd;
        ViewBag.Categories = new SelectList(await _context.SettingOptions
            .Where(x => x.GroupKey == "DocumentTypes" && x.IsActive)
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Title)
            .Select(x => x.DisplayValue)
            .ToListAsync(), category);

        ViewBag.ByCategory = await query
            .GroupBy(x => string.IsNullOrWhiteSpace(x.FileCategory) ? "نامشخص" : x.FileCategory)
            .Select(g => new ReportCountItem { Title = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToListAsync();

        var items = await query
            .ApplyNikanSort(sortBy, sortDir, qx => qx.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id))
            .ToPagedResultAsync(page, pageSize);

        return View(items);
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

    private IQueryable<Patient> ScopedPatients()
    {
        var scopes = GetCurrentHospitalScopes();
        var query = _context.Patients.AsQueryable();
        return scopes.Any() ? query.Where(x => x.Hospitalizations.Any(h => scopes.Contains(h.HospitalName))) : query;
    }

    private IQueryable<FollowUp> ScopedFollowUps()
    {
        var scopes = GetCurrentHospitalScopes();
        var query = _context.FollowUps.AsQueryable();
        return scopes.Any() ? query.Where(x => x.Patient != null && x.Patient.Hospitalizations.Any(h => scopes.Contains(h.HospitalName))) : query;
    }

    private IQueryable<PatientServiceRecord> ScopedPatientServiceRecords()
    {
        var scopes = GetCurrentHospitalScopes();
        var query = _context.PatientServiceRecords.AsQueryable();
        return scopes.Any() ? query.Where(x => x.Patient != null && x.Patient.Hospitalizations.Any(h => scopes.Contains(h.HospitalName))) : query;
    }

    private IQueryable<PatientReferral> ScopedPatientReferrals()
    {
        var scopes = GetCurrentHospitalScopes();
        var query = _context.PatientReferrals.AsQueryable();
        return scopes.Any() ? query.Where(x => x.Patient != null && x.Patient.Hospitalizations.Any(h => scopes.Contains(h.HospitalName))) : query;
    }

    private IQueryable<HomeCarePlan> ScopedHomeCarePlans()
    {
        var scopes = GetCurrentHospitalScopes();
        var query = _context.HomeCarePlans.AsQueryable();
        return scopes.Any() ? query.Where(x => x.Patient != null && x.Patient.Hospitalizations.Any(h => scopes.Contains(h.HospitalName))) : query;
    }

    private IQueryable<ReferrerPayment> ScopedReferrerPayments()
    {
        var scopes = GetCurrentHospitalScopes();
        var query = _context.ReferrerPayments.AsQueryable();
        return scopes.Any() ? query.Where(x => (x.PatientHospitalization != null && scopes.Contains(x.PatientHospitalization.HospitalName)) || (x.Patient != null && x.Patient.Hospitalizations.Any(h => scopes.Contains(h.HospitalName)))) : query;
    }

    private IQueryable<PatientFile> ScopedPatientFiles()
    {
        var scopes = GetCurrentHospitalScopes();
        var query = _context.PatientFiles.AsQueryable();
        return scopes.Any() ? query.Where(x => x.Patient != null && x.Patient.Hospitalizations.Any(h => scopes.Contains(h.HospitalName))) : query;
    }

    private async Task FillCommonLists(string? entrySource, string? status)
    {
        ViewBag.EntrySources = new SelectList(await _context.SettingOptions.Where(x => x.GroupKey == "EntrySources" && x.IsActive).OrderBy(x => x.SortOrder).Select(x => x.Value).ToListAsync(), entrySource);
        ViewBag.PatientStatuses = new SelectList(new[] { "فعال", "بسته شده", "جدید", "در حال راهبری", "نیازمند اقدام فوری", "در انتظار نتیجه", "در حال هوم‌کر", "ترخیص‌شده" }, status);
    }
}
