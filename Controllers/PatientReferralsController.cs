using System.Linq.Expressions;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

public class PatientReferralsController : Controller
{
    private readonly AppDbContext _context;
    public PatientReferralsController(AppDbContext context) => _context = context;

    public async Task<IActionResult> Index(string? filter, int? patientId, string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        var currentUserId = GetCurrentUserId();
        var currentRole = User.FindFirstValue(ClaimTypes.Role);
        var isAdmin = User.IsInRole(AppRole.Admin) || User.IsInRole(AppRole.TreatmentManager);
        var serviceDomains = GetCurrentUserServiceDomains(currentRole);

        var query = _context.PatientReferrals
            .Include(x => x.Patient)
            .Include(x => x.AssignedToUser)
            .Include(x => x.CreatedByUser)
            .AsQueryable();

        var hospitalScopes = GetCurrentHospitalScopes();
        if (hospitalScopes.Any())
            query = query.Where(x => x.Patient != null && x.Patient.Hospitalizations.Any(h => hospitalScopes.Contains(h.HospitalName)));

        if (patientId.HasValue)
        {
            query = query.Where(x => x.PatientId == patientId.Value);
            ViewBag.Patient = await _context.Patients.FindAsync(patientId.Value);
        }

        // نقش‌های تخصصی خدمات فقط ارجاعات مربوط به حوزه‌های مجازشان یا ارجاعات محول‌شده به خودشان را می‌بینند.
        if (serviceDomains.Any())
        {
            query = ApplyServiceDomainFilter(query, serviceDomains, currentUserId);
        }

        switch (filter)
        {
            case "mine":
                query = query.Where(x => x.AssignedToUserId == currentUserId);
                ViewBag.FilterTitle = "ارجاعات من";
                break;
            case "today":
                query = query.Where(x => x.ReferralDate.Date == DateTime.Today || (x.DueDate.HasValue && x.DueDate.Value.Date == DateTime.Today));
                if (!isAdmin) query = query.Where(x => x.AssignedToUserId == currentUserId || x.AssignedToUserId == null);
                ViewBag.FilterTitle = isAdmin ? "ارجاعات امروز" : "ارجاعات امروز من";
                break;
            case "open":
                query = query.Where(x => x.Status != "انجام شد" && x.Status != "لغو شد");
                if (!isAdmin) query = query.Where(x => x.AssignedToUserId == currentUserId || x.AssignedToUserId == null);
                ViewBag.FilterTitle = "ارجاعات باز";
                break;
            case "overdue":
                query = query.Where(x => x.DueDate.HasValue && x.DueDate.Value.Date < DateTime.Today && x.Status != "انجام شد" && x.Status != "لغو شد");
                if (!isAdmin) query = query.Where(x => x.AssignedToUserId == currentUserId || x.AssignedToUserId == null);
                ViewBag.FilterTitle = "ارجاعات عقب‌افتاده";
                break;
            case "all":
                ViewBag.FilterTitle = "همه ارجاعات";
                break;
            default:
                if (!isAdmin) query = query.Where(x => x.AssignedToUserId == currentUserId || x.AssignedToUserId == null);
                ViewBag.FilterTitle = isAdmin ? "همه ارجاعات" : "ارجاعات من";
                break;
        }

        ViewBag.Filter = filter;
        return View(await query
            .ApplyNikanSort(sortBy, sortDir, q => q.OrderBy(x => x.Status == "انجام شد").ThenBy(x => x.DueDate ?? x.ReferralDate).ThenByDescending(x => x.Id))
            .ToPagedResultAsync(page, pageSize));
    }

    public async Task<IActionResult> MyWork()
    {
        var currentUserId = GetCurrentUserId();
        var currentUserName = User.Identity?.Name ?? string.Empty;
        var currentRole = User.FindFirstValue(ClaimTypes.Role);
        var serviceDomains = GetCurrentUserServiceDomains(currentRole);
        var serviceScope = serviceDomains.Any() ? string.Join("، ", serviceDomains) : null;

        var waitingReferralsQuery = _context.PatientReferrals
            .Include(x => x.Patient)
            .Include(x => x.AssignedToUser)
            .Where(x => x.AssignedToUserId == currentUserId && x.Status != "انجام شد" && x.Status != "لغو شد")
            .AsQueryable();
        var hospitalScopes = GetCurrentHospitalScopes();
        if (hospitalScopes.Any())
            waitingReferralsQuery = waitingReferralsQuery.Where(x => x.Patient != null && x.Patient.Hospitalizations.Any(h => hospitalScopes.Contains(h.HospitalName)));

        if (serviceDomains.Any())
        {
            waitingReferralsQuery = ApplyServiceDomainFilter(waitingReferralsQuery, serviceDomains, currentUserId);
        }

        var servicesQuery = _context.PatientServiceRecords
            .Include(x => x.Patient)
            .Include(x => x.MedicalService)
            .Include(x => x.PatientReferral)
            .Where(x => x.CreatedBy == currentUserName ||
                (x.PatientReferral != null && x.PatientReferral.AssignedToUserId == currentUserId))
            .AsQueryable();

        if (serviceDomains.Any())
        {
            var allowedServiceIds = await GetAllowedServiceIdsAsync(serviceDomains);
            servicesQuery = servicesQuery.Where(x => allowedServiceIds.Contains(x.MedicalServiceId));
        }

        var availableServices = await servicesQuery
            .Where(x => x.Status != "انجام شده" && x.Status != "انجام شد" && x.Status != "لغو شد")
            .OrderBy(x => x.ServiceDate)
            .ThenBy(x => x.SessionNumber ?? 9999)
            .ThenByDescending(x => x.Id)
            .ToListAsync();

        var doneServices = await servicesQuery
            .Where(x => x.Status == "انجام شده" || x.Status == "انجام شد")
            .OrderByDescending(x => x.ServiceDate)
            .ThenByDescending(x => x.Id)
            .Take(50)
            .ToListAsync();

        var model = new MyWorkViewModel
        {
            WaitingReferrals = await waitingReferralsQuery
                .OrderBy(x => x.DueDate ?? x.ReferralDate)
                .ThenByDescending(x => x.Id)
                .ToListAsync(),
            AvailableServices = availableServices,
            DoneServices = doneServices,
            ServiceScope = serviceScope
        };

        return View(model);
    }

    public async Task<IActionResult> Create(int? patientId)
    {
        await FillLists();
        return View(new PatientReferral
        {
            PatientId = patientId ?? 0,
            AssignedToUserId = GetCurrentUserId(),
            ReferralDate = DateTime.Now,
            Priority = "عادی",
            Status = "ثبت شده"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PatientReferral model)
    {
        if (!ModelState.IsValid)
        {
            await FillLists();
            return View(model);
        }

        var currentUserId = GetCurrentUserId();
        var serviceDomains = GetCurrentUserServiceDomains(User.FindFirstValue(ClaimTypes.Role));
        if (serviceDomains.Count == 1)
        {
            model.ReferralType = serviceDomains[0];
            model.DestinationUnit = serviceDomains[0];
        }
        model.CreatedAt = DateTime.Now;
        model.CreatedByUserId = currentUserId;
        model.AssignedToUserId ??= currentUserId;
        if (model.Status == "انجام شد" && model.CompletedAt == null)
            model.CompletedAt = DateTime.Now;

        _context.PatientReferrals.Add(model);
        await _context.SaveChangesAsync();

        if (model.IsRecurring)
        {
            var createdCount = await CreateServiceSessionsFromRecurringReferralAsync(model);
            TempData["Success"] = createdCount > 0
                ? $"ارجاع بیمار ثبت شد و {createdCount} جلسه خدمت برای مسئول انجام ایجاد شد"
                : "ارجاع بیمار ثبت شد؛ اما برای ایجاد جلسات خدمت، خدمت پایه مرتبط پیدا نشد";
        }
        else
        {
            TempData["Success"] = "ارجاع بیمار ثبت شد";
        }

        return RedirectToAction("Details", "Patients", new { id = model.PatientId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await _context.PatientReferrals.FindAsync(id);
        if (model == null) return NotFound();
        await FillLists();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PatientReferral model)
    {
        if (id != model.Id) return NotFound();
        if (!ModelState.IsValid)
        {
            await FillLists();
            return View(model);
        }

        var original = await _context.PatientReferrals.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (original == null) return NotFound();
        model.CreatedAt = original.CreatedAt;
        model.CreatedByUserId = original.CreatedByUserId;
        if (model.Status == "انجام شد" && model.CompletedAt == null)
            model.CompletedAt = DateTime.Now;

        _context.PatientReferrals.Update(model);
        await _context.SaveChangesAsync();

        if (model.IsRecurring)
        {
            var hasSessions = await _context.PatientServiceRecords.AnyAsync(x => x.PatientReferralId == model.Id);
            if (!hasSessions)
                await CreateServiceSessionsFromRecurringReferralAsync(model);
        }

        TempData["Success"] = "ارجاع بیمار ویرایش شد";
        return RedirectToAction("Details", "Patients", new { id = model.PatientId });
    }

    public async Task<IActionResult> Result(int id)
    {
        var model = await _context.PatientReferrals
            .Include(x => x.Patient)
            .Include(x => x.AssignedToUser)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();
        await FillLists();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Result(int id, string status, string? result, DateTime? dueDate)
    {
        var model = await _context.PatientReferrals
            .Include(x => x.AssignedToUser)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();

        model.Status = string.IsNullOrWhiteSpace(status) ? model.Status : status;
        model.Result = result;
        model.DueDate = dueDate;

        if (model.Status == "انجام شد")
        {
            model.CompletedAt ??= DateTime.Now;
            await CreateServiceRecordFromReferralIfNeeded(model, result);
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "نتیجه ارجاع ثبت شد و در صورت خدماتی بودن، گزارش خدمت هم ثبت شد";
        return RedirectToAction(nameof(Index), new { filter = "open" });
    }

    private async Task CreateServiceRecordFromReferralIfNeeded(PatientReferral referral, string? result)
    {
        var currentRole = User.FindFirstValue(ClaimTypes.Role);
        var serviceScope = GetCurrentUserServiceDomains(currentRole).FirstOrDefault() ?? DetectServiceScope(referral);

        if (string.IsNullOrWhiteSpace(serviceScope))
            return;

        var medicalService = await _context.MedicalServices
            .Where(x => x.IsActive && x.Title.Contains(serviceScope))
            .OrderBy(x => x.Title)
            .FirstOrDefaultAsync();

        if (medicalService == null)
            return;

        var marker = $"ثبت خودکار از ارجاع شماره {referral.Id}";
        var currentUserName = User.Identity?.Name;

        var alreadyExists = await _context.PatientServiceRecords.AnyAsync(x =>
            x.PatientId == referral.PatientId &&
            x.MedicalServiceId == medicalService.Id &&
            x.Description != null &&
            x.Description.Contains(marker));

        if (alreadyExists)
            return;

        _context.PatientServiceRecords.Add(new PatientServiceRecord
        {
            PatientId = referral.PatientId,
            MedicalServiceId = medicalService.Id,
            PatientReferralId = referral.Id,
            ServiceDate = referral.CompletedAt ?? DateTime.Now,
            Status = "انجام شده",
            Price = medicalService.Price,
            Result = result,
            Description = string.IsNullOrWhiteSpace(referral.Description) ? marker : $"{marker} - {referral.Description}",
            CreatedAt = DateTime.Now,
            CreatedBy = currentUserName
        });
    }

    private static string? DetectServiceScope(PatientReferral referral)
    {
        var text = $"{referral.ReferralType} {referral.DestinationUnit} {referral.Title}";
        if (text.Contains("گفتاردرمانی") || text.Contains("گفتار درمان") || text.Contains("گفتاردرمان"))
            return "گفتاردرمانی";
        if (text.Contains("نورومدولیشن") || text.Contains("نورومدلویشن") || text.Contains("نورومدولاسیون"))
            return "نورومدولیشن";
        if (text.Contains("هوم‌کر") || text.Contains("هوم کر") || text.Contains("مراقبت در منزل") || text.Contains("پرستاری در منزل"))
            return "هوم‌کر";
        return null;
    }


    private async Task<int> CreateServiceSessionsFromRecurringReferralAsync(PatientReferral referral)
    {
        var sessionDates = BuildRecurringSessionDates(referral);
        if (!sessionDates.Any())
            return 0;

        var medicalService = await FindMedicalServiceForReferralAsync(referral);
        if (medicalService == null)
            return 0;

        var assignedUser = referral.AssignedToUserId.HasValue
            ? await _context.AppUsers.FindAsync(referral.AssignedToUserId.Value)
            : null;

        var createdBy = assignedUser?.FullName ?? User.Identity?.Name;
        var groupId = string.IsNullOrWhiteSpace(referral.RecurringGroupId) ? Guid.NewGuid().ToString("N") : referral.RecurringGroupId;
        referral.RecurringGroupId = groupId;
        var total = sessionDates.Count;
        var now = DateTime.Now;

        for (var i = 0; i < total; i++)
        {
            _context.PatientServiceRecords.Add(new PatientServiceRecord
            {
                PatientId = referral.PatientId,
                MedicalServiceId = medicalService.Id,
                PatientReferralId = referral.Id,
                ServiceDate = sessionDates[i],
                Status = "در انتظار انجام",
                Price = medicalService.Price,
                Result = null,
                Description = string.IsNullOrWhiteSpace(referral.Description)
                    ? $"ایجاد خودکار از ارجاع شماره {referral.Id}"
                    : $"ایجاد خودکار از ارجاع شماره {referral.Id} - {referral.Description}",
                CreatedBy = createdBy,
                CreatedAt = now,
                IsRecurring = true,
                RecurrencePattern = referral.RecurrencePattern,
                RecurrenceStartDate = referral.RecurrenceStartDate,
                RecurrenceEndDate = referral.RecurrenceEndDate,
                RecurrenceCount = referral.RecurrenceCount,
                RecurringGroupId = groupId,
                SessionNumber = i + 1,
                TotalSessions = total
            });
        }

        await _context.SaveChangesAsync();
        return total;
    }

    private async Task<MedicalService?> FindMedicalServiceForReferralAsync(PatientReferral referral)
    {
        var candidates = new List<string?> { referral.ReferralType, referral.DestinationUnit, referral.Title, DetectServiceScope(referral) }
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var candidate in candidates)
        {
            var service = await _context.MedicalServices
                .Where(x => x.IsActive && (x.Title.Contains(candidate) || (x.Description != null && x.Description.Contains(candidate))))
                .OrderBy(x => x.Title)
                .FirstOrDefaultAsync();
            if (service != null)
                return service;
        }

        return null;
    }

    private static List<DateTime> BuildRecurringSessionDates(PatientReferral referral)
    {
        var start = (referral.RecurrenceStartDate ?? referral.ReferralDate).Date;
        var end = referral.RecurrenceEndDate?.Date;
        var count = referral.RecurrenceCount.GetValueOrDefault();
        var pattern = referral.RecurrencePattern ?? "روزانه";
        var dates = new List<DateTime>();
        var stepDays = pattern.Contains("یک روز در میان") ? 2 : 1;
        var weekly = pattern.Contains("هفتگی");

        var current = start;
        var safety = 0;
        while (safety++ < 365)
        {
            if (end.HasValue && current > end.Value) break;
            dates.Add(current);
            if (count > 0 && dates.Count >= count) break;
            current = weekly ? current.AddDays(7) : current.AddDays(stepDays);
            if (!end.HasValue && count <= 0) break;
        }

        return dates;
    }


    private static IQueryable<PatientReferral> ApplyServiceDomainFilter(IQueryable<PatientReferral> query, IReadOnlyList<string> serviceDomains, int? currentUserId)
    {
        if (!serviceDomains.Any()) return query;

        Expression<Func<PatientReferral, bool>>? predicate = null;
        foreach (var domain in serviceDomains.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var d = domain;
            Expression<Func<PatientReferral, bool>> domainPredicate = x => x.ReferralType.Contains(d) || (x.DestinationUnit != null && x.DestinationUnit.Contains(d));
            predicate = predicate == null ? domainPredicate : Or(predicate, domainPredicate);
        }

        return predicate == null ? query.Where(x => false) : query.Where(predicate);
    }

    private static Expression<Func<T, bool>> Or<T>(Expression<Func<T, bool>> left, Expression<Func<T, bool>> right)
    {
        var parameter = Expression.Parameter(typeof(T));
        var leftBody = new ReplaceParameterVisitor(left.Parameters[0], parameter).Visit(left.Body)!;
        var rightBody = new ReplaceParameterVisitor(right.Parameters[0], parameter).Visit(right.Body)!;
        return Expression.Lambda<Func<T, bool>>(Expression.OrElse(leftBody, rightBody), parameter);
    }

    private sealed class ReplaceParameterVisitor : ExpressionVisitor
    {
        private readonly ParameterExpression _oldParameter;
        private readonly ParameterExpression _newParameter;

        public ReplaceParameterVisitor(ParameterExpression oldParameter, ParameterExpression newParameter)
        {
            _oldParameter = oldParameter;
            _newParameter = newParameter;
        }

        protected override Expression VisitParameter(ParameterExpression node) => node == _oldParameter ? _newParameter : node;
    }

    private async Task<List<int>> GetAllowedServiceIdsAsync(List<string> serviceDomains)
    {
        if (!serviceDomains.Any()) return new List<int>();
        var services = await _context.MedicalServices.Where(x => x.IsActive).ToListAsync();
        return services
            .Where(s => serviceDomains.Any(d =>
                (!string.IsNullOrWhiteSpace(s.Title) && s.Title.Contains(d, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(s.Description) && s.Description.Contains(d, StringComparison.OrdinalIgnoreCase))))
            .Select(s => s.Id)
            .ToList();
    }

    public async Task<IActionResult> CreateFollowUp(int id)
    {
        var referral = await _context.PatientReferrals.Include(x => x.Patient).FirstOrDefaultAsync(x => x.Id == id);
        if (referral == null) return NotFound();
        return RedirectToAction("Create", "FollowUps", new { patientId = referral.PatientId, referralId = referral.Id });
    }

    private async Task FillLists()
    {
        ViewBag.Patients = new SelectList(await _context.Patients.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.LastName).ToListAsync(), "Id", "FullNameWithNationalCode");
        ViewBag.Users = new SelectList(await _context.AppUsers.Where(x => x.IsActive).OrderBy(x => x.Role == AppRole.SpeechTherapist || x.Role == AppRole.NeuromodulationExpert ? 0 : 1).ThenBy(x => x.FullName).ToListAsync(), "Id", "FullNameWithNationalCode");
        ViewBag.ReferralTypes = new SelectList(await GetOptions("ReferralTypes", "سونوگرافی", "CT Scan", "آزمایشگاه", "نمونه‌برداری", "فیزیوتراپی", "بستری", "آزمایش", "ویزیت پزشک", "مشاوره", "هوم‌کر", "مراقبت در منزل", "ICU در منزل", "پرستاری در منزل", "گفتاردرمانی", "نورومدولیشن", "سایر"));
        ViewBag.DestinationUnits = new SelectList(await GetOptions("DestinationUnits", "سونوگرافی", "CT Scan", "تصویربرداری", "نمونه‌برداری", "فیزیوتراپی", "پذیرش بستری", "آزمایشگاه", "پزشک", "هوم‌کر", "پرستاری در منزل", "پرستاری", "ICU در منزل", "گفتاردرمانی", "نورومدولیشن", "پشتیبانی", "سایر"));
        ViewBag.Priorities = new SelectList(await GetOptions("Priorities", "عادی", "مهم", "فوری"));
        ViewBag.Statuses = new SelectList(await GetOptions("ReferralStatuses", "ثبت شده", "ارجاع شده", "در انتظار انجام", "در حال انجام", "انجام شد", "نیاز به فالواپ", "لغو شد"));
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


    private List<string> GetCurrentUserServiceDomains(string? role)
    {
        var domains = new List<string>();
        var domainsClaim = User.FindFirstValue("ServiceDomains");
        if (!string.IsNullOrWhiteSpace(domainsClaim))
            domains.AddRange(domainsClaim.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

        if (!domains.Any())
            domains.AddRange(AppRole.DefaultServiceDomainsForRole(role));

        return domains.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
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
