using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Helpers;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

public class PatientHospitalizationsController : Controller
{
    private readonly AppDbContext _context;
    public PatientHospitalizationsController(AppDbContext context) => _context = context;

    public async Task<IActionResult> Index(
        string? q,
        string? hospitalName,
        string? wardName,
        int? doctorId,
        string? status,
        DateTime? admissionFrom,
        DateTime? admissionTo,
        DateTime? dischargeFrom,
        DateTime? dischargeTo,
        bool? isIpd,
        string? sortBy,
        string? sortDir,
        int page = 1,
        int pageSize = PagingExtensions.DefaultPageSize)
    {
        var query = _context.PatientHospitalizations
            .Include(x => x.Patient)
            .Include(x => x.Doctor)
            .Include(x => x.Referrer)
            .AsQueryable();

        var hospitalScopes = GetCurrentHospitalScopes();
        if (hospitalScopes.Any())
        {
            if (!string.IsNullOrWhiteSpace(hospitalName) && !hospitalScopes.Contains(hospitalName))
                hospitalName = null;

            query = query.Where(x => hospitalScopes.Contains(x.HospitalName));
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
                    (x.Patient.NationalCode != null && x.Patient.NationalCode.Contains(term)))) ||
                (x.HospitalName != null && x.HospitalName.Contains(term)) ||
                (x.WardName != null && x.WardName.Contains(term)) ||
                (x.Reason != null && x.Reason.Contains(term)) ||
                (x.FinalDiagnosis != null && x.FinalDiagnosis.Contains(term)) ||
                (x.EntrySource != null && x.EntrySource.Contains(term)) ||
                (x.Referrer != null && x.Referrer.FullName.Contains(term)) ||
                (x.ReferrerDescription != null && x.ReferrerDescription.Contains(term)) ||
                (x.Description != null && x.Description.Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(hospitalName))
            query = query.Where(x => x.HospitalName == hospitalName);

        if (!string.IsNullOrWhiteSpace(wardName))
        {
            if (wardName == "بخش نامشخص")
                query = query.Where(x => string.IsNullOrWhiteSpace(x.WardName));
            else
                query = query.Where(x => x.WardName == wardName);
        }

        if (doctorId.HasValue)
            query = query.Where(x => x.DoctorId == doctorId.Value);

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (status == "فعال")
                query = query.Where(x => x.DischargeDate == null || x.Status == "در حال بستری");
            else if (status == "ترخیص شده")
                query = query.Where(x => x.DischargeDate != null || x.Status == "ترخیص شده");
            else
                query = query.Where(x => x.Status == status);
        }

        if (admissionFrom.HasValue)
            query = query.Where(x => x.AdmissionDate.HasValue && x.AdmissionDate.Value.Date >= admissionFrom.Value.Date);

        if (admissionTo.HasValue)
            query = query.Where(x => x.AdmissionDate.HasValue && x.AdmissionDate.Value.Date <= admissionTo.Value.Date);

        if (dischargeFrom.HasValue)
            query = query.Where(x => x.DischargeDate.HasValue && x.DischargeDate.Value.Date >= dischargeFrom.Value.Date);

        if (dischargeTo.HasValue)
            query = query.Where(x => x.DischargeDate.HasValue && x.DischargeDate.Value.Date <= dischargeTo.Value.Date);

        if (isIpd.HasValue)
            query = query.Where(x => x.Patient != null && x.Patient.IsIPD == isIpd.Value);

        sortBy = NormalizeSortBy(sortBy);
        sortDir = NormalizeSortDir(sortDir);

        var items = await ApplyHospitalizationSort(query, sortBy, sortDir)
            .ToPagedResultAsync(page, pageSize);

        ViewBag.Query = q;
        ViewBag.HospitalName = hospitalName;
        ViewBag.WardName = wardName;
        ViewBag.DoctorId = doctorId;
        ViewBag.Status = status;
        ViewBag.AdmissionFrom = admissionFrom;
        ViewBag.AdmissionTo = admissionTo;
        ViewBag.DischargeFrom = dischargeFrom;
        ViewBag.DischargeTo = dischargeTo;
        ViewBag.IsIPD = isIpd;
        ViewBag.SortBy = sortBy;
        ViewBag.SortDir = sortDir;

        ViewBag.Hospitals = new SelectList(await GetScopedHospitalOptions(), hospitalName);
        ViewBag.Departments = new SelectList(string.IsNullOrWhiteSpace(hospitalName) ? await GetAllHospitalDepartments() : await GetHospitalDepartments(hospitalName), wardName);
        ViewBag.Doctors = new SelectList(await _context.Doctors.Where(x => x.IsActive).OrderBy(x => x.FullName).ToListAsync(), "Id", "FullNameWithNationalCode", doctorId);
        ViewBag.Statuses = new SelectList(new List<string> { "فعال", "در حال بستری", "ترخیص شده", "انتقال به بیمارستان دیگر", "فوت شده" }, status);

        return View(items);
    }


    private static string NormalizeSortBy(string? sortBy)
    {
        sortBy = (sortBy ?? string.Empty).Trim().ToLowerInvariant();
        return sortBy switch
        {
            "patient" => "patient",
            "hospital" => "hospital",
            "ward" => "ward",
            "doctor" => "doctor",
            "admission" => "admission",
            "discharge" => "discharge",
            "status" => "status",
            _ => "admission"
        };
    }

    private static string NormalizeSortDir(string? sortDir)
    {
        sortDir = (sortDir ?? string.Empty).Trim().ToLowerInvariant();
        return sortDir == "asc" ? "asc" : "desc";
    }

    private static IQueryable<PatientHospitalization> ApplyHospitalizationSort(
        IQueryable<PatientHospitalization> query,
        string sortBy,
        string sortDir)
    {
        var desc = sortDir == "desc";

        return sortBy switch
        {
            "patient" => desc
                ? query.OrderByDescending(x => x.Patient != null ? x.Patient.LastName : string.Empty)
                    .ThenByDescending(x => x.Patient != null ? x.Patient.FirstName : string.Empty)
                    .ThenByDescending(x => x.AdmissionDate ?? x.CreatedAt)
                : query.OrderBy(x => x.Patient != null ? x.Patient.LastName : string.Empty)
                    .ThenBy(x => x.Patient != null ? x.Patient.FirstName : string.Empty)
                    .ThenByDescending(x => x.AdmissionDate ?? x.CreatedAt),

            "hospital" => desc
                ? query.OrderByDescending(x => x.HospitalName ?? string.Empty)
                    .ThenBy(x => x.WardName ?? string.Empty)
                    .ThenByDescending(x => x.AdmissionDate ?? x.CreatedAt)
                : query.OrderBy(x => x.HospitalName ?? string.Empty)
                    .ThenBy(x => x.WardName ?? string.Empty)
                    .ThenByDescending(x => x.AdmissionDate ?? x.CreatedAt),

            "ward" => desc
                ? query.OrderByDescending(x => x.WardName ?? string.Empty)
                    .ThenBy(x => x.HospitalName ?? string.Empty)
                    .ThenByDescending(x => x.AdmissionDate ?? x.CreatedAt)
                : query.OrderBy(x => x.WardName ?? string.Empty)
                    .ThenBy(x => x.HospitalName ?? string.Empty)
                    .ThenByDescending(x => x.AdmissionDate ?? x.CreatedAt),

            "doctor" => desc
                ? query.OrderByDescending(x => x.Doctor != null ? x.Doctor.FullName : string.Empty)
                    .ThenByDescending(x => x.AdmissionDate ?? x.CreatedAt)
                : query.OrderBy(x => x.Doctor != null ? x.Doctor.FullName : string.Empty)
                    .ThenByDescending(x => x.AdmissionDate ?? x.CreatedAt),

            "discharge" => desc
                ? query.OrderByDescending(x => x.DischargeDate)
                    .ThenByDescending(x => x.AdmissionDate ?? x.CreatedAt)
                : query.OrderBy(x => x.DischargeDate)
                    .ThenByDescending(x => x.AdmissionDate ?? x.CreatedAt),

            "status" => desc
                ? query.OrderByDescending(x => x.Status ?? string.Empty)
                    .ThenByDescending(x => x.AdmissionDate ?? x.CreatedAt)
                : query.OrderBy(x => x.Status ?? string.Empty)
                    .ThenByDescending(x => x.AdmissionDate ?? x.CreatedAt),

            _ => desc
                ? query.OrderByDescending(x => x.AdmissionDate ?? x.CreatedAt)
                    .ThenByDescending(x => x.Id)
                : query.OrderBy(x => x.AdmissionDate ?? x.CreatedAt)
                    .ThenBy(x => x.Id)
        };
    }

    public async Task<IActionResult> Create(int? patientId, string? returnUrl = null)
    {
        var patient = patientId.HasValue ? await _context.Patients.FindAsync(patientId.Value) : null;
        var model = new PatientHospitalization
        {
            PatientId = patientId ?? 0,
            AdmissionDate = DateTime.Today,
            Status = "در حال بستری",
            HospitalName = GetCurrentHospitalScopes().Count == 1 ? GetCurrentHospitalScopes()[0] : string.Empty,
            ReferrerId = patient?.ReferrerId,
            EntrySource = string.IsNullOrWhiteSpace(patient?.EntrySource) ? "تماس مستقیم" : patient.EntrySource
        };
        ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index));
        await FillLists(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        PatientHospitalization hospitalization,
        bool createDischargeFollowUp,
        int? dischargeFollowUpDays,
        int? dischargeFollowUpAssignedToUserId,
        string? dischargeFollowUpSubject,
        string? returnUrl = null)
    {
        if (!ApplyHospitalScopeForWrite(hospitalization))
            ModelState.AddModelError(nameof(hospitalization.HospitalName), "شما فقط مجاز به ثبت اطلاعات بیمارستان تعیین‌شده برای حساب کاربری خود هستید.");

        if (!ModelState.IsValid)
        {
            ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index));
            await FillLists(hospitalization);
            return View(hospitalization);
        }

        NormalizeDischargeFields(hospitalization);
        hospitalization.EntrySource = string.IsNullOrWhiteSpace(hospitalization.EntrySource) ? null : hospitalization.EntrySource.Trim();
        hospitalization.CreatedAt = DateTime.Now;
        _context.Add(hospitalization);
        await _context.SaveChangesAsync();

        if (ShouldCreateDischargeFollowUp(hospitalization, createDischargeFollowUp))
        {
            await CreateDischargeFollowUpAsync(
                hospitalization,
                dischargeFollowUpDays,
                dischargeFollowUpAssignedToUserId,
                dischargeFollowUpSubject);
        }

        TempData["Success"] = createDischargeFollowUp && hospitalization.DischargeDate.HasValue
            ? "سابقه بستری ثبت شد و فالواپ بعد از ترخیص ساخته شد"
            : "سابقه بستری با موفقیت ثبت شد";
        if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction("Details", "Patients", new { id = hospitalization.PatientId });
    }

    public async Task<IActionResult> Edit(int id, string? returnUrl = null)
    {
        var item = await _context.PatientHospitalizations.FindAsync(id);
        if (item == null) return NotFound();
        if (!CanAccessHospitalization(item)) return Forbid();
        ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index));
        await FillLists(item);
        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        PatientHospitalization hospitalization,
        bool createDischargeFollowUp,
        int? dischargeFollowUpDays,
        int? dischargeFollowUpAssignedToUserId,
        string? dischargeFollowUpSubject,
        string? returnUrl = null)
    {
        if (id != hospitalization.Id) return NotFound();
        if (!ApplyHospitalScopeForWrite(hospitalization))
            ModelState.AddModelError(nameof(hospitalization.HospitalName), "شما فقط مجاز به ثبت اطلاعات بیمارستان تعیین‌شده برای حساب کاربری خود هستید.");

        if (!ModelState.IsValid)
        {
            ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index));
            await FillLists(hospitalization);
            return View(hospitalization);
        }

        NormalizeDischargeFields(hospitalization);
        hospitalization.EntrySource = string.IsNullOrWhiteSpace(hospitalization.EntrySource) ? null : hospitalization.EntrySource.Trim();
        _context.Update(hospitalization);
        await _context.SaveChangesAsync();

        if (ShouldCreateDischargeFollowUp(hospitalization, createDischargeFollowUp))
        {
            await CreateDischargeFollowUpAsync(
                hospitalization,
                dischargeFollowUpDays,
                dischargeFollowUpAssignedToUserId,
                dischargeFollowUpSubject);
        }

        TempData["Success"] = createDischargeFollowUp && hospitalization.DischargeDate.HasValue
            ? "سابقه بستری ویرایش شد و فالواپ بعد از ترخیص ساخته شد"
            : "سابقه بستری ویرایش شد";
        if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction("Details", "Patients", new { id = hospitalization.PatientId });
    }

    public async Task<IActionResult> Delete(int id, string? returnUrl = null)
    {
        var item = await _context.PatientHospitalizations
            .Include(x => x.Patient)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return NotFound();
        ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index));
        return View(item);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, string? returnUrl = null)
    {
        var item = await _context.PatientHospitalizations.FindAsync(id);
        if (item == null) return NotFound();
        if (!CanAccessHospitalization(item)) return Forbid();

        var patientId = item.PatientId;
        _context.PatientHospitalizations.Remove(item);
        await _context.SaveChangesAsync();
        TempData["Success"] = "سابقه بستری حذف شد";
        if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction("Details", "Patients", new { id = patientId });
    }


    public async Task<IActionResult> Report(string? hospitalName, string? wardName, int? doctorId, string? status, DateTime? fromDate, DateTime? toDate)
    {
        var query = _context.PatientHospitalizations
            .Include(x => x.Patient)
            .Include(x => x.Doctor)
            .Include(x => x.Referrer)
            .AsQueryable();

        var hospitalScopes = GetCurrentHospitalScopes();
        if (hospitalScopes.Any())
        {
            if (!string.IsNullOrWhiteSpace(hospitalName) && !hospitalScopes.Contains(hospitalName))
                hospitalName = null;
            query = query.Where(x => hospitalScopes.Contains(x.HospitalName));
        }

        if (!string.IsNullOrWhiteSpace(hospitalName))
            query = query.Where(x => x.HospitalName == hospitalName);

        if (!string.IsNullOrWhiteSpace(wardName))
        {
            if (wardName == "بخش نامشخص")
                query = query.Where(x => string.IsNullOrWhiteSpace(x.WardName));
            else
                query = query.Where(x => x.WardName == wardName);
        }

        if (doctorId.HasValue)
            query = query.Where(x => x.DoctorId == doctorId.Value);

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (status == "فعال")
                query = query.Where(x => x.DischargeDate == null || x.Status == "در حال بستری");
            else if (status == "ترخیص شده")
                query = query.Where(x => x.DischargeDate != null || x.Status == "ترخیص شده");
            else
                query = query.Where(x => x.Status == status);
        }
        else
        {
            // گزارش مدیریتی پیش‌فرض روی بستری‌های فعال تمرکز دارد.
            query = query.Where(x => x.DischargeDate == null || x.Status == "در حال بستری");
        }

        if (fromDate.HasValue)
            query = query.Where(x => (x.AdmissionDate ?? x.CreatedAt) >= fromDate.Value.Date);

        if (toDate.HasValue)
            query = query.Where(x => (x.AdmissionDate ?? x.CreatedAt) < toDate.Value.Date.AddDays(1));

        var items = await query
            .OrderBy(x => x.HospitalName)
            .ThenBy(x => x.WardName)
            .ThenByDescending(x => x.AdmissionDate ?? x.CreatedAt)
            .ToListAsync();

        var model = new HospitalizationReportViewModel
        {
            HospitalName = hospitalName,
            WardName = wardName,
            DoctorId = doctorId,
            Status = status ?? "فعال",
            FromDate = fromDate,
            ToDate = toDate,
            Items = items,
            ByHospital = items
                .GroupBy(x => x.HospitalName)
                .Select(g => new HospitalizationGroupCount { Title = g.Key, Count = g.Select(x => x.PatientId).Distinct().Count() })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.Title)
                .ToList(),
            ByHospitalDepartment = items
                .GroupBy(x => new { x.HospitalName, WardName = string.IsNullOrWhiteSpace(x.WardName) ? "بدون بخش" : x.WardName })
                .Select(g => new HospitalizationDepartmentCount { HospitalName = g.Key.HospitalName, WardName = g.Key.WardName, Count = g.Select(x => x.PatientId).Distinct().Count() })
                .OrderBy(x => x.HospitalName)
                .ThenByDescending(x => x.Count)
                .ToList(),
            ByDoctor = items
                .GroupBy(x => new { x.DoctorId, DoctorName = x.Doctor != null ? x.Doctor.FullName : "پزشک نامشخص" })
                .Select(g => new HospitalizationDoctorCount { DoctorId = g.Key.DoctorId, DoctorName = g.Key.DoctorName, Count = g.Select(x => x.PatientId).Distinct().Count() })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.DoctorName)
                .ToList()
        };

        ViewBag.Hospitals = new SelectList(await GetScopedHospitalOptions(), hospitalName);
        ViewBag.Departments = new SelectList(string.IsNullOrWhiteSpace(hospitalName) ? new List<string>() : await GetHospitalDepartments(hospitalName), wardName);
        ViewBag.Doctors = new SelectList(await _context.Doctors.Where(x => x.IsActive).OrderBy(x => x.FullName).ToListAsync(), "Id", "FullNameWithNationalCode", doctorId);
        ViewBag.Statuses = new SelectList(new List<string> { "فعال", "در حال بستری", "ترخیص شده", "انتقال به بیمارستان دیگر", "فوت شده" }, model.Status);

        return View(model);
    }


    [HttpGet]
    public async Task<IActionResult> GetDepartments(string hospitalName)
    {
        if (string.IsNullOrWhiteSpace(hospitalName))
            return Json(Array.Empty<string>());

        hospitalName = hospitalName.Trim();
        var hospitalScopes = GetCurrentHospitalScopes();
        if (hospitalScopes.Any() && !hospitalScopes.Contains(hospitalName))
            return Json(Array.Empty<string>());

        var hospital = await _context.SettingOptions
            .FirstOrDefaultAsync(x => x.GroupKey == "Hospitals" && (x.Value == hospitalName || x.Title == hospitalName));

        if (hospital == null)
            return Json(Array.Empty<string>());

        var departments = await _context.HospitalDepartments
            .Where(x => x.HospitalOptionId == hospital.Id && x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Title)
            .Select(x => x.Title)
            .ToListAsync();

        return Json(departments);
    }

    private bool RequiresDischargeDate(string? status)
    {
        return !string.IsNullOrWhiteSpace(status) && status.Trim() != "در حال بستری";
    }

    private bool IsDischargedStatus(string? status)
    {
        // تاریخ ترخیص برای همه وضعیت‌ها به‌جز «در حال بستری» ثبت می‌شود.
        return RequiresDischargeDate(status);
    }

    private void NormalizeDischargeFields(PatientHospitalization hospitalization)
    {
        if (!RequiresDischargeDate(hospitalization.Status))
        {
            hospitalization.DischargeDate = null;
            return;
        }

        if (!hospitalization.DischargeDate.HasValue)
        {
            hospitalization.DischargeDate = DateTime.Today;
        }
    }

    private bool ShouldCreateDischargeFollowUp(PatientHospitalization hospitalization, bool createDischargeFollowUp)
    {
        if (!createDischargeFollowUp) return false;
        if (!hospitalization.DischargeDate.HasValue) return false;
        return RequiresDischargeDate(hospitalization.Status);
    }

    private async Task CreateDischargeFollowUpAsync(
        PatientHospitalization hospitalization,
        int? dischargeFollowUpDays,
        int? dischargeFollowUpAssignedToUserId,
        string? dischargeFollowUpSubject)
    {
        var days = dischargeFollowUpDays.GetValueOrDefault(await GetDefaultDischargeFollowUpDays());
        if (days < 0) days = 0;

        var subject = string.IsNullOrWhiteSpace(dischargeFollowUpSubject)
            ? BuildDischargeFollowUpSubject(days)
            : dischargeFollowUpSubject.Trim();

        var marker = $"بستری #{hospitalization.Id}";
        var dueDate = hospitalization.DischargeDate.Value.Date.AddDays(days);
        var description = $"فالواپ خودکار بعد از ترخیص - {marker} - بیمارستان: {hospitalization.HospitalName} - بخش: {hospitalization.WardName}";

        var existingFollowUp = await _context.FollowUps
            .FirstOrDefaultAsync(x =>
                x.PatientId == hospitalization.PatientId &&
                x.Description != null &&
                x.Description.Contains(marker));

        if (existingFollowUp == null)
        {
            var followUp = new FollowUp
            {
                PatientId = hospitalization.PatientId,
                FollowUpDate = dueDate,
                Subject = subject,
                AssignedToUserId = dischargeFollowUpAssignedToUserId,
                Status = "در انتظار انجام",
                Description = description,
                CreatedAt = DateTime.Now
            };

            _context.FollowUps.Add(followUp);
        }
        else
        {
            // در ویرایش بستری، اگر مسئول/تاریخ/عنوان فالواپ بعد از ترخیص تغییر کرد، همان رکورد قبلی به‌روزرسانی می‌شود
            // تا برای یک بستری فالواپ تکراری ساخته نشود.
            existingFollowUp.FollowUpDate = dueDate;
            existingFollowUp.Subject = subject;
            existingFollowUp.AssignedToUserId = dischargeFollowUpAssignedToUserId;
            existingFollowUp.Description = description;

            if (existingFollowUp.Status == "لغو شد")
                existingFollowUp.Status = "در انتظار انجام";
        }

        await _context.SaveChangesAsync();
    }

    private string BuildDischargeFollowUpSubject(int days)
    {
        return days switch
        {
            0 => "فالواپ روز ترخیص",
            1 => "یک روز بعد از ترخیص",
            2 => "دو روز بعد از ترخیص",
            3 => "۳ روز بعد از ترخیص",
            7 => "یک هفته بعد از ترخیص",
            14 => "دو هفته بعد از ترخیص",
            30 => "یک ماه بعد از ترخیص",
            _ => $"{days} روز بعد از ترخیص"
        };
    }

    private async Task<int> GetDefaultDischargeFollowUpDays()
    {
        var value = await _context.SettingOptions
            .Where(x => x.GroupKey == "FollowUpSettings" && x.IsActive && (x.Title == "تعداد روز پیش‌فرض فالواپ بعد از ترخیص" || x.Value == "DefaultDischargeFollowUpDays"))
            .OrderBy(x => x.SortOrder)
            .Select(x => x.Value)
            .FirstOrDefaultAsync();

        return int.TryParse(value, out var days) && days >= 0 ? days : 3;
    }

    private async Task FillLists(PatientHospitalization? current = null)
    {
        var hospitalScopes = GetCurrentHospitalScopes();
        var patientQuery = _context.Patients.AsQueryable();
        if (hospitalScopes.Any())
        {
            var currentUserId = GetCurrentUserId();
            patientQuery = patientQuery.Where(x =>
                !x.Hospitalizations.Any()
                || x.Hospitalizations.Any(h => hospitalScopes.Contains(h.HospitalName))
                || (currentUserId.HasValue && x.ActivityLogs.Any(log => log.AppUserId == currentUserId.Value && log.ActionType.Contains("ثبت"))));
            if (current != null && string.IsNullOrWhiteSpace(current.HospitalName) && hospitalScopes.Count == 1) current.HospitalName = hospitalScopes[0];
        }
        ViewBag.Patients = new SelectList(await patientQuery.OrderBy(x => x.LastName).ToListAsync(), "Id", "FullNameWithNationalCode", current?.PatientId);
        ViewBag.Doctors = new SelectList(await _context.Doctors.Where(x => x.IsActive).OrderBy(x => x.FullName).ToListAsync(), "Id", "FullNameWithNationalCode", current?.DoctorId);
        ViewBag.Referrers = new SelectList(await _context.Referrers.Where(x => x.IsActive).OrderBy(x => x.FullName).ToListAsync(), "Id", "FullNameWithNationalCode", current?.ReferrerId);
        ViewBag.EntrySources = new SelectList(await GetOptions("EntrySources", "شخص", "وب‌سایت", "اینستاگرام", "گوگل", "تبلیغات", "تماس مستقیم", "پزشک", "مرکز درمانی", "معرف داخلی", "سایر"), current?.EntrySource);
        var hospitals = await GetScopedHospitalOptions();
        ViewBag.Hospitals = new SelectList(hospitals, current?.HospitalName);
        ViewBag.Statuses = new SelectList(await GetOptions("HospitalizationStatuses", "در حال بستری", "ترخیص شده", "انتقال به بیمارستان دیگر", "فوت شده"), current?.Status);
        ViewBag.Departments = new SelectList(await GetHospitalDepartments(current?.HospitalName), current?.WardName);
        ViewBag.FollowUpUsers = new SelectList(await _context.AppUsers
            .Where(x => x.IsActive && (x.Role == AppRole.FollowUpExpert || x.Role == AppRole.CareCoordinator || x.Role == AppRole.TreatmentManager || x.Role == AppRole.Admin))
            .OrderBy(x => x.FullName)
            .ToListAsync(), "Id", "FullNameWithNationalCode");
        ViewBag.DefaultDischargeFollowUpDays = await GetDefaultDischargeFollowUpDays();
    }


    private async Task<List<string>> GetAllHospitalDepartments()
    {
        return await _context.HospitalDepartments
            .Where(x => x.IsActive)
            .Select(x => x.Title)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync();
    }

    private async Task<List<string>> GetHospitalDepartments(string? hospitalName)
    {
        if (string.IsNullOrWhiteSpace(hospitalName)) return new List<string>();

        var hospital = await _context.SettingOptions
            .FirstOrDefaultAsync(x => x.GroupKey == "Hospitals" && (x.Value == hospitalName || x.Title == hospitalName));

        if (hospital == null) return new List<string>();

        return await _context.HospitalDepartments
            .Where(x => x.HospitalOptionId == hospital.Id && x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Title)
            .Select(x => x.Title)
            .ToListAsync();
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

    private async Task<List<string>> GetScopedHospitalOptions()
    {
        var hospitals = await GetOptions("Hospitals", "عرفان نیایش", "عرفان سعادت", "پارسیان", "تهران", "هاشمی رفسنجانی");
        var scopes = GetCurrentHospitalScopes();
        return scopes.Any() ? hospitals.Where(x => scopes.Contains(x)).ToList() : hospitals;
    }

    private bool CanAccessHospitalization(PatientHospitalization hospitalization)
    {
        var hospitalScopes = GetCurrentHospitalScopes();
        return !hospitalScopes.Any() || hospitalScopes.Contains(hospitalization.HospitalName);
    }

    private bool ApplyHospitalScopeForWrite(PatientHospitalization hospitalization)
    {
        var hospitalScopes = GetCurrentHospitalScopes();
        if (!hospitalScopes.Any()) return true;
        if (string.IsNullOrWhiteSpace(hospitalization.HospitalName) && hospitalScopes.Count == 1)
        {
            hospitalization.HospitalName = hospitalScopes[0];
            return true;
        }
        return !string.IsNullOrWhiteSpace(hospitalization.HospitalName) && hospitalScopes.Contains(hospitalization.HospitalName);
    }

}

