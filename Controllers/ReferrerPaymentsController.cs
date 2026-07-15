using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Helpers;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

public class ReferrerPaymentsController : Controller
{
    private readonly AppDbContext _context;
    public ReferrerPaymentsController(AppDbContext context) => _context = context;

    public async Task<IActionResult> Index(string? status, string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        var query = _context.ReferrerPayments.Include(x => x.Referrer).Include(x => x.Patient).Include(x => x.PatientHospitalization).Include(x => x.CreatedByUser).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        ViewBag.Status = status;
        return View(await query.ApplyNikanSort(sortBy, sortDir, q => q.OrderBy(x => x.Status == "پرداخت شده").ThenByDescending(x => x.PaymentDate ?? x.CreatedAt)).ToPagedResultAsync(page, pageSize));
    }

    public async Task<IActionResult> Create(int? patientId, int? referrerId, int? hospitalizationId)
    {
        var hospitalization = hospitalizationId.HasValue
            ? await _context.PatientHospitalizations.Include(x => x.Patient).FirstOrDefaultAsync(x => x.Id == hospitalizationId.Value)
            : null;
        var effectivePatientId = patientId ?? hospitalization?.PatientId;
        var patient = effectivePatientId.HasValue ? await _context.Patients.FindAsync(effectivePatientId.Value) : null;
        var effectiveReferrerId = referrerId ?? hospitalization?.ReferrerId ?? patient?.ReferrerId ?? 0;
        await FillLists(effectivePatientId, effectiveReferrerId, hospitalizationId);
        return View(new ReferrerPayment { PatientId = effectivePatientId ?? 0, ReferrerId = effectiveReferrerId, PatientHospitalizationId = hospitalizationId, Status = "در انتظار پرداخت", PaymentReason = hospitalizationId.HasValue ? "بستری" : "ارجاع بیمار", PaymentDate = DateTime.Now });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReferrerPayment model)
    {
        await NormalizeHospitalizationLinkAsync(model);
        if (!ModelState.IsValid)
        {
            await FillLists(model.PatientId, model.ReferrerId, model.PatientHospitalizationId);
            return View(model);
        }
        model.CreatedAt = DateTime.Now;
        model.CreatedByUserId = GetCurrentUserId();
        _context.ReferrerPayments.Add(model);
        _context.ActivityLogs.Add(new ActivityLog { PatientId = model.PatientId, AppUserId = GetCurrentUserId(), ActionType = "ثبت پرداخت معرف", Description = $"پرداخت معرف با مبلغ {model.Amount:N0} ثبت شد", EntityName = "ReferrerPayment", CreatedAt = DateTime.Now });
        await _context.SaveChangesAsync();
        TempData["Success"] = "پرداخت معرف ثبت شد";
        return RedirectToAction("Details", "Patients", new { id = model.PatientId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await _context.ReferrerPayments.FindAsync(id);
        if (model == null) return NotFound();
        await FillLists(model.PatientId, model.ReferrerId, model.PatientHospitalizationId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ReferrerPayment model)
    {
        if (id != model.Id) return NotFound();
        await NormalizeHospitalizationLinkAsync(model);
        if (!ModelState.IsValid)
        {
            await FillLists(model.PatientId, model.ReferrerId, model.PatientHospitalizationId);
            return View(model);
        }
        _context.ReferrerPayments.Update(model);
        _context.ActivityLogs.Add(new ActivityLog { PatientId = model.PatientId, AppUserId = GetCurrentUserId(), ActionType = "ویرایش پرداخت معرف", Description = $"وضعیت پرداخت معرف: {model.Status}", EntityName = "ReferrerPayment", EntityId = id, CreatedAt = DateTime.Now });
        await _context.SaveChangesAsync();
        TempData["Success"] = "پرداخت معرف ویرایش شد";
        return RedirectToAction("Details", "Patients", new { id = model.PatientId });
    }

    private async Task NormalizeHospitalizationLinkAsync(ReferrerPayment model)
    {
        if (!model.PatientHospitalizationId.HasValue) return;

        var hospitalization = await _context.PatientHospitalizations
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == model.PatientHospitalizationId.Value);

        if (hospitalization == null)
        {
            model.PatientHospitalizationId = null;
            return;
        }

        if (model.PatientId <= 0)
            model.PatientId = hospitalization.PatientId;

        if (model.ReferrerId <= 0 && hospitalization.ReferrerId.HasValue)
            model.ReferrerId = hospitalization.ReferrerId.Value;
    }

    private async Task FillLists(int? patientId = null, int? referrerId = null, int? hospitalizationId = null)
    {
        ViewBag.Patients = new SelectList(await _context.Patients.OrderByDescending(x => x.CreatedAt).ToListAsync(), "Id", "FullNameWithNationalCode", patientId);
        ViewBag.Referrers = new SelectList(await _context.Referrers.Where(x => x.IsActive).OrderBy(x => x.FullName).ToListAsync(), "Id", "FullNameWithNationalCode", referrerId);
        var hospitalizationQuery = _context.PatientHospitalizations.Include(x => x.Patient).AsQueryable();
        if (patientId.HasValue && patientId.Value > 0)
            hospitalizationQuery = hospitalizationQuery.Where(x => x.PatientId == patientId.Value);
        var hospitalizationItems = await hospitalizationQuery
            .OrderByDescending(x => x.AdmissionDate ?? x.CreatedAt)
            .Take(1000)
            .ToListAsync();
        ViewBag.Hospitalizations = new SelectList(hospitalizationItems.Select(x => new
        {
            x.Id,
            Title = $"{(x.Patient != null ? x.Patient.FullName + " - " : string.Empty)}{x.HospitalName} | {(string.IsNullOrWhiteSpace(x.WardName) ? "بخش ثبت نشده" : x.WardName)} | {(x.AdmissionDate ?? x.CreatedAt).ToPersianDate()}"
        }).ToList(), "Id", "Title", hospitalizationId);
        ViewBag.Reasons = new SelectList(await GetOptions("PaymentReasons", "ارجاع بیمار", "عمل جراحی", "هوم‌کر", "بستری", "نمونه‌برداری", "خدمات درمانی", "سایر"));
        ViewBag.Statuses = new SelectList(await GetOptions("PaymentStatuses", "در انتظار پرداخت", "پرداخت شده", "لغو شده", "نیازمند بررسی"));
        ViewBag.Banks = new SelectList(await GetOptions("Banks", "بانک ملی", "بانک ملت", "بانک صادرات", "بانک تجارت", "بانک سامان", "بانک پاسارگاد", "سایر"));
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
