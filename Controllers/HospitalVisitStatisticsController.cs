using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;
using NikanCRM.ViewModels;

namespace NikanCRM.Controllers;

[Authorize(Roles = AppRole.Admin + "," + AppRole.TreatmentManager + "," + AppRole.HospitalPhysicianAssistant)]
public class HospitalVisitStatisticsController : Controller
{
    private readonly AppDbContext _context;
    public HospitalVisitStatisticsController(AppDbContext context) => _context = context;

    public async Task<IActionResult> Index(int? hospitalId, DateTime? from, DateTime? to, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        var allowed = (await AllowedHospitalsAsync())
            .Where(x => x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Title)
            .ToList();
        var ids = allowed.Select(x => x.Id).ToList();
        var today = DateTime.Today;
        var yesterday = today.AddDays(-1);
        var trendStart = today.AddDays(-6);

        var q = _context.HospitalDailyVisitStatistics.AsNoTracking()
            .Include(x => x.HospitalOption)
            .Include(x => x.Doctor)
            .Include(x => x.CreatedByUser)
            .Where(x => !x.IsDeleted && ids.Contains(x.HospitalOptionId));

        // تاریخچه به صورت پیش‌فرض فقط ۳۰ روز اخیر را نشان می‌دهد.
        // در صورت انتخاب بازه توسط کاربر، همان بازه ملاک خواهد بود.
        var effectiveFrom = from?.Date ?? today.AddDays(-29);
        var effectiveTo = to?.Date ?? today;
        if (effectiveFrom > effectiveTo) (effectiveFrom, effectiveTo) = (effectiveTo, effectiveFrom);

        if (hospitalId.HasValue) q = q.Where(x => x.HospitalOptionId == hospitalId.Value);
        q = q.Where(x => x.VisitDate >= effectiveFrom && x.VisitDate <= effectiveTo);

        var historyPageSize = PagingExtensions.NormalizePageSize(pageSize);
        page = Math.Max(1, page);
        var historyDatesQuery = q.Select(x => x.VisitDate.Date).Distinct();
        var historyTotalDays = await historyDatesQuery.CountAsync();
        var historyTotalPages = Math.Max(1, (int)Math.Ceiling(historyTotalDays / (double)historyPageSize));
        if (page > historyTotalPages) page = historyTotalPages;

        var historyDates = await historyDatesQuery
            .OrderByDescending(x => x)
            .Skip((page - 1) * historyPageSize)
            .Take(historyPageSize)
            .ToListAsync();

        var records = historyDates.Count == 0
            ? new List<HospitalDailyVisitStatistic>()
            : await q
                .Where(x => historyDates.Contains(x.VisitDate.Date))
                .OrderByDescending(x => x.VisitDate)
                .ThenBy(x => x.HospitalOption!.SortOrder)
                .ThenBy(x => x.HospitalOption!.Title)
                .ToListAsync();

        var todayStats = await _context.HospitalDailyVisitStatistics.AsNoTracking()
            .Include(x => x.Doctor)
            .Include(x => x.CreatedByUser)
            .Where(x => !x.IsDeleted && ids.Contains(x.HospitalOptionId) && x.VisitDate == today)
            .ToListAsync();

        var yesterdayTotal = await _context.HospitalDailyVisitStatistics.AsNoTracking()
            .Where(x => !x.IsDeleted && ids.Contains(x.HospitalOptionId) && x.VisitDate == yesterday)
            .SumAsync(x => (int?)x.TotalVisitedPatients) ?? 0;

        var todayItemTotals = await _context.HospitalDailyVisitStatisticItems.AsNoTracking()
            .Where(x => x.Statistic != null
                && !x.Statistic.IsDeleted
                && ids.Contains(x.Statistic.HospitalOptionId)
                && x.Statistic.VisitDate == today)
            .GroupBy(x => x.HospitalDepartment!.Title)
            .Select(g => new HospitalVisitDashboardDepartmentRow
            {
                DepartmentTitle = g.Key,
                TotalVisits = g.Sum(x => x.VisitedPatientCount)
            })
            .OrderByDescending(x => x.TotalVisits)
            .ThenBy(x => x.DepartmentTitle)
            .Take(10)
            .ToListAsync();

        var trendRaw = await _context.HospitalDailyVisitStatistics.AsNoTracking()
            .Where(x => !x.IsDeleted && ids.Contains(x.HospitalOptionId) && x.VisitDate >= trendStart && x.VisitDate <= today)
            .GroupBy(x => x.VisitDate)
            .Select(g => new { Date = g.Key, Total = g.Sum(x => x.TotalVisitedPatients) })
            .ToListAsync();

        var vm = new HospitalVisitDashboardViewModel
        {
            Today = today,
            Records = records,
            AllowedHospitals = allowed,
            TodayRegisteredHospitals = todayStats.Select(x => x.HospitalOptionId).Distinct().Count(),
            TodayTotalVisits = todayStats.Sum(x => x.TotalVisitedPatients),
            YesterdayTotalVisits = yesterdayTotal,
            TodayDoctorsCount = todayStats.Where(x => x.DoctorId.HasValue).Select(x => x.DoctorId).Distinct().Count(),
            TodayPrivateNursePatients = todayStats.Sum(x => x.PrivateNursePatientCount),
            TodayDepartmentsCount = await _context.HospitalDailyVisitStatisticItems.AsNoTracking()
                .Where(x => x.Statistic != null
                    && !x.Statistic.IsDeleted
                    && ids.Contains(x.Statistic.HospitalOptionId)
                    && x.Statistic.VisitDate == today
                    && x.VisitedPatientCount > 0)
                .Select(x => x.HospitalDepartmentId)
                .Distinct()
                .CountAsync(),
            TodayDepartments = todayItemTotals,
            HistoryPage = page,
            HistoryPageSize = historyPageSize,
            HistoryTotalDays = historyTotalDays,
            HistoryFrom = effectiveFrom,
            HistoryTo = effectiveTo,
            HistoryPaging = new PagedResult<DateTime>
            {
                Items = historyDates,
                Page = page,
                PageSize = historyPageSize,
                TotalItems = historyTotalDays
            },
            TodayDoctors = todayStats
                .Where(x => x.DoctorId.HasValue)
                .GroupBy(x => x.Doctor?.FullName ?? "پزشک نامشخص")
                .Select(g => new HospitalVisitDashboardDoctorRow { DoctorName = g.Key, TotalVisits = g.Sum(x => x.TotalVisitedPatients) })
                .OrderByDescending(x => x.TotalVisits)
                .ThenBy(x => x.DoctorName)
                .Take(8)
                .ToList()
        };

        vm.TodayUnregisteredHospitals = Math.Max(0, allowed.Count - vm.TodayRegisteredHospitals);
        vm.TodayHospitals = allowed
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Title)
            .Select(h =>
            {
                var stat = todayStats.FirstOrDefault(x => x.HospitalOptionId == h.Id);
                return new HospitalVisitDashboardHospitalRow
                {
                    HospitalId = h.Id,
                    HospitalTitle = h.Title,
                    IsRegistered = stat != null,
                    StatisticId = stat?.Id,
                    TotalVisits = stat?.TotalVisitedPatients ?? 0,
                    DoctorName = stat?.Doctor?.FullName ?? "-",
                    RegistrarName = stat?.CreatedByUser?.FullName ?? "-",
                    RegisteredAt = stat?.CreatedAt
                };
            })
            .ToList();

        vm.SevenDayTrend = Enumerable.Range(0, 7)
            .Select(i => trendStart.AddDays(i))
            .Select(d => new HospitalVisitDashboardTrendRow
            {
                Date = d,
                TotalVisits = trendRaw.FirstOrDefault(x => x.Date == d)?.Total ?? 0
            })
            .ToList();

        ViewBag.Hospitals = new SelectList(allowed, "Id", "Title", hospitalId);
        ViewBag.SelectedHospitalId = hospitalId;
        ViewBag.From = effectiveFrom.ToString("yyyy-MM-dd");
        ViewBag.To = effectiveTo.ToString("yyyy-MM-dd");
        return View(vm);
    }


    [HttpGet]
    public async Task<IActionResult> Departments(int hospitalId)
    {
        var allowed = await AllowedHospitalsAsync();
        if (!allowed.Any(x => x.Id == hospitalId)) return Forbid();

        var departments = await ActiveDepartmentsAsync(hospitalId);
        return Json(departments.Select(x => new
        {
            id = x.Id,
            title = x.Title
        }));
    }

    public async Task<IActionResult> Create(int? hospitalId, DateTime? date)
    {
        var allowed = await AllowedHospitalsAsync();
        if (!allowed.Any()) return Forbid();
        var selected = hospitalId.HasValue && allowed.Any(x => x.Id == hospitalId) ? hospitalId.Value : allowed.First().Id;
        var visitDate = (date ?? DateTime.Today).Date;
        var existing = await _context.HospitalDailyVisitStatistics.FirstOrDefaultAsync(x => !x.IsDeleted && x.HospitalOptionId == selected && x.VisitDate == visitDate);
        if (existing != null) return RedirectToAction(nameof(Edit), new { id = existing.Id });
        var model = new HospitalDailyVisitEditViewModel { HospitalOptionId = selected, VisitDate = visitDate };
        await FillFormAsync(model, allowed);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HospitalDailyVisitEditViewModel model)
    {
        var allowed = await AllowedHospitalsAsync();
        if (!allowed.Any(x => x.Id == model.HospitalOptionId)) return Forbid();
        model.VisitDate = model.VisitDate.Date;
        if (await _context.HospitalDailyVisitStatistics.AnyAsync(x => !x.IsDeleted && x.HospitalOptionId == model.HospitalOptionId && x.VisitDate == model.VisitDate))
            ModelState.AddModelError("", "برای این بیمارستان در این تاریخ آمار ثبت شده است؛ همان رکورد را ویرایش کنید.");
        await ValidateDepartmentsAsync(model);
        if (!ModelState.IsValid) { await FillFormAsync(model, allowed); return View(model); }
        var entity = new HospitalDailyVisitStatistic
        {
            HospitalOptionId = model.HospitalOptionId, VisitDate = model.VisitDate, DoctorId = model.DoctorId,
            Notes = model.Notes?.Trim(), TotalVisitedPatients = model.Departments.Sum(x => x.VisitedPatientCount),
            PrivateNursePatientCount = model.PrivateNursePatientCount,
            CreatedByUserId = CurrentUserId(), CreatedAt = DateTime.Now,
            Items = model.Departments.Select(x => new HospitalDailyVisitStatisticItem { HospitalDepartmentId = x.HospitalDepartmentId, VisitedPatientCount = x.VisitedPatientCount }).ToList()
        };
        _context.Add(entity); await _context.SaveChangesAsync();
        TempData["Success"] = "آمار ویزیت روزانه ثبت شد.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var entity = await _context.HospitalDailyVisitStatistics.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (entity == null) return NotFound();
        var allowed = await AllowedHospitalsAsync(); if (!allowed.Any(x => x.Id == entity.HospitalOptionId)) return Forbid();
        var model = new HospitalDailyVisitEditViewModel { Id = entity.Id, HospitalOptionId = entity.HospitalOptionId, VisitDate = entity.VisitDate, DoctorId = entity.DoctorId, Notes = entity.Notes, PrivateNursePatientCount = entity.PrivateNursePatientCount };
        var deps = await ActiveDepartmentsAsync(entity.HospitalOptionId);
        model.Departments = deps.Select(d => new HospitalDepartmentVisitInput { HospitalDepartmentId = d.Id, DepartmentTitle = d.Title, VisitedPatientCount = entity.Items.FirstOrDefault(i => i.HospitalDepartmentId == d.Id)?.VisitedPatientCount ?? 0 }).ToList();
        await FillFormAsync(model, allowed); return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, HospitalDailyVisitEditViewModel model)
    {
        if (model.Id != id) return NotFound();
        var entity = await _context.HospitalDailyVisitStatistics.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (entity == null) return NotFound();
        var allowed = await AllowedHospitalsAsync(); if (!allowed.Any(x => x.Id == entity.HospitalOptionId)) return Forbid();
        model.HospitalOptionId = entity.HospitalOptionId; model.VisitDate = entity.VisitDate;
        await ValidateDepartmentsAsync(model);
        if (!ModelState.IsValid) { await FillFormAsync(model, allowed); return View(model); }
        entity.DoctorId = model.DoctorId; entity.Notes = model.Notes?.Trim(); entity.TotalVisitedPatients = model.Departments.Sum(x => x.VisitedPatientCount); entity.PrivateNursePatientCount = model.PrivateNursePatientCount;
        entity.UpdatedByUserId = CurrentUserId(); entity.UpdatedAt = DateTime.Now;
        _context.HospitalDailyVisitStatisticItems.RemoveRange(entity.Items);
        entity.Items = model.Departments.Select(x => new HospitalDailyVisitStatisticItem { HospitalDepartmentId = x.HospitalDepartmentId, VisitedPatientCount = x.VisitedPatientCount }).ToList();
        await _context.SaveChangesAsync(); TempData["Success"] = "آمار روزانه ویرایش شد."; return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var entity = await _context.HospitalDailyVisitStatistics.AsNoTracking().Include(x => x.HospitalOption).Include(x => x.Doctor).Include(x => x.CreatedByUser)
            .Include(x => x.Items).ThenInclude(x => x.HospitalDepartment).FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (entity == null) return NotFound();
        if (!(await AllowedHospitalsAsync()).Any(x => x.Id == entity.HospitalOptionId)) return Forbid();
        return View(entity);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string deleteReason)
    {
        var entity = await _context.HospitalDailyVisitStatistics.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (entity == null) return NotFound();
        if (!(await AllowedHospitalsAsync()).Any(x => x.Id == entity.HospitalOptionId)) return Forbid();
        if (string.IsNullOrWhiteSpace(deleteReason)) { TempData["Error"] = "دلیل حذف الزامی است."; return RedirectToAction(nameof(Details), new { id }); }
        entity.IsDeleted = true; entity.DeleteReason = deleteReason.Trim(); entity.DeletedAt = DateTime.Now; entity.DeletedByUserId = CurrentUserId();
        await _context.SaveChangesAsync(); TempData["Success"] = "آمار روزانه حذف شد."; return RedirectToAction(nameof(Index));
    }

    private async Task<List<SettingOption>> AllowedHospitalsAsync()
    {
        var all = await _context.SettingOptions.Where(x => x.GroupKey == "Hospitals" && x.IsActive).OrderBy(x => x.SortOrder).ThenBy(x => x.Title).ToListAsync();
        if (User.IsInRole(AppRole.Admin) || User.IsInRole(AppRole.TreatmentManager)) return all;
        var scopes = (User.FindFirstValue("HospitalScope") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return all.Where(x => scopes.Contains(x.Title, StringComparer.OrdinalIgnoreCase) || scopes.Contains(x.Value, StringComparer.OrdinalIgnoreCase)).ToList();
    }
    private async Task FillFormAsync(HospitalDailyVisitEditViewModel model, List<SettingOption> hospitals)
    {
        ViewBag.Hospitals = new SelectList(hospitals, "Id", "Title", model.HospitalOptionId);
        ViewBag.Doctors = new SelectList(
            await _context.Doctors.Where(x => x.IsActive).OrderBy(x => x.FullName).ToListAsync(),
            "Id", "FullName", model.DoctorId);

        // RC40.1: the form must always be rebuilt from the current active departments.
        // This prevents an inactive/stale department from reappearing after validation errors.
        var currentValues = model.Departments
            .GroupBy(x => x.HospitalDepartmentId)
            .ToDictionary(x => x.Key, x => x.First().VisitedPatientCount);

        var activeDepartments = await ActiveDepartmentsAsync(model.HospitalOptionId);
        model.Departments = activeDepartments
            .Select(x => new HospitalDepartmentVisitInput
            {
                HospitalDepartmentId = x.Id,
                DepartmentTitle = x.Title,
                VisitedPatientCount = currentValues.TryGetValue(x.Id, out var count) ? count : 0
            })
            .ToList();
    }
    private async Task ValidateDepartmentsAsync(HospitalDailyVisitEditViewModel model)
    {
        var validIds = (await ActiveDepartmentsAsync(model.HospitalOptionId)).Select(x => x.Id).ToList();
        if (model.Departments.Any(x => !validIds.Contains(x.HospitalDepartmentId))) ModelState.AddModelError("", "بخش انتخاب‌شده متعلق به این بیمارستان نیست.");
    }
    private Task<List<HospitalDepartment>> ActiveDepartmentsAsync(int hospitalId) =>
        _context.HospitalDepartments
            .AsNoTracking()
            .Where(x => x.HospitalOptionId == hospitalId && x.IsActive == true && x.Title != null && x.Title != "")
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Title)
            .ThenBy(x => x.Id)
            .ToListAsync();

    private int CurrentUserId() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
}
