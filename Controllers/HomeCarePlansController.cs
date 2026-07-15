using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

public class HomeCarePlansController : Controller
{
    private readonly AppDbContext _context;
    public HomeCarePlansController(AppDbContext context) => _context = context;

    public async Task<IActionResult> Index(string? filter, int? patientId, string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        var currentUserId = GetCurrentUserId();
        var currentRole = User.FindFirstValue(ClaimTypes.Role);
        var isAdmin = User.IsInRole(AppRole.Admin) || User.IsInRole(AppRole.TreatmentManager);
        var isHomeCareCompany = currentRole == AppRole.HomeCareCompany;
        var isHomeCareNurse = currentRole == AppRole.HomeCareNurse;
        var companyScopes = GetCurrentHomeCareCompanyScopes();
        var hasCompanyScope = companyScopes.Any();
        var query = ScopedHomeCarePlans()
            .Include(x => x.Patient)
            .Include(x => x.ResponsibleUser)
            .Include(x => x.PatientReferral)
            .AsQueryable();

        if (patientId.HasValue)
        {
            query = query.Where(x => x.PatientId == patientId.Value);
            ViewBag.Patient = await _context.Patients.FindAsync(patientId.Value);
        }

        switch (filter)
        {
            case "mine":
                if (isHomeCareCompany && hasCompanyScope) query = query;
                else query = query.Where(x => x.ResponsibleUserId == currentUserId);
                ViewBag.FilterTitle = isHomeCareCompany && hasCompanyScope ? "هوم‌کرهای شرکت" : "هوم‌کرهای من";
                break;
            case "active":
                query = ActiveHomeCareQuery(query);
                if (!isAdmin && !(isHomeCareCompany && hasCompanyScope)) query = query.Where(x => x.ResponsibleUserId == currentUserId || x.ResponsibleUserId == null);
                ViewBag.FilterTitle = "هوم‌کرهای فعال";
                break;
            case "today":
                query = ActiveHomeCareQuery(query).Where(x => x.StartDate.Date <= DateTime.Today);
                if (!isAdmin && !(isHomeCareCompany && hasCompanyScope)) query = query.Where(x => x.ResponsibleUserId == currentUserId || x.ResponsibleUserId == null);
                ViewBag.FilterTitle = "هوم‌کرهای امروز";
                break;
            case "unassigned":
                query = ActiveHomeCareQuery(query).Where(x => x.ResponsibleUserId == null);
                ViewBag.FilterTitle = "نیازمند تخصیص پرستار";
                break;
            case "all":
                if (!isAdmin && !(isHomeCareCompany && hasCompanyScope)) query = query.Where(x => x.ResponsibleUserId == currentUserId);
                ViewBag.FilterTitle = isAdmin ? "همه هوم‌کرها" : (isHomeCareCompany && hasCompanyScope ? "هوم‌کرهای شرکت" : "هوم‌کرهای من");
                break;
            default:
                if (isHomeCareNurse) query = query.Where(x => x.ResponsibleUserId == currentUserId);
                else if (!isAdmin && !(isHomeCareCompany && hasCompanyScope)) query = query.Where(x => x.ResponsibleUserId == currentUserId || x.ResponsibleUserId == null);
                ViewBag.FilterTitle = isAdmin ? "همه هوم‌کرها" : (isHomeCareCompany && hasCompanyScope ? "هوم‌کرهای شرکت" : "هوم‌کرهای من");
                break;
        }

        ViewBag.Filter = filter;
        var model = await query
            .ApplyNikanSort(sortBy, sortDir, q => q.OrderBy(x => x.EndDate != null || x.Status == "پایان یافته" || x.Status == "تکمیل شده" || x.Status == "لغو شده").ThenBy(x => x.StartDate).ThenByDescending(x => x.Id))
            .ToPagedResultAsync(page, pageSize);
        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        var model = await ScopedHomeCarePlans()
            .Include(x => x.Patient)
            .Include(x => x.ResponsibleUser)
            .Include(x => x.CreatedByUser)
            .Include(x => x.PatientReferral)
            .Include(x => x.Visits).ThenInclude(x => x.CreatedByUser)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();
        return View(model);
    }

    public async Task<IActionResult> Create(int? patientId, int? referralId)
    {
        await FillLists(patientId);
        if (patientId.HasValue && patientId.Value > 0)
        {
            var patient = await ScopedPatients().FirstOrDefaultAsync(x => x.Id == patientId.Value);
            ViewBag.PatientHomeAddress = patient?.Address;
            ViewBag.PatientHomeLocationUrl = patient?.HomeLocationUrl;
        }
        return View(new HomeCarePlan
        {
            PatientId = patientId ?? 0,
            PatientReferralId = referralId,
            ResponsibleUserId = null,
            StartDate = DateTime.Now,
            Status = "فعال",
            Priority = "عادی",
            HomeCareType = "مراقبت در منزل",
            NurseName = string.Empty
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HomeCarePlan model, string? patientHomeAddress, string? patientHomeLocationUrl)
    {
        // RC29.2: nurse operational fields are intentionally removed from the simplified Home Care form.
        // Keep a safe internal value so legacy required validation does not block saving.
        model.HomeCareType = string.IsNullOrWhiteSpace(model.HomeCareType) ? "مراقبت در منزل" : model.HomeCareType;
        model.NurseName = string.IsNullOrWhiteSpace(model.NurseName) ? "ثبت توسط شرکت هوم‌کر" : model.NurseName.Trim();
        model.NursePhone = string.IsNullOrWhiteSpace(model.NursePhone) ? null : model.NursePhone.Trim();
        ModelState.Remove(nameof(HomeCarePlan.HomeCareType));
        ModelState.Remove(nameof(HomeCarePlan.NurseName));
        ModelState.Remove(nameof(HomeCarePlan.NursePhone));

        if (!ModelState.IsValid)
        {
            await FillLists(model.PatientId);
            return View(model);
        }

        var currentUserId = GetCurrentUserId();
        model.CreatedAt = DateTime.Now;
        model.CreatedByUserId = currentUserId;
        await ApplyAutomaticNurseAssignment(model);
        NormalizeHomeCareStatus(model);

        _context.HomeCarePlans.Add(model);

        await UpdatePatientHomeInfo(model.PatientId, patientHomeAddress, patientHomeLocationUrl);

        // اگر برنامه هوم‌کر از مسیر درمان ساخته شد، وضعیت مسیر را هم به‌روز کن.
        if (model.PatientReferralId.HasValue)
        {
            var referral = await _context.PatientReferrals.FindAsync(model.PatientReferralId.Value);
            if (referral != null && referral.Status != "انجام شد" && referral.Status != "لغو شد")
                referral.Status = "در حال انجام";
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "هوم‌کر با موفقیت ثبت شد.";
        return RedirectToAction(nameof(Index), new { filter = "active" });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await ScopedHomeCarePlans().FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();
        await FillLists(model.PatientId);
        var patient = await ScopedPatients().FirstOrDefaultAsync(x => x.Id == model.PatientId);
        ViewBag.PatientHomeAddress = patient?.Address;
        ViewBag.PatientHomeLocationUrl = patient?.HomeLocationUrl;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, HomeCarePlan model, string? patientHomeAddress, string? patientHomeLocationUrl)
    {
        if (id != model.Id) return NotFound();
        model.HomeCareType = string.IsNullOrWhiteSpace(model.HomeCareType) ? "مراقبت در منزل" : model.HomeCareType;
        model.NurseName = string.IsNullOrWhiteSpace(model.NurseName) ? "ثبت توسط شرکت هوم‌کر" : model.NurseName.Trim();
        model.NursePhone = string.IsNullOrWhiteSpace(model.NursePhone) ? null : model.NursePhone.Trim();
        ModelState.Remove(nameof(HomeCarePlan.HomeCareType));
        ModelState.Remove(nameof(HomeCarePlan.NurseName));
        ModelState.Remove(nameof(HomeCarePlan.NursePhone));
        if (!ModelState.IsValid)
        {
            await FillLists(model.PatientId);
            return View(model);
        }

        var original = await ScopedHomeCarePlans().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (original == null) return NotFound();
        model.CreatedAt = original.CreatedAt;
        model.CreatedByUserId = original.CreatedByUserId;
        model.HomeCareType = string.IsNullOrWhiteSpace(model.HomeCareType) ? original.HomeCareType : model.HomeCareType;
        model.NurseName ??= original.NurseName ?? string.Empty;
        model.NursePhone = string.IsNullOrWhiteSpace(model.NursePhone) ? original.NursePhone : model.NursePhone;

        await UpdatePatientHomeInfo(model.PatientId, patientHomeAddress, patientHomeLocationUrl);
        NormalizeHomeCareStatus(model);

        _context.HomeCarePlans.Update(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "برنامه هوم‌کر ویرایش شد";
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }



    public async Task<IActionResult> AssignNurse(int id)
    {
        if (!CanManageNurseAssignments()) return Forbid();
        var plan = await ScopedHomeCarePlans()
            .Include(x => x.Patient)
            .Include(x => x.ResponsibleUser)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (plan == null) return NotFound();

        await FillNurseAssignmentList(plan.CompanyName, plan.ResponsibleUserId);
        return View(plan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignNurse(int id, int? nurseUserId)
    {
        if (!CanManageNurseAssignments()) return Forbid();
        var plan = await ScopedHomeCarePlans().FirstOrDefaultAsync(x => x.Id == id);
        if (plan == null) return NotFound();

        if (!nurseUserId.HasValue)
        {
            plan.ResponsibleUserId = null;
            plan.NurseName = "در انتظار تخصیص پرستار";
            plan.NursePhone = null;
            await _context.SaveChangesAsync();
            TempData["Success"] = "تخصیص پرستار برداشته شد؛ پرونده در فهرست نیازمند تخصیص قرار گرفت.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var nurse = await _context.AppUsers.FirstOrDefaultAsync(x =>
            x.Id == nurseUserId.Value &&
            x.IsActive &&
            x.Role == AppRole.HomeCareNurse &&
            x.HomeCareCompanyName == plan.CompanyName);
        if (nurse == null)
        {
            ModelState.AddModelError(nameof(nurseUserId), "پرستار انتخاب‌شده فعال نیست یا متعلق به این شرکت نیست.");
            await FillNurseAssignmentList(plan.CompanyName, nurseUserId);
            return View(plan);
        }

        plan.ResponsibleUserId = nurse.Id;
        plan.NurseName = nurse.FullName;
        plan.NursePhone = nurse.Mobile;
        await _context.SaveChangesAsync();
        TempData["Success"] = $"پرستار {nurse.FullName} به بیمار تخصیص داده شد.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var model = await ScopedHomeCarePlans()
            .Include(x => x.Patient)
            .Include(x => x.Visits)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var model = await ScopedHomeCarePlans()
            .Include(x => x.Visits)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();

        if (model.Visits.Any())
            _context.HomeCareVisits.RemoveRange(model.Visits);
        _context.HomeCarePlans.Remove(model);
        await _context.SaveChangesAsync();

        TempData["Success"] = "هوم‌کر و گزارش‌های آن حذف شد.";
        return RedirectToAction(nameof(Index), new { filter = "active" });
    }

    public async Task<IActionResult> Result(int id)
    {
        var model = await ScopedHomeCarePlans()
            .Include(x => x.Patient)
            .Include(x => x.ResponsibleUser)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Result(int id, string status, string? result, DateTime? endDate)
    {
        var model = await ScopedHomeCarePlans().FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();
        model.Status = string.IsNullOrWhiteSpace(status) ? model.Status : status;
        model.Result = result;
        model.EndDate = endDate;
        NormalizeHomeCareStatus(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "نتیجه هوم‌کر ثبت شد";
        return RedirectToAction(nameof(Details), new { id });
    }

    private static bool HasClosedStatus(string? status)
        => status == "پایان یافته" || status == "تکمیل شده" || status == "لغو شده";

    private static bool ShouldCloseByEndDate(DateTime? endDate)
        => endDate.HasValue;

    private static void NormalizeHomeCareStatus(HomeCarePlan plan)
    {
        if (plan == null) return;
        if (ShouldCloseByEndDate(plan.EndDate) && plan.Status != "لغو شده")
            plan.Status = "پایان یافته";
    }

    private static IQueryable<HomeCarePlan> ActiveHomeCareQuery(IQueryable<HomeCarePlan> query)
        => query.Where(x => x.EndDate == null && x.Status != "پایان یافته" && x.Status != "تکمیل شده" && x.Status != "لغو شده");

    private bool CanManageNurseAssignments()
        => User.IsInRole(AppRole.Admin) || User.IsInRole(AppRole.TreatmentManager) || User.IsInRole(AppRole.HomeCareCompany);

    private async Task FillNurseAssignmentList(string companyName, int? selectedId)
    {
        var nurses = await _context.AppUsers
            .Where(x => x.IsActive && x.Role == AppRole.HomeCareNurse && x.HomeCareCompanyName == companyName)
            .OrderBy(x => x.FullName)
            .ToListAsync();
        ViewBag.Nurses = new SelectList(nurses, "Id", "FullNameWithNationalCode", selectedId);
    }

    private async Task ApplyAutomaticNurseAssignment(HomeCarePlan plan)
    {
        if (string.IsNullOrWhiteSpace(plan.CompanyName)) return;

        var activeNurses = await _context.AppUsers
            .Where(x => x.IsActive && x.Role == AppRole.HomeCareNurse && x.HomeCareCompanyName == plan.CompanyName)
            .OrderBy(x => x.Id)
            .ToListAsync();

        AppUser? selectedNurse = null;

        // Rule 1: use the same active nurse previously assigned to this patient in this company.
        var previousNurseId = await _context.HomeCarePlans
            .Where(x => x.PatientId == plan.PatientId && x.CompanyName == plan.CompanyName && x.ResponsibleUserId != null)
            .OrderByDescending(x => x.StartDate)
            .ThenByDescending(x => x.Id)
            .Select(x => x.ResponsibleUserId)
            .FirstOrDefaultAsync();
        if (previousNurseId.HasValue)
            selectedNurse = activeNurses.FirstOrDefault(x => x.Id == previousNurseId.Value);

        // Rule 2: if the company has only one active nurse, assign automatically.
        if (selectedNurse == null && activeNurses.Count == 1)
            selectedNurse = activeNurses[0];

        if (selectedNurse != null)
        {
            plan.ResponsibleUserId = selectedNurse.Id;
            plan.NurseName = selectedNurse.FullName;
            plan.NursePhone = selectedNurse.Mobile;
            return;
        }

        // Rule 3: exceptional cases remain unassigned for company admin review.
        plan.ResponsibleUserId = null;
        plan.NurseName = "در انتظار تخصیص پرستار";
        plan.NursePhone = null;
    }

    private async Task FillLists(int? patientId = null)
    {
        ViewBag.Patients = new SelectList(await ScopedPatients().OrderByDescending(x => x.CreatedAt).ThenBy(x => x.LastName).ToListAsync(), "Id", "FullNameWithNationalCode");
        ViewBag.Users = new SelectList(await _context.AppUsers
            .Where(x => x.IsActive && (x.Role == AppRole.HomeCareNurse || x.Role == AppRole.CareCoordinator || x.Role == AppRole.TreatmentManager || x.Role == AppRole.Admin))
            .OrderBy(x => x.Role == AppRole.HomeCareNurse ? 0 : 1)
            .ThenBy(x => x.FullName)
            .ToListAsync(), "Id", "FullNameWithNationalCode");
        var referralQuery = ScopedPatientReferrals().Include(x => x.Patient).AsQueryable();
        if (patientId.HasValue && patientId.Value > 0) referralQuery = referralQuery.Where(x => x.PatientId == patientId.Value);
        var referrals = await referralQuery.OrderByDescending(x => x.CreatedAt).Take(300).ToListAsync();
        ViewBag.Referrals = new SelectList(referrals.Select(x => new { x.Id, Title = $"{x.Patient?.FullName} - {x.DisplayTitle} ({x.Status})" }), "Id", "Title");
        ViewBag.HomeCareTypes = new SelectList(await GetOptions("HomeCareTypes", "هوم‌کر", "مراقبت در منزل", "ICU در منزل", "پرستاری در منزل", "ویزیت پزشک در منزل", "فیزیوتراپی در منزل", "نمونه‌گیری در منزل", "مراقبت بعد از ترخیص", "پانسمان در منزل", "سایر"));
        // شرکت‌های هوم‌کر از مقادیر پایه خوانده می‌شوند (GroupKey = HomeCareCompanies).
        // مقادیر پیش‌فرض فقط توسط Program.cs داخل SettingOptions درج می‌شوند و دیگر لیست ثابت جداگانه نداریم.
        ViewBag.Companies = new SelectList(await GetOptions("HomeCareCompanies", "نیکان سلامت", "شرکت همکار", "سایر"));
        ViewBag.Frequencies = new SelectList(await GetOptions("HomeCareFrequencies", "روزانه", "یک روز در میان", "دو بار در هفته", "سه بار در هفته", "هفتگی", "طبق نیاز", "سایر"));
        ViewBag.Statuses = new SelectList(await GetOptions("HomeCareStatuses", "فعال", "پایان یافته", "در انتظار شروع", "در حال انجام", "نیازمند بررسی پزشک", "تکمیل شده", "لغو شده", "ارجاع به بستری"));
        ViewBag.Priorities = new SelectList(await GetOptions("Priorities", "عادی", "مهم", "فوری"));
    }



    private async Task UpdatePatientHomeInfo(int patientId, string? address, string? locationUrl)
    {
        if (patientId <= 0) return;
        var patient = await ScopedPatients().FirstOrDefaultAsync(x => x.Id == patientId);
        if (patient == null) return;

        if (!string.IsNullOrWhiteSpace(address))
            patient.Address = address.Trim();
        if (!string.IsNullOrWhiteSpace(locationUrl))
            patient.HomeLocationUrl = locationUrl.Trim();
    }

    private List<string> GetCurrentHospitalScopes()
    {
        var value = User.FindFirstValue("HospitalScope");
        if (string.IsNullOrWhiteSpace(value)) return new List<string>();
        var raw = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct().ToList();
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
        var companyScopes = GetCurrentHomeCareCompanyScopes();
        var query = _context.Patients.AsQueryable();
        if (companyScopes.Any())
            query = query.Where(x => x.HomeCarePlans.Any(h => companyScopes.Contains(h.CompanyName)));
        return scopes.Any() ? query.Where(x => x.Hospitalizations.Any(h => scopes.Contains(h.HospitalName))) : query;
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

        if (companyScopes.Any())
            query = query.Where(x => companyScopes.Contains(x.CompanyName));
        else if (User.IsInRole(AppRole.HomeCareNurse))
        {
            var currentUserId = GetCurrentUserId();
            query = query.Where(x => x.ResponsibleUserId == currentUserId);
        }

        if (scopes.Any())
            query = query.Where(x => x.Patient != null && x.Patient.Hospitalizations.Any(h => scopes.Contains(h.HospitalName)));

        return query;
    }

    private IQueryable<PatientReferral> ScopedPatientReferrals()
    {
        var scopes = GetCurrentHospitalScopes();
        var query = _context.PatientReferrals.AsQueryable();
        return scopes.Any() ? query.Where(x => x.Patient != null && x.Patient.Hospitalizations.Any(h => scopes.Contains(h.HospitalName))) : query;
    }

    private async Task<List<string>> GetOptions(string groupKey, params string[] fallback)
    {
        var items = await _context.SettingOptions
            .Where(x => x.GroupKey == groupKey && x.IsActive)
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Title)
            .Select(x => string.IsNullOrWhiteSpace(x.Value) ? x.Title : x.Value)
            .ToListAsync();
        return items.Any() ? items : fallback.ToList();
    }

    private int? GetCurrentUserId()
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userIdText, out var userId) ? userId : null;
    }
}
