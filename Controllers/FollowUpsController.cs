using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Helpers;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

public class FollowUpsController : Controller
{
    private readonly AppDbContext _context;
    public FollowUpsController(AppDbContext context) => _context = context;

    private static readonly string[] ClosedFollowUpStatuses = { "انجام شد", "لغو شد", "پاسخ نداد", "پاسخ نداد - مختومه" };
    private static readonly string[] NoAnswerRetryStatuses = { "پاسخ نداد - نیاز به تماس مجدد", "نیاز به تماس مجدد" };


    public async Task<IActionResult> Index(string? filter, int? referralId, string? q, string? statusFilter, string? dateRange, DateTime? fromDate, DateTime? toDate,
        string? resultDateRange, DateTime? resultFromDate, DateTime? resultToDate,
        string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        var currentUserId = GetCurrentUserId();
        var currentRole = User.FindFirstValue(ClaimTypes.Role);
        var isAdmin = User.IsInRole(AppRole.Admin) || User.IsInRole(AppRole.TreatmentManager);
        var isFollowUpExpert = currentRole == AppRole.FollowUpExpert;

        var scopedQuery = _context.FollowUps
            .Include(x => x.Patient)
            .Include(x => x.AssignedToUser)
            .Include(x => x.CreatedByUser)
            .Include(x => x.ResultByUser)
            .Include(x => x.PatientReferral)
            .AsQueryable();

        var hospitalScopes = GetCurrentHospitalScopes();
        if (hospitalScopes.Any())
            scopedQuery = scopedQuery.Where(x => x.Patient != null && x.Patient.Hospitalizations.Any(h => hospitalScopes.Contains(h.HospitalName)));

        if (referralId.HasValue)
        {
            scopedQuery = scopedQuery.Where(x => x.PatientReferralId == referralId.Value);
            ViewBag.Referral = await _context.PatientReferrals.Include(x => x.Patient).FirstOrDefaultAsync(x => x.Id == referralId.Value);
        }

        if (isFollowUpExpert)
        {
            scopedQuery = scopedQuery.Where(x => x.AssignedToUserId == currentUserId);
        }
        else if (!isAdmin)
        {
            scopedQuery = scopedQuery.Where(x => x.AssignedToUserId == currentUserId || x.AssignedToUserId == null);
        }

        var closedStatuses = await GetClosedFollowUpStatusesAsync();
        var overdueStatuses = await GetOverdueFollowUpStatusesAsync();

        ViewBag.MyTodayCount = await scopedQuery.CountAsync(x => x.FollowUpDate.Date == DateTime.Today && x.AssignedToUserId == currentUserId);
        ViewBag.MineCount = await scopedQuery.CountAsync(x => x.AssignedToUserId == currentUserId);
        ViewBag.OverdueCount = await scopedQuery.CountAsync(x => x.FollowUpDate.Date < DateTime.Today && overdueStatuses.Contains(x.Status));
        ViewBag.DoneCount = await scopedQuery.CountAsync(x => x.Status == "انجام شد");
        ViewBag.PendingCount = await scopedQuery.CountAsync(x => !closedStatuses.Contains(x.Status));
        ViewBag.AllCount = await scopedQuery.CountAsync();

        var query = scopedQuery;

        switch (filter)
        {
            case "mytoday":
                query = query.Where(x => x.FollowUpDate.Date == DateTime.Today && x.AssignedToUserId == currentUserId);
                ViewBag.FilterTitle = "فالواپ‌های امروز من";
                break;

            case "mine":
                query = query.Where(x => x.AssignedToUserId == currentUserId);
                ViewBag.FilterTitle = "فالواپ‌های من";
                break;

            case "overdue":
                query = query.Where(x => x.FollowUpDate.Date < DateTime.Today && overdueStatuses.Contains(x.Status));
                ViewBag.FilterTitle = "فالواپ‌های عقب‌افتاده";
                break;

            case "all":
                ViewBag.FilterTitle = isAdmin ? "همه فالواپ‌ها" : "همه فالواپ‌های من";
                break;

            default:
                ViewBag.FilterTitle = isAdmin ? "همه فالواپ‌ها" : "همه فالواپ‌های من";
                break;
        }

        foreach (var term in SearchTextHelper.GetTerms(q))
        {
            query = query.Where(x =>
                (x.Patient != null && (
                    x.Patient.FirstName.Contains(term) ||
                    x.Patient.LastName.Contains(term) ||
                    ((x.Patient.FirstName + " " + x.Patient.LastName).Contains(term)) ||
                    ((x.Patient.LastName + " " + x.Patient.FirstName).Contains(term)) ||
                    (x.Patient.Mobile != null && x.Patient.Mobile.Contains(term)) ||
                    (x.Patient.NationalCode != null && x.Patient.NationalCode.Contains(term))
                )) ||
                x.Subject.Contains(term) ||
                (x.Result != null && x.Result.Contains(term)) ||
                (x.PatientReferral != null && x.PatientReferral.ReferralType.Contains(term))
            );
        }

        if (!string.IsNullOrWhiteSpace(statusFilter))
        {
            var sf = statusFilter.Trim();
            if (sf == "pending")
                query = query.Where(x => !closedStatuses.Contains(x.Status));
            else if (sf == "overdue")
                query = query.Where(x => x.FollowUpDate.Date < DateTime.Today && overdueStatuses.Contains(x.Status));
            else
                query = query.Where(x => x.Status == sf);
        }

        if (!string.IsNullOrWhiteSpace(dateRange))
        {
            var today = DateTime.Today;
            switch (dateRange)
            {
                case "today":
                    fromDate = today;
                    toDate = today;
                    break;
                case "yesterday":
                    fromDate = today.AddDays(-1);
                    toDate = today.AddDays(-1);
                    break;
                case "last7":
                    fromDate = today.AddDays(-6);
                    toDate = today;
                    break;
                case "thisMonth":
                    fromDate = new DateTime(today.Year, today.Month, 1);
                    toDate = today;
                    break;
                case "custom":
                    break;
                case "week":
                    fromDate = today.AddDays(-7);
                    toDate = today.AddDays(7);
                    break;
                case "month":
                    fromDate = today.AddDays(-30);
                    toDate = today.AddDays(30);
                    break;
            }
        }

        if (fromDate.HasValue)
            query = query.Where(x => x.FollowUpDate.Date >= fromDate.Value.Date);
        if (toDate.HasValue)
            query = query.Where(x => x.FollowUpDate.Date <= toDate.Value.Date);

        if (!string.IsNullOrWhiteSpace(resultDateRange))
        {
            var today = DateTime.Today;
            switch (resultDateRange)
            {
                case "today":
                    resultFromDate = today;
                    resultToDate = today;
                    break;
                case "yesterday":
                    resultFromDate = today.AddDays(-1);
                    resultToDate = today.AddDays(-1);
                    break;
                case "last7":
                    resultFromDate = today.AddDays(-6);
                    resultToDate = today;
                    break;
                case "thisMonth":
                    resultFromDate = new DateTime(today.Year, today.Month, 1);
                    resultToDate = today;
                    break;
            }
        }

        if (resultFromDate.HasValue)
            query = query.Where(x => x.ResultAt.HasValue && x.ResultAt.Value.Date >= resultFromDate.Value.Date);
        if (resultToDate.HasValue)
            query = query.Where(x => x.ResultAt.HasValue && x.ResultAt.Value.Date <= resultToDate.Value.Date);

        ViewBag.Filter = filter;
        ViewBag.Q = q;
        ViewBag.StatusFilter = statusFilter;
        ViewBag.DateRange = dateRange;
        ViewBag.FromDate = fromDate;
        ViewBag.ToDate = toDate;
        ViewBag.ResultDateRange = resultDateRange;
        ViewBag.ResultFromDate = resultFromDate;
        ViewBag.ResultToDate = resultToDate;
        ViewBag.FollowUpStatusOptions = await GetFollowUpStatusOptionsAsync();

        var model = await query
            .ApplyNikanSort(sortBy, sortDir, q => q.OrderBy(x => x.Status == "انجام شد").ThenBy(x => x.FollowUpDate).ThenByDescending(x => x.Id))
            .ToPagedResultAsync(page, pageSize);

        // Patients that have never had a completed follow-up before should be visually highlighted
        // for the follow-up expert, because their first call usually needs more review time.
        var pagePatientIds = model.Items
            .Select(x => x.PatientId)
            .Distinct()
            .ToList();

        var patientsWithCompletedFollowUp = pagePatientIds.Any()
            ? await _context.FollowUps
                .Where(x => pagePatientIds.Contains(x.PatientId) && x.Status == "انجام شد")
                .Select(x => x.PatientId)
                .Distinct()
                .ToListAsync()
            : new List<int>();

        ViewBag.FirstFollowUpPatientIds = pagePatientIds
            .Except(patientsWithCompletedFollowUp)
            .ToHashSet();

        return View(model);
    }

    public async Task<IActionResult> Create(int? patientId, int? referralId, string? returnUrl = null)
    {
        await FillLists(null, "در انتظار انجام");
        ViewBag.ReturnUrl = IsSafeFollowUpReturn(returnUrl) ? returnUrl : null;
        return View(new FollowUp
        {
            PatientId = patientId ?? 0,
            PatientReferralId = referralId,
            FollowUpDate = DateTime.Now,
            AssignedToUserId = GetCurrentUserId(),
            Status = "در انتظار انجام"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FollowUp followUp, string? followUpOtherSubject = null, string? returnUrl = null)
    {
        ApplyOtherSubjectToModelState(followUp, followUpOtherSubject);

        if (!ModelState.IsValid)
        {
            PrepareFollowUpSubjectForForm(followUp, followUpOtherSubject);
            await FillLists(followUp.Subject, followUp.Status);
            ViewBag.ReturnUrl = IsSafeFollowUpReturn(returnUrl) ? returnUrl : null;
            return View(followUp);
        }

        followUp.Subject = ResolveFollowUpSubjectForSave(followUp.Subject, followUpOtherSubject);

        var currentUserId = GetCurrentUserId();
        followUp.CreatedAt = DateTime.Now;
        followUp.CreatedByUserId = currentUserId;
        followUp.AssignedToUserId ??= currentUserId;
        followUp.ResultByUserId = null;
        followUp.ResultAt = null;

        _context.Add(followUp);
        await _context.SaveChangesAsync();
        TempData["Success"] = "فالواپ با موفقیت ثبت شد";
        return RedirectToSafeFollowUpReturn(returnUrl);
    }

    public async Task<IActionResult> Edit(int id, string? returnUrl = null)
    {
        var item = await _context.FollowUps.FindAsync(id);
        if (item == null) return NotFound();

        // مقدارهای قدیمی/متنی Subject قبل از ساخت SelectList نرمال می‌شوند.
        // اگر موضوع سفارشی باشد، DropDown روی «سایر» قرار می‌گیرد و متن سفارشی جدا نمایش داده می‌شود.
        PrepareFollowUpSubjectForForm(item, null);
        await FillLists(item.Subject, item.Status);

        ViewBag.ReturnUrl = IsSafeFollowUpReturn(returnUrl) ? returnUrl : null;
        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, FollowUp followUp, string? followUpOtherSubject = null, string? returnUrl = null)
    {
        if (id != followUp.Id) return NotFound();
        ApplyOtherSubjectToModelState(followUp, followUpOtherSubject);

        if (!ModelState.IsValid)
        {
            PrepareFollowUpSubjectForForm(followUp, followUpOtherSubject);
            await FillLists(followUp.Subject, followUp.Status);
            ViewBag.ReturnUrl = IsSafeFollowUpReturn(returnUrl) ? returnUrl : null;
            return View(followUp);
        }

        followUp.Subject = ResolveFollowUpSubjectForSave(followUp.Subject, followUpOtherSubject);

        var original = await _context.FollowUps.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (original == null) return NotFound();

        followUp.CreatedAt = original.CreatedAt;
        followUp.CreatedByUserId = original.CreatedByUserId;
        followUp.ResultByUserId = original.ResultByUserId;
        followUp.ResultAt = original.ResultAt;
        followUp.IsStopped = original.IsStopped;
        followUp.StoppedAt = original.StoppedAt;
        followUp.StoppedByUserId = original.StoppedByUserId;
        // تاریخ تماس بعدی و وضعیت قطع فالواپ فقط در صفحه درج نتیجه مدیریت می‌شود؛ در ویرایش فالواپ حفظ می‌شود.
        followUp.NextFollowUpDate = original.NextFollowUpDate;

        if (!string.IsNullOrWhiteSpace(followUp.Result) && followUp.Result != original.Result)
        {
            followUp.ResultByUserId = GetCurrentUserId();
            followUp.ResultAt = DateTime.Now;
        }

        _context.Update(followUp);
        await _context.SaveChangesAsync();
        TempData["Success"] = "فالواپ ویرایش شد";
        return RedirectToSafeFollowUpReturn(returnUrl);
    }

    public async Task<IActionResult> Result(int id, string? returnUrl = null)
    {
        var item = await _context.FollowUps
            .Include(x => x.Patient)
            .Include(x => x.AssignedToUser)
            .Include(x => x.PatientReferral)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return NotFound();
        await FillLists(null, item.Status);
        await FillFollowUpPatientContext(item.PatientId, item.Id);
        ViewBag.StopFollowUp = item.IsStopped;
        ViewBag.ReturnUrl = IsSafeFollowUpReturn(returnUrl) ? returnUrl : null;
        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Result(int id, string status, string? result, DateTime? nextFollowUpDate, string? nextFollowUpReason, string? nextFollowUpOtherSubject = null, bool stopFollowUp = false,
        bool registerNewFollowUpMobile = false, string? followUpPreferredMobile = null, string? followUpContactName = null, string? followUpContactRelation = null, string? returnUrl = null)
    {
        var item = await _context.FollowUps
            .Include(x => x.Patient)
            .Include(x => x.AssignedToUser)
            .Include(x => x.PatientReferral)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return NotFound();

        var newStatus = string.IsNullOrWhiteSpace(status) ? item.Status : status.Trim();
        var normalizedNextReason = NormalizeFollowUpSubjectForOption(nextFollowUpReason);
        var isOtherNextReason = normalizedNextReason == "سایر";
        var resolvedNextReason = ResolveFollowUpSubjectForSave(nextFollowUpReason, nextFollowUpOtherSubject);

        var statusRule = await GetFollowUpStatusRuleAsync(newStatus);
        var isNoAnswerRetry = (statusRule?.RequiresRetryDate ?? false) || NoAnswerRetryStatuses.Contains(newStatus);
        var shouldCreateNextFollowUp = (statusRule?.CreatesNextFollowUp ?? false) || newStatus == "انجام شد";
        var isClosedStatus = (statusRule?.IsFollowUpClosed ?? false) || ClosedFollowUpStatuses.Contains(newStatus);

        if (shouldCreateNextFollowUp && !stopFollowUp && !nextFollowUpDate.HasValue && !isOtherNextReason)
        {
            ModelState.AddModelError("nextFollowUpDate", "برای این وضعیت، تاریخ فالواپ بعدی الزامی است؛ مگر اینکه گزینه قطع فالواپ را فعال کنید یا موضوع «سایر» را برای ثبت مورد خاص انتخاب کرده باشید.");
        }

        if (isOtherNextReason && string.IsNullOrWhiteSpace(nextFollowUpOtherSubject))
        {
            ModelState.AddModelError("nextFollowUpOtherSubject", "وقتی موضوع «سایر» انتخاب می‌شود، نوشتن شرح موضوع الزامی است.");
        }

        if (isNoAnswerRetry && !stopFollowUp && !nextFollowUpDate.HasValue)
        {
            ModelState.AddModelError("nextFollowUpDate", "برای وضعیت نیازمند تماس مجدد، تاریخ تماس مجدد الزامی است؛ مگر اینکه گزینه قطع فالواپ را فعال کنید.");
        }

        if (!ModelState.IsValid)
        {
            item.Status = newStatus;
            item.Result = result;
            item.NextFollowUpDate = nextFollowUpDate;
            ViewBag.StopFollowUp = stopFollowUp;
            ViewBag.RegisterNewFollowUpMobile = registerNewFollowUpMobile;
            ViewBag.FollowUpPreferredMobile = followUpPreferredMobile;
            ViewBag.FollowUpContactName = followUpContactName;
            ViewBag.FollowUpContactRelation = followUpContactRelation;
            ViewBag.NextFollowUpOtherSubject = nextFollowUpOtherSubject;
            ViewBag.ReturnUrl = IsSafeFollowUpReturn(returnUrl) ? returnUrl : null;
            await FillLists(null, item.Status);
            await FillFollowUpPatientContext(item.PatientId, item.Id);
            return View(item);
        }

        item.Status = newStatus;
        item.Result = result;
        item.NextFollowUpDate = stopFollowUp ? null : nextFollowUpDate;
        item.ResultByUserId = GetCurrentUserId();
        item.ResultAt = DateTime.Now;
        item.IsStopped = stopFollowUp;
        item.StoppedAt = stopFollowUp ? (item.StoppedAt ?? DateTime.Now) : null;
        item.StoppedByUserId = stopFollowUp ? GetCurrentUserId() : null;

        if (registerNewFollowUpMobile && item.Patient != null && !string.IsNullOrWhiteSpace(followUpPreferredMobile))
        {
            item.Patient.FollowUpPreferredMobile = followUpPreferredMobile.Trim();
            item.Patient.FollowUpContactName = string.IsNullOrWhiteSpace(followUpContactName) ? null : followUpContactName.Trim();
            item.Patient.FollowUpContactRelation = string.IsNullOrWhiteSpace(followUpContactRelation) ? null : followUpContactRelation.Trim();
        }

        if (stopFollowUp)
        {
            item.NextFollowUpDate = null;
            await CancelNextFollowUpAsync(item);
        }
        else if (isNoAnswerRetry)
        {
            // در تماس ناموفق، همان فالواپ به تاریخ تماس مجدد منتقل می‌شود؛
            // بنابراین فردا در «امروز من» دیده می‌شود و بی‌جهت عقب‌افتاده محسوب نمی‌شود.
            item.FollowUpDate = nextFollowUpDate!.Value;
            item.NextFollowUpDate = nextFollowUpDate;
            item.Status = newStatus;

            if (!string.IsNullOrWhiteSpace(resolvedNextReason))
                item.Subject = resolvedNextReason;
        }
        else if (shouldCreateNextFollowUp)
        {
            await UpsertNextFollowUpAsync(item, nextFollowUpDate, resolvedNextReason);
        }
        else if (isClosedStatus)
        {
            item.NextFollowUpDate = null;
            await CancelNextFollowUpAsync(item);
        }

        if (isOtherNextReason && !nextFollowUpDate.HasValue && !string.IsNullOrWhiteSpace(resolvedNextReason))
        {
            var otherNote = $"موضوع سایر ثبت‌شده: {resolvedNextReason}";
            item.Description = string.IsNullOrWhiteSpace(item.Description)
                ? otherNote
                : item.Description.Contains(otherNote) ? item.Description : $"{item.Description}\n{otherNote}";
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = stopFollowUp
            ? "نتیجه فالواپ ثبت شد و مسیر فالواپ برای این مورد قطع شد"
            : isNoAnswerRetry
                ? "تماس ناموفق ثبت شد و تاریخ تماس مجدد برای همین فالواپ تنظیم شد"
                : nextFollowUpDate.HasValue
                    ? "نتیجه فالواپ ثبت شد و فالواپ بعدی ساخته/به‌روزرسانی شد"
                    : "نتیجه فالواپ ثبت شد";
        return RedirectToSafeFollowUpReturn(returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string? returnUrl = null)
    {
        var item = await _context.FollowUps.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null)
        {
            TempData["Error"] = "فالواپ موردنظر پیدا نشد";
            return RedirectToSafeFollowUpReturn(returnUrl);
        }

        var currentUserId = GetCurrentUserId();
        var currentRole = User.FindFirstValue(ClaimTypes.Role);
        var isAdmin = User.IsInRole(AppRole.Admin) || User.IsInRole(AppRole.TreatmentManager);
        var isFollowUpExpert = currentRole == AppRole.FollowUpExpert;

        if (!isAdmin && isFollowUpExpert && item.AssignedToUserId != currentUserId)
            return Forbid();

        if (!isAdmin && !isFollowUpExpert && item.AssignedToUserId != currentUserId && item.AssignedToUserId != null)
            return Forbid();

        _context.FollowUps.Remove(item);
        await _context.SaveChangesAsync();
        TempData["Success"] = "فالواپ حذف شد";
        return RedirectToSafeFollowUpReturn(returnUrl);
    }


    private static readonly string[] StandardFollowUpSubjects =
    {
        "۳ روز بعد از ترخیص",
        "یک هفته بعد از ترخیص",
        "دو هفته بعد از ترخیص",
        "یک ماه بعد از ترخیص",
        "سه ماه بعد از ترخیص",
        "۶ ماه بعد از ترخیص",
        "سالیانه",
        "سایر"
    };

    private bool IsStandardFollowUpSubject(string? subject)
    {
        var normalized = NormalizeFollowUpSubjectForOption(subject);
        return !string.IsNullOrWhiteSpace(normalized) && StandardFollowUpSubjects.Contains(normalized);
    }

    private void ApplyOtherSubjectToModelState(FollowUp followUp, string? followUpOtherSubject)
    {
        var normalizedSubject = NormalizeFollowUpSubjectForOption(followUp.Subject);
        if (normalizedSubject == "سایر" && string.IsNullOrWhiteSpace(followUpOtherSubject))
            ModelState.AddModelError("followUpOtherSubject", "وقتی موضوع «سایر» انتخاب می‌شود، نوشتن شرح موضوع الزامی است.");
    }

    private string ResolveFollowUpSubjectForSave(string? selectedSubject, string? otherSubject)
    {
        var normalizedSubject = NormalizeFollowUpSubjectForOption(selectedSubject);
        if (normalizedSubject == "سایر" && !string.IsNullOrWhiteSpace(otherSubject))
            return otherSubject.Trim();

        return normalizedSubject;
    }

    private void PrepareFollowUpSubjectForForm(FollowUp followUp, string? postedOtherSubject)
    {
        var normalizedSubject = NormalizeFollowUpSubjectForOption(followUp.Subject);
        if (!string.IsNullOrWhiteSpace(postedOtherSubject))
        {
            followUp.Subject = "سایر";
            ViewBag.FollowUpOtherSubject = postedOtherSubject;
            return;
        }

        if (!string.IsNullOrWhiteSpace(normalizedSubject) && !IsStandardFollowUpSubject(normalizedSubject))
        {
            followUp.Subject = "سایر";
            ViewBag.FollowUpOtherSubject = normalizedSubject;
            return;
        }

        followUp.Subject = normalizedSubject;
        ViewBag.FollowUpOtherSubject = string.Empty;
    }

    private bool IsSafeFollowUpReturn(string? returnUrl)
    {
        return !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl);
    }

    private IActionResult RedirectToSafeFollowUpReturn(string? returnUrl)
    {
        if (IsSafeFollowUpReturn(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction(nameof(Index), new { filter = "all" });
    }



    private async Task CancelNextFollowUpAsync(FollowUp currentFollowUp)
    {
        var marker = $"فالواپ #{currentFollowUp.Id}";
        var existingNext = await _context.FollowUps.FirstOrDefaultAsync(x =>
            x.PatientId == currentFollowUp.PatientId &&
            x.Description != null &&
            x.Description.Contains(marker));

        if (existingNext == null) return;

        existingNext.Status = "لغو شد";
        existingNext.Description = $"{existingNext.Description} - قطع فالواپ توسط کاربر در تاریخ {DateTime.Now:yyyy-MM-dd HH:mm}";
    }

    private async Task UpsertNextFollowUpAsync(FollowUp currentFollowUp, DateTime? nextFollowUpDate, string? nextFollowUpReason)
    {
        if (!nextFollowUpDate.HasValue) return;

        nextFollowUpReason = string.IsNullOrWhiteSpace(nextFollowUpReason) ? null : nextFollowUpReason.Trim();

        var marker = $"فالواپ #{currentFollowUp.Id}";
        var existingNext = await _context.FollowUps.FirstOrDefaultAsync(x =>
            x.PatientId == currentFollowUp.PatientId &&
            x.Description != null &&
            x.Description.Contains(marker));

        var subject = BuildNextFollowUpSubject(currentFollowUp.Subject, nextFollowUpDate.Value, nextFollowUpReason);
        var reasonText = string.IsNullOrWhiteSpace(nextFollowUpReason) ? "بدون دلیل مشخص" : nextFollowUpReason;
        var description = $"فالواپ بعدی خودکار - {marker} - دلیل/موضوع: {reasonText}";

        if (existingNext == null)
        {
            _context.FollowUps.Add(new FollowUp
            {
                PatientId = currentFollowUp.PatientId,
                PatientReferralId = currentFollowUp.PatientReferralId,
                FollowUpDate = nextFollowUpDate.Value,
                Subject = subject,
                AssignedToUserId = currentFollowUp.AssignedToUserId ?? GetCurrentUserId(),
                CreatedByUserId = GetCurrentUserId(),
                Status = "در انتظار انجام",
                Description = description,
                CreatedAt = DateTime.Now
            });
        }
        else
        {
            // اگر نتیجه فالواپ ویرایش شد، فالواپ بعدی تکراری ساخته نمی‌شود؛ همان رکورد بعدی اصلاح می‌شود.
            existingNext.FollowUpDate = nextFollowUpDate.Value;
            existingNext.Subject = subject;
            existingNext.AssignedToUserId = currentFollowUp.AssignedToUserId ?? existingNext.AssignedToUserId ?? GetCurrentUserId();
            existingNext.PatientReferralId = currentFollowUp.PatientReferralId;
            existingNext.Description = description;

            if (existingNext.Status == "لغو شد")
                existingNext.Status = "در انتظار انجام";
        }
    }

    private string BuildNextFollowUpSubject(string currentSubject, DateTime nextFollowUpDate, string? nextFollowUpReason)
    {
        // موضوع فالواپ باید دقیقاً با آیتم‌های لیست کشویی یکی باشد تا در صفحه ویرایش Bind شود.
        if (!string.IsNullOrWhiteSpace(nextFollowUpReason))
            return NormalizeFollowUpSubjectForOption(nextFollowUpReason.Trim());

        var daysFromToday = (nextFollowUpDate.Date - DateTime.Today.Date).Days;
        return daysFromToday switch
        {
            1 => "فردا",
            3 => "۳ روز بعد از ترخیص",
            7 => "یک هفته بعد از ترخیص",
            14 => "دو هفته بعد از ترخیص",
            30 => "یک ماه بعد از ترخیص",
            90 => "سه ماه بعد از ترخیص",
            180 => "۶ ماه بعد از ترخیص",
            365 => "سالیانه",
            _ => string.IsNullOrWhiteSpace(currentSubject)
                ? "سایر"
                : NormalizeFollowUpSubjectForOption(currentSubject)
        };
    }

    private string NormalizeFollowUpSubjectForOption(string? subject)
    {
        if (string.IsNullOrWhiteSpace(subject)) return string.Empty;

        var s = subject.Trim()
            .Replace("فالواپ بعدی -", "")
            .Replace("فالواپ:", "")
            .Replace("فالواپ", "")
            .Replace("-", " ")
            .Trim();

        while (s.Contains("  ")) s = s.Replace("  ", " ");

        // یکسان‌سازی اعداد و عبارت‌های قدیمی که قبلاً به صورت متن آزاد ساخته شده‌اند.
        s = s.Replace("3", "۳").Replace("٣", "۳")
             .Replace("6", "۶").Replace("٦", "۶");

        if (s.Contains("سه روز") || s.Contains("۳ روز")) return "۳ روز بعد از ترخیص";
        if (s.Contains("یک هفته") || s.Contains("هفت روز") || s.Contains("۷ روز") || s.Contains("7 روز")) return "یک هفته بعد از ترخیص";
        if (s.Contains("دو هفته") || s.Contains("دوهفته") || s.Contains("چهارده") || s.Contains("۱۴ روز") || s.Contains("14 روز")) return "دو هفته بعد از ترخیص";
        // اول بازه‌های چندماهه بررسی شوند؛ چون عبارت‌هایی مثل «سه ماه بعد از ترخیص» شامل «ماه بعد» هم هستند.
        if (s.Contains("سه ماه")) return "سه ماه بعد از ترخیص";
        if (s.Contains("شش ماه") || s.Contains("۶ ماه")) return "۶ ماه بعد از ترخیص";
        if (s.Contains("یک ماه") || s.Contains("ماه بعد")) return "یک ماه بعد از ترخیص";
        if (s.Contains("سال") || s.Contains("سالیانه")) return "سالیانه";

        return s;
    }


    private async Task FillFollowUpPatientContext(int patientId, int currentFollowUpId)
    {
        var latestHospitalization = await _context.PatientHospitalizations
            .Include(x => x.Doctor)
            .Where(x => x.PatientId == patientId)
            .OrderByDescending(x => x.AdmissionDate ?? x.CreatedAt)
            .FirstOrDefaultAsync();

        var previousFollowUps = await _context.FollowUps
            .Include(x => x.AssignedToUser)
            .Include(x => x.ResultByUser)
            .Where(x => x.PatientId == patientId && x.Id != currentFollowUpId)
            .OrderByDescending(x => x.FollowUpDate)
            .Take(6)
            .ToListAsync();

        var recentServices = await _context.PatientServiceRecords
            .Include(x => x.MedicalService)
            .Where(x => x.PatientId == patientId)
            .OrderByDescending(x => x.ServiceDate)
            .Take(4)
            .ToListAsync();

        var openReferrals = await _context.PatientReferrals
            .Include(x => x.AssignedToUser)
            .Where(x => x.PatientId == patientId && x.Status != "انجام شد" && x.Status != "لغو شد")
            .OrderByDescending(x => x.CreatedAt)
            .Take(5)
            .ToListAsync();

        var medicalHistory = await _context.PatientMedicalHistories
            .FirstOrDefaultAsync(x => x.PatientId == patientId);

        ViewBag.LatestHospitalization = latestHospitalization;
        ViewBag.PreviousFollowUps = previousFollowUps;
        ViewBag.RecentServices = recentServices;
        ViewBag.OpenReferrals = openReferrals;
        ViewBag.MedicalHistory = medicalHistory;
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

    private async Task<FollowUpStatusRule?> GetFollowUpStatusRuleAsync(string? status)
    {
        if (string.IsNullOrWhiteSpace(status)) return null;
        var value = status.Trim();
        return (await GetFollowUpStatusRulesAsync()).FirstOrDefault(x => x.Value == value);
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

    private async Task<List<string>> GetFollowUpStatusOptionsAsync()
    {
        return (await GetFollowUpStatusRulesAsync())
            .Select(x => x.Value)
            .Distinct()
            .ToList();
    }

    private async Task FillLists(string? selectedFollowUpSubject = null, string? selectedStatus = null)
    {
        var referrals = await _context.PatientReferrals.Include(x => x.Patient).OrderByDescending(x => x.CreatedAt).Take(300).ToListAsync();
        ViewBag.Referrals = new SelectList(referrals.Select(x => new { x.Id, Title = $"{x.Patient?.FullName} - {x.DisplayTitle} ({x.Status})" }), "Id", "Title");
        ViewBag.Patients = new SelectList(await _context.Patients.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.LastName).ToListAsync(), "Id", "FullNameWithNationalCode");
        ViewBag.Users = new SelectList(await _context.AppUsers.Where(x => x.IsActive).OrderBy(x => x.FullName).ToListAsync(), "Id", "FullNameWithNationalCode");

        var followUpStatusRules = await GetFollowUpStatusRulesAsync();
        var followUpStatuses = followUpStatusRules.Select(x => x.Value).ToList();
        ViewBag.FollowUpStatusBehaviors = followUpStatusRules.Select(x => new
        {
            value = x.Value,
            isClosed = x.IsFollowUpClosed,
            requiresRetryDate = x.RequiresRetryDate,
            createsNextFollowUp = x.CreatesNextFollowUp,
            showInOverdue = x.ShowInOverdue
        }).ToList();
        if (!string.IsNullOrWhiteSpace(selectedStatus) && !followUpStatuses.Contains(selectedStatus.Trim()))
            followUpStatuses.Add(selectedStatus.Trim());
        ViewBag.Statuses = new SelectList(followUpStatuses, selectedStatus);
        ViewBag.FollowUpStatusOptions = followUpStatuses;
        var rawFollowUpSubjects = await _context.SettingOptions
            .Where(x => x.GroupKey == "FollowUpSubjects" && x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Title)
            .Select(x => new { x.Title, x.Value })
            .ToListAsync();

        var followUpSubjects = rawFollowUpSubjects
            .Select(x => string.IsNullOrWhiteSpace(x.Value) ? x.Title : x.Value)
            .ToList();

        if (!followUpSubjects.Any())
        {
            var rawFollowUpReasons = await _context.SettingOptions
                .Where(x => x.GroupKey == "FollowUpReasons" && x.IsActive)
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Title)
                .Select(x => new { x.Title, x.Value })
                .ToListAsync();

            followUpSubjects = rawFollowUpReasons
                .Select(x => string.IsNullOrWhiteSpace(x.Value) ? x.Title : x.Value)
                .ToList();
        }

        // لیست کشویی از Lookup/SettingOptions می‌آید، اما برای سازگاری با داده‌های قدیمی
        // همه عنوان‌ها به مقدار استاندارد تبدیل می‌شوند تا مشکل Bind در Edit رخ ندهد.
        followUpSubjects = followUpSubjects
            .Select(NormalizeFollowUpSubjectForOption)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .ToList();

        var defaultSubjects = new List<string>
        {
            "۳ روز بعد از ترخیص",
            "یک هفته بعد از ترخیص",
            "دو هفته بعد از ترخیص",
            "یک ماه بعد از ترخیص",
            "سه ماه بعد از ترخیص",
            "۶ ماه بعد از ترخیص",
            "سالیانه",
            "سایر"
        };

        foreach (var defaultSubject in defaultSubjects)
            if (!followUpSubjects.Contains(defaultSubject))
                followUpSubjects.Add(defaultSubject);

        var normalizedSelectedSubject = NormalizeFollowUpSubjectForOption(selectedFollowUpSubject);
        if (!string.IsNullOrWhiteSpace(normalizedSelectedSubject) && !followUpSubjects.Contains(normalizedSelectedSubject))
            followUpSubjects.Add(normalizedSelectedSubject);

        ViewBag.FollowUpSubjects = new SelectList(followUpSubjects, normalizedSelectedSubject);
        ViewBag.FollowUpReasons = new SelectList(followUpSubjects);
    }

    private int? GetCurrentUserId()
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userIdText, out var userId) ? userId : null;
    }
    private List<string> GetCurrentHospitalScopes()
    {
        var value = User.FindFirstValue("HospitalScope");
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
            if (item.StartsWith("بیمارستان "))
                expanded.Add(item.Replace("بیمارستان ", "").Trim());
            else
                expanded.Add($"بیمارستان {item}");
        }

        return expanded.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
    }

}
