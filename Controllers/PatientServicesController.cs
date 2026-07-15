using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Helpers;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

public class PatientServicesController : Controller
{
    private readonly AppDbContext _context;
    public PatientServicesController(AppDbContext context) => _context = context;

    public async Task<IActionResult> Index(
        int? patientId,
        bool mine = false,
        string? q = null,
        int? serviceId = null,
        string? status = null,
        string? createdBy = null,
        string? fromDate = null,
        string? toDate = null,
        string? sortBy = null,
        string? sortDir = null,
        int page = 1,
        int pageSize = PagingExtensions.DefaultPageSize)
    {
        var currentRole = User.FindFirstValue(ClaimTypes.Role);
        var currentUser = User.Identity?.Name;
        var currentUsername = User.FindFirstValue("Username");
        var serviceDomains = await GetCurrentUserServiceDomainsAsync(currentRole, currentUsername ?? currentUser);
        var serviceScope = serviceDomains.Any() ? string.Join("، ", serviceDomains) : null;

        var query = _context.PatientServiceRecords
            .Include(x => x.Patient)
            .Include(x => x.MedicalService)
            .AsQueryable();

        var hospitalScopes = GetCurrentHospitalScopes();
        if (hospitalScopes.Any())
            query = query.Where(x => x.Patient != null && x.Patient.Hospitalizations.Any(h => hospitalScopes.Contains(h.HospitalName)));

        if (patientId.HasValue)
        {
            query = query.Where(x => x.PatientId == patientId.Value);
            ViewBag.Patient = await _context.Patients.FindAsync(patientId.Value);
        }

        var isServiceProvider = serviceDomains.Any();

        if (serviceDomains.Any())
        {
            var allowedServiceIds = await GetAllowedServiceIdsAsync(serviceDomains);
            query = query.Where(x => allowedServiceIds.Contains(x.MedicalServiceId));
            ViewBag.ServiceScope = serviceScope;
        }

        if (isServiceProvider)
        {
            // برای کاربران ارائه‌دهنده خدمت، گزارش به خدمات ثبت‌شده توسط خود کاربر محدود می‌شود.
            query = query.Where(x => x.CreatedBy == currentUser);
            mine = true;
        }
        else if (mine)
        {
            query = query.Where(x => x.CreatedBy == currentUser);
        }

        foreach (var term in SearchTextHelper.GetTerms(q))
        {
            query = query.Where(x =>
                (x.Patient != null && (x.Patient.FirstName.Contains(term)
                    || x.Patient.LastName.Contains(term)
                    || ((x.Patient.FirstName + " " + x.Patient.LastName).Contains(term))
                    || ((x.Patient.LastName + " " + x.Patient.FirstName).Contains(term))
                    || (x.Patient.Mobile != null && x.Patient.Mobile.Contains(term))
                    || (x.Patient.NationalCode != null && x.Patient.NationalCode.Contains(term))))
                || (x.MedicalService != null && x.MedicalService.Title.Contains(term))
                || (x.ServiceProviderName != null && x.ServiceProviderName.Contains(term))
                || (x.ServiceLocation != null && x.ServiceLocation.Contains(term))
                || (x.ServiceLocationOther != null && x.ServiceLocationOther.Contains(term))
                || (x.Result != null && x.Result.Contains(term))
                || (x.Description != null && x.Description.Contains(term))
                || (x.CreatedBy != null && x.CreatedBy.Contains(term)));
        }

        if (serviceId.HasValue && serviceId.Value > 0)
        {
            query = query.Where(x => x.MedicalServiceId == serviceId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(x => x.Status == status);
        }

        if (!isServiceProvider && !string.IsNullOrWhiteSpace(createdBy))
        {
            query = query.Where(x => x.CreatedBy == createdBy);
        }

        var from = TryParseDate(fromDate);
        if (from.HasValue)
        {
            query = query.Where(x => x.ServiceDate >= from.Value.Date);
        }

        var to = TryParseDate(toDate);
        if (to.HasValue)
        {
            var toExclusive = to.Value.Date.AddDays(1);
            query = query.Where(x => x.ServiceDate < toExclusive);
        }

        await FillIndexFilters(serviceDomains, serviceId, status, createdBy);
        ViewBag.IsServiceProvider = isServiceProvider;
        ViewBag.Mine = mine;
        ViewBag.Q = q;
        ViewBag.ServiceId = serviceId;
        ViewBag.Status = status;
        ViewBag.CreatedBy = createdBy;
        ViewBag.FromDate = fromDate;
        ViewBag.ToDate = toDate;
        ViewBag.PatientId = patientId;

        return View(await query.ApplyNikanSort(sortBy, sortDir, q => q.OrderByDescending(x => x.ServiceDate).ThenByDescending(x => x.Id)).ToPagedResultAsync(page, pageSize));
    }

    public async Task<IActionResult> Create(int? patientId)
    {
        Patient? patient = null;
        if (patientId.HasValue && patientId.Value > 0)
        {
            patient = await _context.Patients.FindAsync(patientId.Value);
            if (patient == null) return NotFound();
        }

        await FillViewBag(patientId);
        return View(new PatientServiceRecord
        {
            PatientId = patientId ?? 0,
            ServiceDate = DateTime.Now,
            Status = "انجام شده"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PatientServiceRecord record)
    {
        if (!ModelState.IsValid)
        {
            await FillViewBag(record.PatientId);
            return View(record);
        }

        var currentRole = User.FindFirstValue(ClaimTypes.Role);
        var currentUser = User.Identity?.Name;
        var currentUsername = User.FindFirstValue("Username");
        var serviceDomains = await GetCurrentUserServiceDomainsAsync(currentRole, currentUsername ?? currentUser);
        if (serviceDomains.Any())
        {
            var allowedServiceIds = await GetAllowedServiceIdsAsync(serviceDomains);
            if (!allowedServiceIds.Contains(record.MedicalServiceId))
            {
                ModelState.AddModelError(nameof(record.MedicalServiceId), "شما فقط می‌توانید خدمات حوزه مجاز خودتان را ثبت کنید.");
                await FillViewBag(record.PatientId);
                return View(record);
            }
        }

        var service = await _context.MedicalServices.FindAsync(record.MedicalServiceId);
        ValidateAndNormalizeServiceRecord(record, service);
        if (!ModelState.IsValid)
        {
            await FillViewBag(record.PatientId);
            return View(record);
        }

        if (record.Price == null && service != null)
            record.Price = service.Price;

        if (record.IsRecurring)
        {
            var sessionDates = BuildRecurringSessionDates(record);
            if (!sessionDates.Any())
            {
                ModelState.AddModelError(nameof(record.RecurrenceCount), "برای خدمت تکرارشونده، تاریخ شروع و پایان یا تعداد جلسات را وارد کنید.");
                await FillViewBag(record.PatientId);
                return View(record);
            }

            var groupId = Guid.NewGuid().ToString("N");
            var total = sessionDates.Count;
            var currentUserName = User.Identity?.Name;
            var now = DateTime.Now;

            for (var i = 0; i < total; i++)
            {
                _context.PatientServiceRecords.Add(new PatientServiceRecord
                {
                    PatientId = record.PatientId,
                    MedicalServiceId = record.MedicalServiceId,
                    ServiceDate = sessionDates[i],
                    Status = string.IsNullOrWhiteSpace(record.Status) || record.Status == "انجام شده" ? "در انتظار انجام" : record.Status,
                    Price = record.Price,
                    Result = record.Result,
                    Description = record.Description,
                    ServiceProviderName = record.ServiceProviderName,
                    ServiceLocation = record.ServiceLocation,
                    ServiceLocationOther = record.ServiceLocationOther,
                    PrivateNurseName = record.PrivateNurseName,
                    PrivateNurseMobile = record.PrivateNurseMobile,
                    PrivateNurseShift = record.PrivateNurseShift,
                    PrivateNurseStartDate = record.PrivateNurseStartDate,
                    PrivateNurseEndDate = record.PrivateNurseEndDate,
                    PrivateNurseAgreedAmount = record.PrivateNurseAgreedAmount,
                    CreatedBy = currentUserName,
                    CreatedAt = now,
                    IsRecurring = true,
                    RecurrencePattern = record.RecurrencePattern,
                    RecurrenceStartDate = record.RecurrenceStartDate,
                    RecurrenceEndDate = record.RecurrenceEndDate,
                    RecurrenceCount = record.RecurrenceCount,
                    RecurringGroupId = groupId,
                    SessionNumber = i + 1,
                    TotalSessions = total
                });
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"{total} جلسه خدمت تکرارشونده برای بیمار ثبت شد";
            return serviceDomains.Any()
                ? RedirectToAction("MyWork", "PatientReferrals")
                : RedirectToAction("Details", "Patients", new { id = record.PatientId });
        }

        record.IsRecurring = false;
        record.RecurrencePattern = null;
        record.RecurrenceStartDate = null;
        record.RecurrenceEndDate = null;
        record.RecurrenceCount = null;
        record.RecurringGroupId = null;
        record.SessionNumber = null;
        record.TotalSessions = null;
        record.CreatedAt = DateTime.Now;
        record.CreatedBy = User.Identity?.Name;
        _context.PatientServiceRecords.Add(record);
        await _context.SaveChangesAsync();
        TempData["Success"] = "خدمت برای بیمار ثبت شد";
        return serviceDomains.Any()
            ? RedirectToAction("MyWork", "PatientReferrals")
            : RedirectToAction("Details", "Patients", new { id = record.PatientId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var record = await _context.PatientServiceRecords
            .Include(x => x.PatientReferral)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (record == null) return NotFound();
        if (!await CanAccessServiceRecordAsync(record)) return RedirectToAction("MyWork", "PatientReferrals");
        await FillViewBag(record.PatientId);
        return View(record);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PatientServiceRecord record)
    {
        if (id != record.Id) return NotFound();
        var currentRecord = await _context.PatientServiceRecords
            .AsNoTracking()
            .Include(x => x.PatientReferral)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (currentRecord == null) return NotFound();
        if (!await CanAccessServiceRecordAsync(currentRecord)) return RedirectToAction("MyWork", "PatientReferrals");

        var currentRole = User.FindFirstValue(ClaimTypes.Role);
        var currentUser = User.Identity?.Name;
        var currentUsername = User.FindFirstValue("Username");
        var serviceDomains = await GetCurrentUserServiceDomainsAsync(currentRole, currentUsername ?? currentUser);
        if (serviceDomains.Any())
        {
            var allowedServiceIds = await GetAllowedServiceIdsAsync(serviceDomains);
            if (!allowedServiceIds.Contains(record.MedicalServiceId))
            {
                ModelState.AddModelError(nameof(record.MedicalServiceId), "شما فقط می‌توانید خدمات حوزه مجاز خودتان را ویرایش کنید.");
            }
        }

        var selectedService = await _context.MedicalServices.FindAsync(record.MedicalServiceId);
        ValidateAndNormalizeServiceRecord(record, selectedService);

        if (!ModelState.IsValid)
        {
            await FillViewBag(record.PatientId);
            return View(record);
        }

        var oldRecord = await _context.PatientServiceRecords.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (oldRecord != null)
        {
            record.CreatedBy = oldRecord.CreatedBy;
            record.CreatedAt = oldRecord.CreatedAt;
        }

        _context.PatientServiceRecords.Update(record);
        await _context.SaveChangesAsync();
        TempData["Success"] = "خدمت بیمار ویرایش شد";
        return serviceDomains.Any()
            ? RedirectToAction("MyWork", "PatientReferrals")
            : RedirectToAction("Details", "Patients", new { id = record.PatientId });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var record = await _context.PatientServiceRecords
            .Include(x => x.Patient)
            .Include(x => x.MedicalService)
            .Include(x => x.PatientReferral)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (record == null) return NotFound();
        if (!await CanAccessServiceRecordAsync(record)) return RedirectToAction("MyWork", "PatientReferrals");
        return View(record);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var record = await _context.PatientServiceRecords
            .Include(x => x.PatientReferral)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (record == null) return NotFound();
        if (!await CanAccessServiceRecordAsync(record)) return RedirectToAction("MyWork", "PatientReferrals");
        var patientId = record.PatientId;
        var isServiceUser = (await GetCurrentUserServiceDomainsAsync(User.FindFirstValue(ClaimTypes.Role), User.FindFirstValue("Username") ?? User.Identity?.Name)).Any();
        _context.PatientServiceRecords.Remove(record);
        await _context.SaveChangesAsync();
        TempData["Success"] = "خدمت حذف شد";
        return isServiceUser
            ? RedirectToAction("MyWork", "PatientReferrals")
            : RedirectToAction("Details", "Patients", new { id = patientId });
    }

    private void ValidateAndNormalizeServiceRecord(PatientServiceRecord record, MedicalService? service)
    {
        var isPrivateNurse = service?.Title?.Contains("پرستار خصوصی", StringComparison.OrdinalIgnoreCase) == true;

        record.ServiceProviderName = string.IsNullOrWhiteSpace(record.ServiceProviderName) ? null : record.ServiceProviderName.Trim();
        record.ServiceLocation = string.IsNullOrWhiteSpace(record.ServiceLocation) ? null : record.ServiceLocation.Trim();
        record.ServiceLocationOther = string.IsNullOrWhiteSpace(record.ServiceLocationOther) ? null : record.ServiceLocationOther.Trim();

        if (string.IsNullOrWhiteSpace(record.ServiceLocation))
            ModelState.AddModelError(nameof(record.ServiceLocation), "محل انجام خدمت را انتخاب کنید.");

        if (record.ServiceLocation == "سایر" && string.IsNullOrWhiteSpace(record.ServiceLocationOther))
            ModelState.AddModelError(nameof(record.ServiceLocationOther), "برای محل خدمت «سایر»، توضیح محل را وارد کنید.");

        if (record.ServiceLocation != "سایر")
            record.ServiceLocationOther = null;

        if (isPrivateNurse)
        {
            record.PrivateNurseName = string.IsNullOrWhiteSpace(record.PrivateNurseName) ? null : record.PrivateNurseName.Trim();
            if (string.IsNullOrWhiteSpace(record.PrivateNurseName))
                ModelState.AddModelError(nameof(record.PrivateNurseName), "نام پرستار خصوصی الزامی است.");

            // برای پرستار خصوصی، نام پرستار در تمام گزارش‌ها به عنوان ارائه‌دهنده خدمت نمایش داده می‌شود.
            record.ServiceProviderName = record.PrivateNurseName;

            record.PrivateNurseMobile = null;
            record.PrivateNurseShift = null;
            record.PrivateNurseStartDate = null;
            record.PrivateNurseEndDate = null;
            record.PrivateNurseAgreedAmount = null;
            return;
        }

        record.PrivateNurseName = null;
        record.PrivateNurseMobile = null;
        record.PrivateNurseShift = null;
        record.PrivateNurseStartDate = null;
        record.PrivateNurseEndDate = null;
        record.PrivateNurseAgreedAmount = null;
    }

    private static List<DateTime> BuildRecurringSessionDates(PatientServiceRecord record)
    {
        var pattern = string.IsNullOrWhiteSpace(record.RecurrencePattern) ? "روزانه" : record.RecurrencePattern.Trim();
        var intervalDays = pattern switch
        {
            "یک روز در میان" => 2,
            "هفتگی" => 7,
            _ => 1
        };

        var time = record.ServiceDate.TimeOfDay;
        var start = (record.RecurrenceStartDate ?? record.ServiceDate).Date.Add(time);
        var end = record.RecurrenceEndDate.HasValue ? record.RecurrenceEndDate.Value.Date.Add(time) : (DateTime?)null;
        var maxCount = record.RecurrenceCount.GetValueOrDefault();

        if (maxCount <= 0 && !end.HasValue)
            return new List<DateTime>();

        var dates = new List<DateTime>();
        var current = start;
        var safety = 0;
        while (safety++ < 400)
        {
            if (end.HasValue && current.Date > end.Value.Date)
                break;

            dates.Add(current);

            if (maxCount > 0 && dates.Count >= maxCount)
                break;

            current = current.AddDays(intervalDays);
        }

        return dates;
    }

    private async Task FillIndexFilters(IReadOnlyList<string> serviceDomains, int? selectedServiceId, string? selectedStatus, string? selectedCreatedBy)
    {
        var servicesQuery = _context.MedicalServices.Where(x => x.IsActive);
        if (serviceDomains.Any())
        {
            var allowedServiceIds = await GetAllowedServiceIdsAsync(serviceDomains);
            servicesQuery = servicesQuery.Where(x => allowedServiceIds.Contains(x.Id));
        }

        ViewBag.ServiceFilter = new SelectList(await servicesQuery.OrderBy(x => x.Title).ToListAsync(), "Id", "Title", selectedServiceId);
        ViewBag.StatusFilter = new SelectList(new[] { "در انتظار انجام", "در حال انجام", "انجام شده", "لغو شده", "نیازمند فالواپ" }, selectedStatus);

        var users = await _context.PatientServiceRecords
            .Where(x => x.CreatedBy != null && x.CreatedBy != "")
            .Select(x => x.CreatedBy!)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync();
        ViewBag.CreatedByFilter = new SelectList(users, selectedCreatedBy);
    }

    private async Task FillViewBag(int? patientId)
    {
        var currentRole = User.FindFirstValue(ClaimTypes.Role);
        var currentUser = User.Identity?.Name;
        var currentUsername = User.FindFirstValue("Username");
        var serviceDomains = await GetCurrentUserServiceDomainsAsync(currentRole, currentUsername ?? currentUser);

        ViewBag.Patient = patientId.HasValue && patientId.Value > 0
            ? await _context.Patients.FindAsync(patientId.Value)
            : null;

        // کاربران خدماتی مجازند برای همه بیماران خدمت ثبت کنند؛ محدودیت فقط روی نوع خدمت مجاز اعمال می‌شود.
        var patientsQuery = _context.Patients.AsQueryable();

        // در ثبت خدمت، کاربران خدماتی هم باید بتوانند بین همه بیماران جستجو کنند.
        // قبلاً فقط ۵۰۰ بیمار آخر داخل لیست می‌آمد و به همین دلیل بعضی بیماران دیده نمی‌شدند.
        ViewBag.Patients = new SelectList(
            await patientsQuery
                .OrderBy(x => x.LastName)
                .ThenBy(x => x.FirstName)
                .ThenByDescending(x => x.CreatedAt)
                .ToListAsync(),
            "Id",
            "FullNameWithNationalCode",
            patientId);

        var servicesQuery = _context.MedicalServices.Where(x => x.IsActive);
        if (serviceDomains.Any())
        {
            var allowedServiceIds = await GetAllowedServiceIdsAsync(serviceDomains);
            servicesQuery = servicesQuery.Where(x => allowedServiceIds.Contains(x.Id));
        }
        ViewBag.Services = new SelectList(await servicesQuery.OrderBy(x => x.Title).ToListAsync(), "Id", "Title");
        ViewBag.Statuses = new SelectList(new[] { "در انتظار انجام", "در حال انجام", "انجام شده", "لغو شده", "نیازمند فالواپ" });
    }

    private async Task<IReadOnlyList<string>> GetCurrentUserServiceDomainsAsync(string? role, string? username)
    {
        var domains = new List<string>();

        var domainsClaim = User.FindFirstValue("ServiceDomains");
        if (!string.IsNullOrWhiteSpace(domainsClaim))
            domains.AddRange(domainsClaim.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

        if (!domains.Any() && !string.IsNullOrWhiteSpace(username))
        {
            var user = await _context.AppUsers.AsNoTracking().FirstOrDefaultAsync(x => x.Username == username || x.FullName == username);
            if (user != null && !string.IsNullOrWhiteSpace(user.ServiceDomains))
            {
                domains.AddRange(user.ServiceDomains.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            }
        }

        if (!domains.Any())
            domains.AddRange(AppRole.DefaultServiceDomainsForRole(role));

        return domains.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private async Task<List<int>> GetAllowedServiceIdsAsync(IEnumerable<string> serviceDomains)
    {
        var domains = serviceDomains.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (!domains.Any()) return new List<int>();

        var services = await _context.MedicalServices.AsNoTracking().Where(x => x.IsActive).ToListAsync();
        return services
            .Where(service => domains.Any(domain =>
                service.Title.Contains(domain, StringComparison.OrdinalIgnoreCase)
                || (!string.IsNullOrWhiteSpace(service.Description) && service.Description.Contains(domain, StringComparison.OrdinalIgnoreCase))))
            .Select(x => x.Id)
            .ToList();
    }


    private async Task<bool> CanAccessServiceRecordAsync(PatientServiceRecord record)
    {
        var currentRole = User.FindFirstValue(ClaimTypes.Role);
        var currentUser = User.Identity?.Name;
        var currentUsername = User.FindFirstValue("Username");
        var serviceDomains = await GetCurrentUserServiceDomainsAsync(currentRole, currentUsername ?? currentUser);
        if (!serviceDomains.Any()) return true;

        var allowedServiceIds = await GetAllowedServiceIdsAsync(serviceDomains);
        if (!allowedServiceIds.Contains(record.MedicalServiceId)) return false;

        var currentUserId = GetCurrentUserId();
        return record.CreatedBy == currentUser
            || (record.PatientReferral != null && record.PatientReferral.AssignedToUserId == currentUserId);
    }

    private static bool ContainsIgnoreCase(string? source, string? value) =>
        !string.IsNullOrWhiteSpace(source)
        && !string.IsNullOrWhiteSpace(value)
        && source.Contains(value, StringComparison.OrdinalIgnoreCase);

    private int? GetCurrentUserId()
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userIdText, out var userId) ? userId : null;
    }

    private async Task<bool> IsPatientInCurrentServiceScopeAsync(int patientId, IReadOnlyList<string> serviceDomains)
    {
        if (!serviceDomains.Any()) return true;

        var currentUserId = GetCurrentUserId();
        var currentUser = User.Identity?.Name;
        var allowedServiceIds = await GetAllowedServiceIdsAsync(serviceDomains);

        var referralCandidates = await _context.PatientReferrals.AsNoTracking()
            .Where(r => r.PatientId == patientId && r.AssignedToUserId == currentUserId)
            .Select(r => new { r.ReferralType, r.DestinationUnit })
            .ToListAsync();
        if (referralCandidates.Any(r => serviceDomains.Any(d => ContainsIgnoreCase(r.ReferralType, d) || ContainsIgnoreCase(r.DestinationUnit, d))))
            return true;

        return await _context.PatientServiceRecords.AnyAsync(r =>
            r.PatientId == patientId
            && allowedServiceIds.Contains(r.MedicalServiceId)
            && (r.CreatedBy == currentUser || (r.PatientReferral != null && r.PatientReferral.AssignedToUserId == currentUserId)));
    }

    private static DateTime? TryParseDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        var normalized = ToEnglishDigits(value.Trim())
            .Replace('-', '/')
            .Replace('.', '/');

        var parts = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 3
            && int.TryParse(parts[0], out var year)
            && int.TryParse(parts[1], out var month)
            && int.TryParse(parts[2], out var day))
        {
            try
            {
                if (year >= 1300 && year <= 1500)
                {
                    var pc = new PersianCalendar();
                    return pc.ToDateTime(year, month, day, 0, 0, 0, 0);
                }

                return new DateTime(year, month, day);
            }
            catch
            {
                return null;
            }
        }

        if (DateTime.TryParse(normalized, CultureInfo.InvariantCulture, DateTimeStyles.None, out var gregorianDate))
            return gregorianDate;

        return null;
    }

    private static string ToEnglishDigits(string text)
    {
        var fa = "۰۱۲۳۴۵۶۷۸۹";
        var ar = "٠١٢٣٤٥٦٧٨٩";
        for (var i = 0; i < 10; i++)
        {
            text = text.Replace(fa[i], (char)('0' + i)).Replace(ar[i], (char)('0' + i));
        }
        return text;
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
