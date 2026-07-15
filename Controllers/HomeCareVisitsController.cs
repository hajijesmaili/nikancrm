using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

public class HomeCareVisitsController : Controller
{
    private readonly AppDbContext _context;
    public HomeCareVisitsController(AppDbContext context) => _context = context;

    public async Task<IActionResult> MyReports()
    {
        if (!User.IsInRole(AppRole.HomeCareNurse) && !User.IsInRole(AppRole.Admin) && !User.IsInRole(AppRole.TreatmentManager))
            return Forbid();

        var currentUserId = GetCurrentUserId();
        var query = ScopedHomeCareVisits()
            .Include(x => x.HomeCarePlan).ThenInclude(x => x!.Patient)
            .Include(x => x.PhysicianUser)
            .AsQueryable();

        if (User.IsInRole(AppRole.HomeCareNurse) && currentUserId.HasValue)
            query = query.Where(x => x.CreatedByUserId == currentUserId.Value);

        var reports = await query
            .OrderByDescending(x => x.VisitDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync();

        return View(reports);
    }

    public async Task<IActionResult> SelectPlan()
    {
        if (!User.IsInRole(AppRole.HomeCareNurse) && !User.IsInRole(AppRole.Admin) && !User.IsInRole(AppRole.TreatmentManager))
            return Forbid();

        var plans = await ScopedHomeCarePlans()
            .Include(x => x.Patient)
            .Where(x => x.EndDate == null && x.Status != "پایان یافته" && x.Status != "تکمیل شده" && x.Status != "لغو شده")
            .OrderBy(x => x.Patient!.FullName)
            .ToListAsync();

        return View(plans);
    }

    public async Task<IActionResult> Create(int planId)
    {
        var plan = await ScopedHomeCarePlans()
            .Include(x => x.Patient)
            .Include(x => x.Visits).ThenInclude(x => x.CreatedByUser)
            .FirstOrDefaultAsync(x => x.Id == planId);
        if (plan == null) return NotFound();

        var selectedNurseId = User.IsInRole(AppRole.HomeCareNurse)
            ? GetCurrentUserId()
            : plan.ResponsibleUserId;

        var selectedNurse = selectedNurseId.HasValue
            ? await FindValidCompanyNurseAsync(selectedNurseId.Value, plan.CompanyName, requireActive: true)
            : null;

        FillLists();
        await FillNurseListAsync(plan.CompanyName, selectedNurse?.Id);
        ViewBag.Plan = plan;
        ViewBag.PreviousVisits = plan.Visits.OrderByDescending(x => x.VisitDate).ThenByDescending(x => x.Id).ToList();

        return View(new HomeCareVisit
        {
            HomeCarePlanId = planId,
            VisitDate = DateTime.Now,
            Status = "انجام شد",
            VisitType = "مراجعه حضوری",
            VisitCompanyName = plan.CompanyName,
            NurseUserId = selectedNurse?.Id,
            VisitNurseName = selectedNurse?.FullName ?? plan.NurseName,
            NeedDoctorReview = true,
            PhysicianReviewStatus = "در انتظار بررسی پزشک"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HomeCareVisit model, string? VisitTime)
    {
        var plan = await ScopedHomeCarePlans().Include(x => x.Patient).FirstOrDefaultAsync(x => x.Id == model.HomeCarePlanId);
        if (plan == null) return NotFound();

        ApplyVisitTime(model, VisitTime);
        model.VisitCompanyName = plan.CompanyName;
        await ApplyAndValidateVisitNurseAsync(model, plan, requireActive: true);

        if (!ModelState.IsValid)
        {
            FillLists();
            await FillNurseListAsync(plan.CompanyName, model.NurseUserId);
            ViewBag.Plan = await ScopedHomeCarePlans().Include(x => x.Patient).Include(x => x.Visits).ThenInclude(x => x.CreatedByUser).FirstOrDefaultAsync(x => x.Id == model.HomeCarePlanId) ?? plan;
            ViewBag.PreviousVisits = ((HomeCarePlan)ViewBag.Plan).Visits.OrderByDescending(x => x.VisitDate).ThenByDescending(x => x.Id).ToList();
            return View(model);
        }

        model.CreatedAt = DateTime.Now;
        model.CreatedByUserId = GetCurrentUserId();
        model.ReportPriority = NormalizeReportPriority(model.ReportPriority);
        model.PhysicianReviewStatus = model.NeedDoctorReview ? "در انتظار بررسی پزشک" : "بررسی لازم ندارد";
        if (model.NeedDoctorReview && model.Status == "انجام شد") model.Status = "نیازمند بررسی پزشک";
        _context.HomeCareVisits.Add(model);
        if (plan.Status == "در انتظار شروع") plan.Status = "در حال انجام";
        await _context.SaveChangesAsync();
        TempData["Success"] = "گزارش مراجعه هوم‌کر ثبت شد";
        return RedirectToAction("Details", "HomeCarePlans", new { id = model.HomeCarePlanId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await ScopedHomeCareVisits().Include(x => x.HomeCarePlan).ThenInclude(x => x!.Patient).Include(x => x.NurseUser).Include(x => x.PhysicianUser).Include(x => x.OrderSeenByUser).FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();
        if (!CanEditNurseReport(model)) return Forbid();
        FillLists();
        await FillNurseListAsync(model.HomeCarePlan!.CompanyName, model.NurseUserId);
        ViewBag.Plan = model.HomeCarePlan;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, HomeCareVisit model, string? VisitTime)
    {
        if (id != model.Id) return NotFound();
        var original = await _context.HomeCareVisits.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (original == null) return NotFound();
        if (original.PhysicianReviewStatus == "بررسی‌شده") return Forbid();
        var plan = await ScopedHomeCarePlans().Include(x => x.Patient).FirstOrDefaultAsync(x => x.Id == model.HomeCarePlanId);
        if (plan == null) return NotFound();

        ApplyVisitTime(model, VisitTime);
        model.VisitCompanyName = plan.CompanyName;
        await ApplyAndValidateVisitNurseAsync(model, plan, requireActive: false);

        if (!ModelState.IsValid)
        {
            FillLists();
            await FillNurseListAsync(plan.CompanyName, model.NurseUserId, includeInactiveSelected: true);
            ViewBag.Plan = plan;
            return View(model);
        }
        model.CreatedAt = original.CreatedAt;
        model.CreatedByUserId = original.CreatedByUserId;
        model.ReportPriority = NormalizeReportPriority(model.ReportPriority);
        model.PhysicianUserId = original.PhysicianUserId;
        model.PhysicianOrderText = original.PhysicianOrderText;
        model.PhysicianReviewedAt = original.PhysicianReviewedAt;
        model.OrderSeenByUserId = original.OrderSeenByUserId;
        model.OrderSeenAt = original.OrderSeenAt;
        model.PhysicianReviewStatus = original.PhysicianReviewStatus == "بررسی‌شده"
            ? original.PhysicianReviewStatus
            : (model.NeedDoctorReview ? "در انتظار بررسی پزشک" : "بررسی لازم ندارد");
        if (model.NeedDoctorReview && model.Status == "انجام شد") model.Status = "نیازمند بررسی پزشک";
        _context.HomeCareVisits.Update(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "گزارش هوم‌کر ویرایش شد";
        return RedirectToAction("Details", "HomeCarePlans", new { id = model.HomeCarePlanId });
    }


    public async Task<IActionResult> Details(int id)
    {
        var model = await ScopedHomeCareVisits()
            .Include(x => x.HomeCarePlan).ThenInclude(x => x!.Patient)
            .Include(x => x.CreatedByUser)
            .Include(x => x.NurseUser)
            .Include(x => x.PhysicianUser)
            .Include(x => x.OrderSeenByUser)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();
        ViewBag.CanEditReport = CanEditNurseReport(model);
        ViewBag.CanAddPhysicianOrder = CanAddPhysicianOrder(model);
        ViewBag.CanMarkOrderSeen = CanMarkOrderSeen(model);
        ViewBag.LinkedPrescriptionRequests = await _context.PrescriptionRequests
            .Include(x => x.RequestedByUser)
            .Include(x => x.PrescribedByUser)
            .Include(x => x.Doctor)
            .Where(x => !x.IsDeleted && x.HomeCareVisitId == model.Id)
            .OrderByDescending(x => x.RequestDate)
            .ToListAsync();

        var patientId = model.HomeCarePlan?.PatientId;
        ViewBag.PatientHomeCareTimeline = patientId.HasValue
            ? await ScopedHomeCareVisits()
                .Include(x => x.HomeCarePlan).ThenInclude(x => x!.Patient)
                .Include(x => x.CreatedByUser)
                .Include(x => x.NurseUser)
                .Include(x => x.PhysicianUser)
                .Include(x => x.OrderSeenByUser)
                .Where(x => x.HomeCarePlan != null && x.HomeCarePlan.PatientId == patientId.Value)
                .OrderByDescending(x => x.VisitDate)
                .ThenByDescending(x => x.Id)
                .ToListAsync()
            : new List<HomeCareVisit>();

        return View(model);
    }

    public async Task<IActionResult> PhysicianDashboard()
    {
        if (!User.IsInRole(AppRole.Doctor) && !User.IsInRole(AppRole.Admin) && !User.IsInRole(AppRole.TreatmentManager))
            return Forbid();

        var model = await _context.HomeCareVisits
            .Include(x => x.HomeCarePlan).ThenInclude(x => x!.Patient)
            .Include(x => x.CreatedByUser)
            .Where(x => x.NeedDoctorReview && x.PhysicianReviewStatus == "در انتظار بررسی پزشک")
            .OrderByDescending(x => x.ReportPriority == "فوری")
            .ThenByDescending(x => x.ReportPriority == "مهم")
            .ThenByDescending(x => x.VisitDate)
            .ToListAsync();

        return View(model);
    }

    public async Task<IActionResult> PhysicianOrder(int id)
    {
        var model = await _context.HomeCareVisits
            .Include(x => x.HomeCarePlan).ThenInclude(x => x!.Patient)
            .Include(x => x.CreatedByUser)
            .Include(x => x.PhysicianUser)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();
        if (!CanAddPhysicianOrder(model)) return Forbid();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PhysicianOrder(int id, string? physicianOrderText)
    {
        var model = await _context.HomeCareVisits
            .Include(x => x.HomeCarePlan)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();
        if (!CanAddPhysicianOrder(model)) return Forbid();
        if (string.IsNullOrWhiteSpace(physicianOrderText))
        {
            ModelState.AddModelError(nameof(HomeCareVisit.PhysicianOrderText), "متن دستور پزشک الزامی است.");
            return View(model);
        }

        model.PhysicianOrderText = physicianOrderText.Trim();
        model.PhysicianUserId = GetCurrentUserId();
        model.PhysicianReviewedAt = DateTime.Now;
        model.PhysicianReviewStatus = "بررسی‌شده";
        model.Status = "بررسی‌شده توسط پزشک";
        await _context.SaveChangesAsync();
        TempData["Success"] = "دستور پزشک روی گزارش هوم‌کر ثبت شد.";
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkOrderAsSeen(int id)
    {
        var model = await ScopedHomeCareVisits().FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();
        if (!CanMarkOrderSeen(model)) return Forbid();
        model.OrderSeenByUserId = GetCurrentUserId();
        model.OrderSeenAt = DateTime.Now;
        await _context.SaveChangesAsync();
        TempData["Success"] = "مشاهده دستور پزشک ثبت شد.";
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }


    public async Task<IActionResult> Delete(int id)
    {
        var model = await ScopedHomeCareVisits()
            .Include(x => x.HomeCarePlan).ThenInclude(x => x!.Patient)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();
        if (model.PhysicianReviewStatus == "بررسی‌شده") return Forbid();
        return View(model);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var model = await ScopedHomeCareVisits().FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();
        if (model.PhysicianReviewStatus == "بررسی‌شده") return Forbid();
        var planId = model.HomeCarePlanId;
        _context.HomeCareVisits.Remove(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "گزارش هوم‌کر حذف شد.";
        return RedirectToAction("Details", "HomeCarePlans", new { id = planId });
    }

    private static void ApplyVisitTime(HomeCareVisit model, string? visitTime)
    {
        var time = TimeSpan.Zero;
        if (!string.IsNullOrWhiteSpace(visitTime) && TimeSpan.TryParse(visitTime, out var parsedTime))
        {
            time = parsedTime;
        }
        else if (model.VisitDate.TimeOfDay != TimeSpan.Zero)
        {
            time = model.VisitDate.TimeOfDay;
        }
        else
        {
            time = DateTime.Now.TimeOfDay;
        }

        model.VisitDate = model.VisitDate.Date.Add(new TimeSpan(time.Hours, time.Minutes, 0));
    }

    private async Task FillNurseListAsync(string companyName, int? selectedNurseId, bool includeInactiveSelected = false)
    {
        var nurses = await _context.AppUsers
            .AsNoTracking()
            .Where(x => x.Role == AppRole.HomeCareNurse
                        && x.HomeCareCompanyName == companyName
                        && (x.IsActive || (includeInactiveSelected && selectedNurseId.HasValue && x.Id == selectedNurseId.Value)))
            .OrderBy(x => x.FullName)
            .ToListAsync();

        ViewBag.HomeCareNurses = new SelectList(nurses, nameof(AppUser.Id), nameof(AppUser.FullName), selectedNurseId);
        ViewBag.HasHomeCareNurses = nurses.Any();
        ViewBag.LockNurseSelection = User.IsInRole(AppRole.HomeCareNurse);
    }

    private async Task ApplyAndValidateVisitNurseAsync(HomeCareVisit model, HomeCarePlan plan, bool requireActive)
    {
        var selectedNurseId = User.IsInRole(AppRole.HomeCareNurse)
            ? GetCurrentUserId()
            : model.NurseUserId;

        if (!selectedNurseId.HasValue)
        {
            ModelState.AddModelError(nameof(HomeCareVisit.NurseUserId), "انتخاب پرستار این مراجعه الزامی است.");
            return;
        }

        var nurse = await FindValidCompanyNurseAsync(selectedNurseId.Value, plan.CompanyName, requireActive);
        if (nurse == null)
        {
            ModelState.AddModelError(nameof(HomeCareVisit.NurseUserId), "پرستار انتخاب‌شده فعال نیست یا متعلق به شرکت هوم‌کر این پرونده نیست.");
            return;
        }

        model.NurseUserId = nurse.Id;
        model.VisitNurseName = nurse.FullName;
    }

    private Task<AppUser?> FindValidCompanyNurseAsync(int nurseUserId, string companyName, bool requireActive)
    {
        return _context.AppUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == nurseUserId
                                      && x.Role == AppRole.HomeCareNurse
                                      && x.HomeCareCompanyName == companyName
                                      && (!requireActive || x.IsActive));
    }

    private void FillLists()
    {
        ViewBag.VisitTypes = new SelectList(new[] { "مراجعه حضوری", "تماس تلفنی", "تماس تصویری", "گزارش شرکت هوم‌کر" });
        ViewBag.Statuses = new SelectList(new[] { "انجام شد", "پاسخ نداد", "نیاز به مراجعه مجدد", "نیازمند بررسی پزشک", "بررسی‌شده توسط پزشک", "لغو شد" });
        ViewBag.ReportPriorities = new SelectList(new[] { "عادی", "مهم", "فوری" });
        ViewBag.ConsciousnessLevels = new SelectList(new[] { "هوشیار", "خواب‌آلود", "گیج", "کاهش سطح هوشیاری", "سایر" });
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
        var companyScopes = GetCurrentHomeCareCompanyScopes();
        var query = _context.HomeCarePlans.AsQueryable();
        if (companyScopes.Any()) return query.Where(x => companyScopes.Contains(x.CompanyName));
        if (User.IsInRole(AppRole.HomeCareNurse))
        {
            var currentUserId = GetCurrentUserId();
            return query.Where(x => x.ResponsibleUserId == currentUserId);
        }
        return query;
    }

    private IQueryable<HomeCareVisit> ScopedHomeCareVisits()
    {
        var companyScopes = GetCurrentHomeCareCompanyScopes();
        var query = _context.HomeCareVisits.AsQueryable();
        if (companyScopes.Any()) return query.Where(x => x.HomeCarePlan != null && companyScopes.Contains(x.HomeCarePlan.CompanyName));
        if (User.IsInRole(AppRole.HomeCareNurse))
        {
            var currentUserId = GetCurrentUserId();
            return query.Where(x => x.HomeCarePlan != null && x.HomeCarePlan.ResponsibleUserId == currentUserId);
        }
        return query;
    }


    private static string NormalizeReportPriority(string? priority)
    {
        if (string.IsNullOrWhiteSpace(priority)) return "عادی";
        priority = priority.Trim();
        return priority switch
        {
            "فوری" => "فوری",
            "مهم" => "مهم",
            _ => "عادی"
        };
    }

    private bool CanEditNurseReport(HomeCareVisit model)
    {
        if (model.PhysicianReviewStatus == "بررسی‌شده") return false;

        if (User.IsInRole(AppRole.Admin) || User.IsInRole(AppRole.TreatmentManager)) return true;

        if (User.IsInRole(AppRole.HomeCareNurse))
        {
            var currentUserId = GetCurrentUserId();
            if (model.CreatedByUserId.HasValue && currentUserId.HasValue && model.CreatedByUserId == currentUserId) return true;
        }

        if (User.IsInRole(AppRole.HomeCareCompany))
        {
            var companyScopes = GetCurrentHomeCareCompanyScopes();
            var companyName = model.HomeCarePlan?.CompanyName ?? model.VisitCompanyName;
            if (companyScopes.Any() && !string.IsNullOrWhiteSpace(companyName) && companyScopes.Contains(companyName)) return true;
        }

        return false;
    }

    private bool CanAddPhysicianOrder(HomeCareVisit model)
    {
        if (!User.IsInRole(AppRole.Doctor) && !User.IsInRole(AppRole.Admin) && !User.IsInRole(AppRole.TreatmentManager)) return false;
        if (!model.NeedDoctorReview) return false;
        return model.PhysicianReviewStatus != "بررسی‌شده";
    }

    private bool CanMarkOrderSeen(HomeCareVisit model)
    {
        if (string.IsNullOrWhiteSpace(model.PhysicianOrderText)) return false;
        if (model.PhysicianReviewStatus != "بررسی‌شده") return false;
        if (model.OrderSeenAt.HasValue) return false;

        return User.IsInRole(AppRole.HomeCareCompany) || User.IsInRole(AppRole.Admin) || User.IsInRole(AppRole.TreatmentManager);
    }

    private int? GetCurrentUserId()
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userIdText, out var userId) ? userId : null;
    }
}
