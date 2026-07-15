using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Helpers;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

public class PatientsController : Controller
{
    private readonly AppDbContext _context;
    public PatientsController(AppDbContext context) => _context = context;

    public async Task<IActionResult> Index(string? q, string? path, string? status, bool? isIpd, string? hospitalizationStatus, string? hospitalName, string? completeness, string? archiveStatus, DateTime? fromDate, DateTime? toDate, string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        var query = _context.Patients
            .Include(x => x.Referrer)
            .Include(x => x.NavigatorUser)
            .Include(x => x.ArchivedByUser)
            .Include(x => x.Contacts)
            .Include(x => x.Hospitalizations).ThenInclude(h => h.Doctor)
            .Include(x => x.Referrals).ThenInclude(x => x.AssignedToUser)
            .AsQueryable();

        if (archiveStatus == "Archived")
            query = query.Where(x => x.IsArchived);
        else if (archiveStatus == "All")
            query = query.Where(x => true);
        else
            query = query.Where(x => !x.IsArchived);

        var hospitalScopes = GetCurrentHospitalScopes();
        var currentUserIdForScope = GetCurrentUserId();
        if (hospitalScopes.Any())
        {
            if (!string.IsNullOrWhiteSpace(hospitalName) && !hospitalScopes.Contains(hospitalName))
                hospitalName = null;

            query = query.Where(x =>
                x.Hospitalizations.Any(h => hospitalScopes.Contains(h.HospitalName))
                || (currentUserIdForScope.HasValue && x.ActivityLogs.Any(log => log.AppUserId == currentUserIdForScope.Value && log.ActionType.Contains("ثبت"))));
        }

        // کاربران خدماتی در مدیریت بیماران فقط بیمارانی را می‌بینند که خودشان ثبت کرده‌اند.
        // در ثبت خدمت، انتخاب بیمار جداگانه همچنان از بین همه بیماران انجام می‌شود.
        if (CurrentUserHasServiceDomains())
        {
            var accessibleUserIds = await GetCurrentAndRelatedServiceUserIdsAsync();
            var currentUsername = User.FindFirstValue("Username") ?? string.Empty;
            var currentFullName = User.FindFirstValue(ClaimTypes.Name) ?? User.Identity?.Name ?? string.Empty;
            var createdByAliases = new[] { currentUsername, currentFullName }
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .ToList();

            if (accessibleUserIds.Any() || createdByAliases.Any())
            {
                query = query.Where(x =>
                    (x.NavigatorUserId.HasValue && accessibleUserIds.Contains(x.NavigatorUserId.Value))
                    || x.ActivityLogs.Any(log => log.AppUserId.HasValue && accessibleUserIds.Contains(log.AppUserId.Value) && log.ActionType.Contains("ثبت"))
                    || x.ServiceRecords.Any(s => s.CreatedBy != null && createdByAliases.Contains(s.CreatedBy)));
            }
            else
            {
                query = query.Where(x => false);
            }
        }

        foreach (var term in SearchTextHelper.GetTerms(q))
        {
            query = query.Where(x =>
                x.FirstName.Contains(term) ||
                x.LastName.Contains(term) ||
                ((x.FirstName + " " + x.LastName).Contains(term)) ||
                ((x.LastName + " " + x.FirstName).Contains(term)) ||
                (x.Mobile != null && x.Mobile.Contains(term)) ||
                x.Contacts.Any(c => (c.FullName != null && c.FullName.Contains(term)) || (c.Mobile != null && c.Mobile.Contains(term)) || (c.Relationship != null && c.Relationship.Contains(term))) ||
                (x.NationalCode != null && x.NationalCode.Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(x => x.NavigationStatus == status);

        if (isIpd.HasValue)
            query = query.Where(x => x.IsIPD == isIpd.Value);

        if (!string.IsNullOrWhiteSpace(hospitalName))
            query = query.Where(x => x.Hospitalizations.Any(h => h.HospitalName == hospitalName));

        if (!string.IsNullOrWhiteSpace(hospitalizationStatus))
        {
            if (hospitalizationStatus == "فعال")
                query = query.Where(x => x.Hospitalizations.Any(h => h.DischargeDate == null || h.Status == "در حال بستری"));
            else if (hospitalizationStatus == "ترخیص شده")
                query = query.Where(x => x.Hospitalizations.Any(h => h.DischargeDate != null || h.Status == "ترخیص شده"));
            else if (hospitalizationStatus == "بدون بستری")
                query = query.Where(x => !x.Hospitalizations.Any());
        }

        if (fromDate.HasValue)
            query = query.Where(x => x.CreatedAt >= fromDate.Value.Date);

        if (toDate.HasValue)
            query = query.Where(x => x.CreatedAt < toDate.Value.Date.AddDays(1));

        if (!string.IsNullOrWhiteSpace(path))
            query = query.Where(x => x.Referrals.Any(r => r.ReferralType == path && r.Status != "انجام شد" && r.Status != "لغو شد"));

        var queryBeforeCompleteness = query;
        var missingMobileQuery = queryBeforeCompleteness.Where(x =>
            (x.Mobile == null || x.Mobile == "") &&
            !x.Contacts.Any(c => c.IsActive && c.Mobile != null && c.Mobile != ""));
        var missingNationalCodeQuery = queryBeforeCompleteness.Where(x => x.NationalCode == null || x.NationalCode == "");
        var missingWardQuery = queryBeforeCompleteness.Where(x =>
            !x.Hospitalizations.Any(h => h.WardName != null && h.WardName != ""));
        var missingReferrerQuery = queryBeforeCompleteness.Where(x =>
            x.ReferrerId == null && !x.Hospitalizations.Any(h => h.ReferrerId != null));
        var missingHistoryFileQuery = queryBeforeCompleteness.Where(x =>
            !x.Files.Any(f => f.FileCategory == "شرح حال"));
        var incompleteQuery = queryBeforeCompleteness.Where(x =>
            ((x.Mobile == null || x.Mobile == "") && !x.Contacts.Any(c => c.IsActive && c.Mobile != null && c.Mobile != ""))
            || x.NationalCode == null || x.NationalCode == ""
            || !x.Hospitalizations.Any(h => h.WardName != null && h.WardName != "")
            || (x.ReferrerId == null && !x.Hospitalizations.Any(h => h.ReferrerId != null)));

        ViewBag.IncompleteCount = await incompleteQuery.CountAsync();
        ViewBag.MissingMobileCount = await missingMobileQuery.CountAsync();
        ViewBag.MissingNationalCodeCount = await missingNationalCodeQuery.CountAsync();
        ViewBag.MissingWardCount = await missingWardQuery.CountAsync();
        ViewBag.MissingReferrerCount = await missingReferrerQuery.CountAsync();
        ViewBag.MissingHistoryFileCount = await missingHistoryFileQuery.CountAsync();
        ViewBag.MissingMobileAndNationalCodeCount = await queryBeforeCompleteness.CountAsync(x =>
            (x.Mobile == null || x.Mobile == "") &&
            !x.Contacts.Any(c => c.IsActive && c.Mobile != null && c.Mobile != "") &&
            (x.NationalCode == null || x.NationalCode == ""));

        if (!string.IsNullOrWhiteSpace(completeness))
        {
            if (completeness == "Incomplete")
                query = incompleteQuery;
            else if (completeness == "MissingMobile")
                query = missingMobileQuery;
            else if (completeness == "MissingNationalCode")
                query = missingNationalCodeQuery;
            else if (completeness == "MissingWard")
                query = missingWardQuery;
            else if (completeness == "MissingReferrer")
                query = missingReferrerQuery;
            else if (completeness == "MissingHistoryFile")
                query = missingHistoryFileQuery;
            else if (completeness == "MissingMobileAndNationalCode")
                query = query.Where(x =>
                    (x.Mobile == null || x.Mobile == "") &&
                    !x.Contacts.Any(c => c.IsActive && c.Mobile != null && c.Mobile != "") &&
                    (x.NationalCode == null || x.NationalCode == ""));
            else if (completeness == "Complete")
                query = query.Where(x =>
                    ((x.Mobile != null && x.Mobile != "") || x.Contacts.Any(c => c.IsActive && c.Mobile != null && c.Mobile != ""))
                    && x.NationalCode != null && x.NationalCode != ""
                    && x.Hospitalizations.Any(h => h.WardName != null && h.WardName != "")
                    && (x.ReferrerId != null || x.Hospitalizations.Any(h => h.ReferrerId != null)));
        }

        ViewBag.Search = q;
        ViewBag.Path = path;
        ViewBag.Status = status;
        ViewBag.IsIPD = isIpd;
        ViewBag.HospitalizationStatus = hospitalizationStatus;
        ViewBag.HospitalName = hospitalName;
        ViewBag.Completeness = completeness;
        ViewBag.ArchiveStatus = archiveStatus;
        ViewBag.ArchiveStatusOptions = new SelectList(new[]
        {
            new SelectListItem { Value = "Active", Text = "بیماران فعال" },
            new SelectListItem { Value = "Archived", Text = "بیماران بایگانی‌شده" },
            new SelectListItem { Value = "All", Text = "همه بیماران" }
        }, "Value", "Text", string.IsNullOrWhiteSpace(archiveStatus) ? "Active" : archiveStatus);
        ViewBag.FromDate = fromDate;
        ViewBag.ToDate = toDate;
        ViewBag.HospitalOptions = new SelectList(await GetScopedHospitalOptions(), hospitalName);
        var completeCount = await queryBeforeCompleteness.CountAsync(x =>
            ((x.Mobile != null && x.Mobile != "") || x.Contacts.Any(c => c.IsActive && c.Mobile != null && c.Mobile != ""))
            && x.NationalCode != null && x.NationalCode != ""
            && x.Hospitalizations.Any(h => h.WardName != null && h.WardName != "")
            && (x.ReferrerId != null || x.Hospitalizations.Any(h => h.ReferrerId != null)));

        ViewBag.CompletenessOptions = new SelectList(new[]
        {
            new SelectListItem { Value = "Incomplete", Text = $"⚠ پرونده‌های ناقص ({PersianDateHelper.ToPersianDigits(((int)ViewBag.IncompleteCount).ToString())})" },
            new SelectListItem { Value = "MissingMobile", Text = $"📱 فاقد شماره تماس ({PersianDateHelper.ToPersianDigits(((int)ViewBag.MissingMobileCount).ToString())})" },
            new SelectListItem { Value = "MissingNationalCode", Text = $"🆔 فاقد کد ملی ({PersianDateHelper.ToPersianDigits(((int)ViewBag.MissingNationalCodeCount).ToString())})" },
            new SelectListItem { Value = "MissingWard", Text = $"🏥 فاقد بخش ({PersianDateHelper.ToPersianDigits(((int)ViewBag.MissingWardCount).ToString())})" },
            new SelectListItem { Value = "MissingReferrer", Text = $"👤 فاقد معرف ({PersianDateHelper.ToPersianDigits(((int)ViewBag.MissingReferrerCount).ToString())})" },
            new SelectListItem { Value = "MissingHistoryFile", Text = $"📄 فاقد شرح حال ({PersianDateHelper.ToPersianDigits(((int)ViewBag.MissingHistoryFileCount).ToString())})" },
            new SelectListItem { Value = "MissingMobileAndNationalCode", Text = $"📱🆔 فاقد موبایل و کد ملی ({PersianDateHelper.ToPersianDigits(((int)ViewBag.MissingMobileAndNationalCodeCount).ToString())})" },
            new SelectListItem { Value = "Complete", Text = $"✅ پرونده‌های کامل ({PersianDateHelper.ToPersianDigits(completeCount.ToString())})" }
        }, "Value", "Text", completeness);
        ViewBag.HospitalizationStatuses = new SelectList(new[] { "فعال", "ترخیص شده", "بدون بستری" }, hospitalizationStatus);
        ViewBag.PathOptions = new SelectList(await GetOptions("ReferralTypes", "سونوگرافی", "CT Scan", "آزمایشگاه", "نمونه‌برداری", "فیزیوتراپی", "بستری", "هوم‌کر", "مراقبت در منزل", "ویزیت پزشک", "مشاوره"), path);
        ViewBag.StatusOptions = new SelectList(await GetOptions("NavigationStatuses", "جدید", "در حال راهبری", "نیازمند اقدام فوری", "در انتظار نتیجه", "در حال هوم‌کر", "ترخیص‌شده", "بسته شده"), status);

        var pagedPatients = await query
            .ApplyNikanSort(sortBy, sortDir, q => q.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id))
            .ToPagedResultAsync(page, pageSize);

        return View(pagedPatients);
    }

    public async Task<IActionResult> Details(int id, int? admissionId = null, string? returnUrl = null)
    {
        var patient = await _context.Patients
            .Include(x => x.Referrer)
            .Include(x => x.NavigatorUser)
            .Include(x => x.ArchivedByUser)
            .Include(x => x.Contacts)
            .Include(x => x.ReferrerPayments).ThenInclude(x => x.Referrer)
            .Include(x => x.ReferrerPayments).ThenInclude(x => x.CreatedByUser)
            .Include(x => x.ReferrerPayments).ThenInclude(x => x.PatientHospitalization)
            .Include(x => x.Files).ThenInclude(x => x.CreatedByUser)
            .Include(x => x.ActivityLogs).ThenInclude(x => x.AppUser)
            .Include(x => x.Appointments).ThenInclude(x => x.Doctor)
            .Include(x => x.Appointments).ThenInclude(x => x.MedicalService)
            .Include(x => x.FollowUps).ThenInclude(x => x.AssignedToUser)
            .Include(x => x.FollowUps).ThenInclude(x => x.ResultByUser)
            .Include(x => x.FollowUps).ThenInclude(x => x.PatientReferral)
            .Include(x => x.Hospitalizations).ThenInclude(x => x.Doctor)
            .Include(x => x.Hospitalizations).ThenInclude(x => x.Referrer)
            .Include(x => x.ServiceRecords).ThenInclude(x => x.MedicalService)
            .Include(x => x.MedicalHistory)
            .Include(x => x.LabTests)
            .Include(x => x.Referrals).ThenInclude(x => x.AssignedToUser)
            .Include(x => x.Referrals).ThenInclude(x => x.FollowUps).ThenInclude(x => x.AssignedToUser)
            .Include(x => x.HomeCarePlans).ThenInclude(x => x.ResponsibleUser)
            .Include(x => x.HomeCarePlans).ThenInclude(x => x.PatientReferral)
            .Include(x => x.HomeCarePlans).ThenInclude(x => x.Visits)
            .Include(x => x.PrescriptionRequests).ThenInclude(x => x.Doctor)
            .Include(x => x.PrescriptionRequests).ThenInclude(x => x.MedicalService)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (patient == null) return NotFound();
        if (!await CanAccessPatientAsync(patient.Id)) return Forbid();
        if (admissionId.HasValue && !patient.Hospitalizations.Any(h => h.Id == admissionId.Value))
        {
            admissionId = null;
        }
        ViewBag.SelectedAdmissionId = admissionId;
        ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index));
        return View(patient);
    }

    public async Task<IActionResult> Create(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index));
        await FillLists();
        ApplyServiceUserPatientOwnershipViewBag();
        return View(new Patient { NavigationStatus = "جدید", EntrySource = "تماس مستقیم", NavigatorUserId = GetCurrentUserId() });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Patient patient, string? returnUrl = null, bool ignoreNameSimilarity = false)
    {
        ModelState.Remove(nameof(Patient.Mobile));
        if (!ModelState.IsValid)
        {
            ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index));
            await FillLists();
            ApplyServiceUserOwnership(patient);
            ApplyServiceUserPatientOwnershipViewBag();
            return View(patient);
        }
        ApplyServiceUserOwnership(patient);

        var duplicatePatient = await FindDuplicatePatient(patient);
        if (duplicatePatient != null)
        {
            ViewBag.DuplicatePatient = duplicatePatient;
            ModelState.AddModelError(string.Empty, BuildDuplicatePatientMessage(patient, duplicatePatient));
            ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index));
            await FillLists();
            ApplyServiceUserOwnership(patient);
            ApplyServiceUserPatientOwnershipViewBag();
            return View(patient);
        }

        var similarPatient = await FindSimilarPatientByName(patient);
        if (similarPatient != null && !ignoreNameSimilarity)
        {
            ViewBag.SimilarPatient = similarPatient;
            ModelState.AddModelError(string.Empty, BuildSimilarPatientWarningMessage(similarPatient));
            ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index));
            await FillLists();
            ApplyServiceUserOwnership(patient);
            ApplyServiceUserPatientOwnershipViewBag();
            return View(patient);
        }

        patient.NationalCode = NormalizeIdentifier(patient.NationalCode);
        patient.Mobile = NormalizeIdentifier(patient.Mobile);
        patient.CreatedAt = DateTime.Now;
        patient.NavigationStatus = string.IsNullOrWhiteSpace(patient.NavigationStatus) ? "جدید" : patient.NavigationStatus;
        patient.EntrySource = string.IsNullOrWhiteSpace(patient.EntrySource) ? "تماس مستقیم" : patient.EntrySource;
        _context.Add(patient);
        await _context.SaveChangesAsync();
        await EnsurePrimaryContactFromPatientMobileAsync(patient);
        await AddLog(patient.Id, "ثبت بیمار", $"بیمار {patient.FullName} ثبت شد", "Patient", patient.Id);
        TempData["Success"] = "بیمار با موفقیت ثبت شد";
        if (CurrentUserHasServiceDomains())
            return RedirectToAction("Create", "PatientServices", new { patientId = patient.Id });
        if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id, string? returnUrl = null)
    {
        var patient = await _context.Patients.FindAsync(id);
        if (patient == null) return NotFound();
        if (!await CanAccessPatientAsync(patient.Id)) return Forbid();
        ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index));
        await FillLists();
        ApplyServiceUserOwnership(patient);
        ApplyServiceUserPatientOwnershipViewBag();
        return View(patient);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Patient patient, string? returnUrl = null, bool ignoreNameSimilarity = false)
    {
        if (id != patient.Id) return NotFound();
        ModelState.Remove(nameof(Patient.Mobile));
        if (!ModelState.IsValid)
        {
            ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index));
            await FillLists();
            ApplyServiceUserOwnership(patient);
            ApplyServiceUserPatientOwnershipViewBag();
            return View(patient);
        }
        ApplyServiceUserOwnership(patient);

        var duplicatePatient = await FindDuplicatePatient(patient, patient.Id);
        if (duplicatePatient != null)
        {
            ViewBag.DuplicatePatient = duplicatePatient;
            ModelState.AddModelError(string.Empty, BuildDuplicatePatientMessage(patient, duplicatePatient));
            ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index));
            await FillLists();
            ApplyServiceUserOwnership(patient);
            ApplyServiceUserPatientOwnershipViewBag();
            return View(patient);
        }

        var similarPatient = await FindSimilarPatientByName(patient, patient.Id);
        if (similarPatient != null && !ignoreNameSimilarity)
        {
            ViewBag.SimilarPatient = similarPatient;
            ModelState.AddModelError(string.Empty, BuildSimilarPatientWarningMessage(similarPatient));
            ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index));
            await FillLists();
            ApplyServiceUserOwnership(patient);
            ApplyServiceUserPatientOwnershipViewBag();
            return View(patient);
        }

        patient.NationalCode = NormalizeIdentifier(patient.NationalCode);
        patient.Mobile = NormalizeIdentifier(patient.Mobile);
        _context.Update(patient);
        await _context.SaveChangesAsync();
        await EnsurePrimaryContactFromPatientMobileAsync(patient);
        await AddLog(patient.Id, "ویرایش بیمار", "اطلاعات بیمار ویرایش شد", "Patient", patient.Id);
        TempData["Success"] = "اطلاعات بیمار ویرایش شد";
        if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }


    public async Task<IActionResult> CreateContact(int patientId, string? returnUrl = null)
    {
        var patient = await _context.Patients.AsNoTracking().FirstOrDefaultAsync(x => x.Id == patientId);
        if (patient == null) return NotFound();
        if (!await CanAccessPatientAsync(patientId)) return Forbid();
        ViewBag.Patient = patient;
        ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Details), new { id = patientId });
        FillContactLists();
        var hasContact = await _context.PatientContacts.AnyAsync(x => x.PatientId == patientId);
        return View("ContactForm", new PatientContact { PatientId = patientId, Relationship = "خود بیمار", Priority = 1, IsActive = true, IsPrimary = !hasContact });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateContact(PatientContact contact, string? returnUrl = null)
    {
        if (!await CanAccessPatientAsync(contact.PatientId)) return Forbid();
        contact.Mobile = NormalizeIdentifier(contact.Mobile) ?? string.Empty;
        if (string.IsNullOrWhiteSpace(contact.Mobile))
            ModelState.AddModelError(nameof(PatientContact.Mobile), "شماره موبایل معتبر وارد کنید");
        if (!ModelState.IsValid)
        {
            ViewBag.Patient = await _context.Patients.AsNoTracking().FirstOrDefaultAsync(x => x.Id == contact.PatientId);
            ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Details), new { id = contact.PatientId });
            FillContactLists();
            return View("ContactForm", contact);
        }
        contact.CreatedAt = DateTime.Now;
        if (contact.IsPrimary)
        {
            contact.IsActive = true;
            await ClearPrimaryContactsAsync(contact.PatientId);
        }
        _context.PatientContacts.Add(contact);
        await _context.SaveChangesAsync();
        await SyncPatientMobileFromPrimaryContactAsync(contact.PatientId);
        await AddLog(contact.PatientId, "ثبت مخاطب بیمار", $"مخاطب {contact.FullName} ثبت شد", "PatientContact", contact.Id);
        TempData["Success"] = "مخاطب بیمار با موفقیت ثبت شد";
        if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Details), new { id = contact.PatientId });
    }

    public async Task<IActionResult> EditContact(int id, string? returnUrl = null)
    {
        var contact = await _context.PatientContacts.Include(x => x.Patient).FirstOrDefaultAsync(x => x.Id == id);
        if (contact == null) return NotFound();
        if (!await CanAccessPatientAsync(contact.PatientId)) return Forbid();
        ViewBag.Patient = contact.Patient;
        ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Details), new { id = contact.PatientId });
        FillContactLists();
        return View("ContactForm", contact);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditContact(int id, PatientContact contact, string? returnUrl = null)
    {
        if (id != contact.Id) return NotFound();
        if (!await CanAccessPatientAsync(contact.PatientId)) return Forbid();
        contact.Mobile = NormalizeIdentifier(contact.Mobile) ?? string.Empty;
        if (string.IsNullOrWhiteSpace(contact.Mobile))
            ModelState.AddModelError(nameof(PatientContact.Mobile), "شماره موبایل معتبر وارد کنید");
        if (!ModelState.IsValid)
        {
            ViewBag.Patient = await _context.Patients.AsNoTracking().FirstOrDefaultAsync(x => x.Id == contact.PatientId);
            ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Details), new { id = contact.PatientId });
            FillContactLists();
            return View("ContactForm", contact);
        }
        var existing = await _context.PatientContacts.FirstOrDefaultAsync(x => x.Id == id);
        if (existing == null) return NotFound();
        existing.FullName = contact.FullName;
        existing.Relationship = contact.Relationship;
        existing.Mobile = contact.Mobile;
        existing.Phone = contact.Phone;
        existing.Priority = contact.Priority;
        existing.IsActive = contact.IsActive;
        existing.Description = contact.Description;
        if (contact.IsPrimary)
        {
            await ClearPrimaryContactsAsync(contact.PatientId, existing.Id);
            existing.IsPrimary = true;
            existing.IsActive = true;
        }
        else
        {
            existing.IsPrimary = false;
        }
        await _context.SaveChangesAsync();
        await EnsureAtLeastOnePrimaryContactAsync(contact.PatientId);
        await SyncPatientMobileFromPrimaryContactAsync(contact.PatientId);
        await AddLog(contact.PatientId, "ویرایش مخاطب بیمار", $"مخاطب {contact.FullName} ویرایش شد", "PatientContact", contact.Id);
        TempData["Success"] = "مخاطب بیمار ویرایش شد";
        if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Details), new { id = contact.PatientId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteContact(int id, string? returnUrl = null)
    {
        var contact = await _context.PatientContacts.FirstOrDefaultAsync(x => x.Id == id);
        if (contact == null) return NotFound();
        if (!await CanAccessPatientAsync(contact.PatientId)) return Forbid();
        var patientId = contact.PatientId;
        contact.IsActive = false;
        contact.IsPrimary = false;
        await _context.SaveChangesAsync();
        await EnsureAtLeastOnePrimaryContactAsync(patientId);
        await SyncPatientMobileFromPrimaryContactAsync(patientId);
        await AddLog(patientId, "غیرفعال‌سازی مخاطب بیمار", $"مخاطب {contact.FullName} غیرفعال شد", "PatientContact", id);
        TempData["Success"] = "مخاطب غیرفعال شد";
        if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Details), new { id = patientId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MakePrimaryContact(int id, string? returnUrl = null)
    {
        var contact = await _context.PatientContacts.FirstOrDefaultAsync(x => x.Id == id);
        if (contact == null) return NotFound();
        if (!await CanAccessPatientAsync(contact.PatientId)) return Forbid();

        await ClearPrimaryContactsAsync(contact.PatientId, contact.Id);
        contact.IsPrimary = true;
        contact.IsActive = true;
        await _context.SaveChangesAsync();
        await SyncPatientMobileFromPrimaryContactAsync(contact.PatientId);
        await AddLog(contact.PatientId, "تغییر مخاطب اصلی", $"{contact.FullName} به عنوان مخاطب اصلی انتخاب شد", "PatientContact", id);
        TempData["Success"] = "مخاطب اصلی بیمار به‌روزرسانی شد";
        if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Details), new { id = contact.PatientId });
    }

    public async Task<IActionResult> Close(int id)
    {
        var patient = await _context.Patients.FindAsync(id);
        if (patient == null) return NotFound();
        return View(patient);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Close(int id, string closeReason, string? finalResult)
    {
        var patient = await _context.Patients.FindAsync(id);
        if (patient == null) return NotFound();
        patient.IsClosed = true;
        patient.ClosedAt = DateTime.Now;
        patient.NavigationStatus = "بسته شده";
        patient.CloseReason = closeReason;
        patient.FinalResult = finalResult;
        await _context.SaveChangesAsync();
        await AddLog(patient.Id, "بستن پرونده", $"پرونده بیمار بسته شد. علت: {closeReason}", "Patient", patient.Id);
        TempData["Success"] = "پرونده بیمار بسته شد";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id, string? returnUrl = null)
    {
        var patient = await _context.Patients
            .Include(x => x.ArchivedByUser)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (patient == null) return NotFound();
        if (!await CanAccessPatientAsync(patient.Id)) return Forbid();
        ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index));
        ViewBag.HasRelatedRecords = await PatientHasRelatedRecordsAsync(id);
        return View(patient);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, string? returnUrl = null)
    {
        var patient = await _context.Patients.FirstOrDefaultAsync(x => x.Id == id);
        if (patient == null) return NotFound();
        if (!await CanAccessPatientAsync(patient.Id)) return Forbid();

        var hasRelatedRecords = await PatientHasRelatedRecordsAsync(id);
        if (hasRelatedRecords)
        {
            patient.IsArchived = true;
            patient.ArchivedAt = DateTime.Now;
            patient.ArchivedByUserId = GetCurrentUserId();
            await _context.SaveChangesAsync();
            await AddLog(patient.Id, "بایگانی بیمار", $"بیمار {patient.FullName} به دلیل وجود سوابق درمانی بایگانی شد", "Patient", patient.Id);
            TempData["Success"] = "بیمار دارای سوابق درمانی بود و به جای حذف کامل، بایگانی شد.";
        }
        else
        {
            var contacts = await _context.PatientContacts.Where(x => x.PatientId == id).ToListAsync();
            var logs = await _context.ActivityLogs.Where(x => x.PatientId == id).ToListAsync();
            _context.PatientContacts.RemoveRange(contacts);
            _context.ActivityLogs.RemoveRange(logs);
            _context.Patients.Remove(patient);
            await _context.SaveChangesAsync();
            TempData["Success"] = "بیمار بدون سابقه درمانی حذف شد.";
        }

        if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(int id, string? returnUrl = null)
    {
        var patient = await _context.Patients.FirstOrDefaultAsync(x => x.Id == id);
        if (patient == null) return NotFound();
        if (!await CanAccessPatientAsync(patient.Id)) return Forbid();

        patient.IsArchived = false;
        patient.ArchivedAt = null;
        patient.ArchivedByUserId = null;
        await _context.SaveChangesAsync();
        await AddLog(patient.Id, "بازگردانی بیمار", $"بیمار {patient.FullName} از بایگانی بازگردانی شد", "Patient", patient.Id);
        TempData["Success"] = "بیمار از بایگانی بازگردانی شد.";

        if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<bool> PatientHasRelatedRecordsAsync(int patientId)
    {
        return await _context.PatientHospitalizations.AnyAsync(x => x.PatientId == patientId)
            || await _context.PatientServiceRecords.AnyAsync(x => x.PatientId == patientId)
            || await _context.PatientReferrals.AnyAsync(x => x.PatientId == patientId)
            || await _context.FollowUps.AnyAsync(x => x.PatientId == patientId)
            || await _context.HomeCarePlans.AnyAsync(x => x.PatientId == patientId)
            || await _context.PatientFiles.AnyAsync(x => x.PatientId == patientId)
            || await _context.PatientLabTests.AnyAsync(x => x.PatientId == patientId)
            || await _context.PatientMedicalHistories.AnyAsync(x => x.PatientId == patientId)
            || await _context.Appointments.AnyAsync(x => x.PatientId == patientId)
            || await _context.ReferrerPayments.AnyAsync(x => x.PatientId == patientId)
            || await _context.PrescriptionRequests.AnyAsync(x => x.PatientId == patientId);
    }

    private async Task<Patient?> FindDuplicatePatient(Patient patient, int? ignoredPatientId = null)
    {
        var nationalCode = NormalizeIdentifier(patient.NationalCode);
        var mobile = NormalizeIdentifier(patient.Mobile);

        if (string.IsNullOrWhiteSpace(nationalCode) && string.IsNullOrWhiteSpace(mobile))
            return null;

        var candidates = await _context.Patients
            .Where(x => !x.IsArchived)
            .Where(x => ignoredPatientId == null || x.Id != ignoredPatientId.Value)
            .Select(x => new Patient
            {
                Id = x.Id,
                FirstName = x.FirstName,
                LastName = x.LastName,
                NationalCode = x.NationalCode,
                Mobile = x.Mobile
            })
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(nationalCode))
        {
            var sameNationalCode = candidates.FirstOrDefault(x => NormalizeIdentifier(x.NationalCode) == nationalCode);
            if (sameNationalCode != null) return sameNationalCode;
        }

        if (!string.IsNullOrWhiteSpace(mobile))
        {
            var sameMobile = candidates.FirstOrDefault(x => NormalizeIdentifier(x.Mobile) == mobile);
            if (sameMobile != null) return sameMobile;
        }

        return null;
    }


    private async Task<Patient?> FindSimilarPatientByName(Patient patient, int? ignoredPatientId = null)
    {
        var firstName = NormalizePersianName(patient.FirstName);
        var lastName = NormalizePersianName(patient.LastName);
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            return null;

        var candidates = await _context.Patients
            .Where(x => !x.IsArchived)
            .Where(x => ignoredPatientId == null || x.Id != ignoredPatientId.Value)
            .Select(x => new Patient
            {
                Id = x.Id,
                FirstName = x.FirstName,
                LastName = x.LastName,
                NationalCode = x.NationalCode,
                Mobile = x.Mobile
            })
            .ToListAsync();

        return candidates.FirstOrDefault(x =>
            NormalizePersianName(x.FirstName) == firstName &&
            NormalizePersianName(x.LastName) == lastName);
    }

    private static string BuildSimilarPatientWarningMessage(Patient similarPatient)
    {
        return $"بیمار مشابه با نام و نام خانوادگی یکسان پیدا شد: {similarPatient.FullName}. در صورت اطمینان می‌توانید ثبت بیمار جدید را ادامه دهید.";
    }

    private static string NormalizePersianName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;

        var normalized = value.Trim()
            .Replace('ي', 'ی')
            .Replace('ك', 'ک')
            .Replace('ۀ', 'ه')
            .Replace('ة', 'ه')
            .Replace('ؤ', 'و')
            .Replace('إ', 'ا')
            .Replace('أ', 'ا')
            .Replace('آ', 'ا')
            .Replace("‌", " ");

        return string.Join(" ", normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
    }

    private static string BuildDuplicatePatientMessage(Patient patient, Patient duplicatePatient)
    {
        var requestedNationalCode = NormalizeIdentifier(patient.NationalCode);
        var duplicateNationalCode = NormalizeIdentifier(duplicatePatient.NationalCode);
        var requestedMobile = NormalizeIdentifier(patient.Mobile);
        var duplicateMobile = NormalizeIdentifier(duplicatePatient.Mobile);

        if (!string.IsNullOrWhiteSpace(requestedNationalCode) && requestedNationalCode == duplicateNationalCode)
            return $"بیماری با این کد ملی قبلاً ثبت شده است: {duplicatePatient.FullName}";

        if (!string.IsNullOrWhiteSpace(requestedMobile) && requestedMobile == duplicateMobile)
            return $"بیماری با این شماره موبایل قبلاً ثبت شده است: {duplicatePatient.FullName}";

        return $"بیمار مشابه قبلاً ثبت شده است: {duplicatePatient.FullName}";
    }

    private static string? NormalizeIdentifier(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        var chars = value.Trim()
            .Replace('۰', '0').Replace('۱', '1').Replace('۲', '2').Replace('۳', '3').Replace('۴', '4')
            .Replace('۵', '5').Replace('۶', '6').Replace('۷', '7').Replace('۸', '8').Replace('۹', '9')
            .Replace('٠', '0').Replace('١', '1').Replace('٢', '2').Replace('٣', '3').Replace('٤', '4')
            .Replace('٥', '5').Replace('٦', '6').Replace('٧', '7').Replace('٨', '8').Replace('٩', '9')
            .Where(char.IsDigit)
            .ToArray();

        return chars.Length == 0 ? null : new string(chars);
    }

    private async Task FillLists()
    {
        ViewBag.Referrers = new SelectList(await _context.Referrers.Where(x => x.IsActive).OrderBy(x => x.FullName).ToListAsync(), "Id", "FullNameWithNationalCode");
        ViewBag.Users = new SelectList(await _context.AppUsers.Where(x => x.IsActive).OrderBy(x => x.FullName).ToListAsync(), "Id", "FullNameWithNationalCode");
        ViewBag.EntrySources = new SelectList(await GetOptions("EntrySources", "شخص", "وب‌سایت", "اینستاگرام", "گوگل", "تبلیغات", "تماس مستقیم", "پزشک", "مرکز درمانی", "معرف داخلی", "سایر"));
        ViewBag.NavigationStatuses = new SelectList(await GetOptions("NavigationStatuses", "جدید", "در حال راهبری", "نیازمند اقدام فوری", "در انتظار نتیجه", "در حال هوم‌کر", "ترخیص‌شده", "بسته شده"));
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

    private bool CurrentUserHasServiceDomains()
    {
        var domainsClaim = User.FindFirstValue("ServiceDomains");
        if (!string.IsNullOrWhiteSpace(domainsClaim)
            && domainsClaim.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Any())
            return true;

        var role = User.FindFirstValue(ClaimTypes.Role);
        return AppRole.DefaultServiceDomainsForRole(role).Any();
    }

    private async Task<List<int>> GetCurrentAndRelatedServiceUserIdsAsync()
    {
        var currentUserId = GetCurrentUserId();
        var currentUsername = User.FindFirstValue("Username") ?? string.Empty;
        var currentFullName = User.FindFirstValue(ClaimTypes.Name) ?? User.Identity?.Name ?? string.Empty;

        var ids = new List<int>();
        if (currentUserId.HasValue)
            ids.Add(currentUserId.Value);

        var currentUser = currentUserId.HasValue
            ? await _context.AppUsers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == currentUserId.Value)
            : null;

        var mobile = currentUser?.Mobile ?? string.Empty;
        var username = !string.IsNullOrWhiteSpace(currentUser?.Username) ? currentUser.Username : currentUsername;
        var fullName = !string.IsNullOrWhiteSpace(currentUser?.FullName) ? currentUser.FullName : currentFullName;

        var related = await _context.AppUsers.AsNoTracking()
            .Where(x =>
                (!string.IsNullOrWhiteSpace(username) && x.Username == username)
                || (!string.IsNullOrWhiteSpace(fullName) && x.FullName == fullName)
                || (!string.IsNullOrWhiteSpace(mobile) && x.Mobile == mobile))
            .Select(x => x.Id)
            .ToListAsync();

        ids.AddRange(related);
        return ids.Distinct().ToList();
    }

    private int? GetCurrentUserId()
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userIdText, out var userId) ? userId : null;
    }

    private void ApplyServiceUserOwnership(Patient patient)
    {
        if (!CurrentUserHasServiceDomains()) return;
        var currentUserId = GetCurrentUserId();
        if (currentUserId.HasValue)
            patient.NavigatorUserId = currentUserId.Value;
    }

    private void ApplyServiceUserPatientOwnershipViewBag()
    {
        ViewBag.LockNavigatorToCurrentUser = CurrentUserHasServiceDomains();
        if (!(ViewBag.LockNavigatorToCurrentUser is bool locked) || !locked) return;

        ViewBag.LockedNavigatorName = User.FindFirstValue(ClaimTypes.GivenName)
            ?? User.FindFirstValue(ClaimTypes.Name)
            ?? User.Identity?.Name
            ?? "کاربر جاری";
    }



    private void FillContactLists()
    {
        ViewBag.RelationshipOptions = new SelectList(new[]
        {
            "خود بیمار", "همسر", "پدر", "مادر", "پسر", "دختر", "برادر", "خواهر", "سایر"
        });
    }

    private async Task ClearPrimaryContactsAsync(int patientId, int? exceptContactId = null)
    {
        var contacts = await _context.PatientContacts
            .Where(x => x.PatientId == patientId && x.IsPrimary && (!exceptContactId.HasValue || x.Id != exceptContactId.Value))
            .ToListAsync();
        foreach (var c in contacts)
            c.IsPrimary = false;
    }

    private async Task EnsureAtLeastOnePrimaryContactAsync(int patientId)
    {
        var hasPrimary = await _context.PatientContacts.AnyAsync(x => x.PatientId == patientId && x.IsPrimary && x.IsActive);
        if (hasPrimary) return;
        var first = await _context.PatientContacts
            .Where(x => x.PatientId == patientId && x.IsActive)
            .OrderBy(x => x.Priority)
            .ThenBy(x => x.Id)
            .FirstOrDefaultAsync();
        if (first != null)
        {
            first.IsPrimary = true;
            first.IsActive = true;
            await _context.SaveChangesAsync();
        }
    }

    private async Task SyncPatientMobileFromPrimaryContactAsync(int patientId)
    {
        var patient = await _context.Patients.FirstOrDefaultAsync(x => x.Id == patientId);
        if (patient == null) return;
        var primary = await _context.PatientContacts.AsNoTracking()
            .Where(x => x.PatientId == patientId && x.IsPrimary && x.IsActive)
            .OrderBy(x => x.Priority)
            .FirstOrDefaultAsync();
        if (primary != null && !string.IsNullOrWhiteSpace(primary.Mobile))
        {
            patient.Mobile = primary.Mobile;
            await _context.SaveChangesAsync();
        }
    }

    private async Task EnsurePrimaryContactFromPatientMobileAsync(Patient patient)
    {
        var mobile = NormalizeIdentifier(patient.Mobile);
        if (string.IsNullOrWhiteSpace(mobile)) return;
        var exists = await _context.PatientContacts.AnyAsync(x => x.PatientId == patient.Id && x.Mobile == mobile);
        if (!exists)
        {
            var hasContact = await _context.PatientContacts.AnyAsync(x => x.PatientId == patient.Id);
            if (!hasContact)
            {
                _context.PatientContacts.Add(new PatientContact
                {
                    PatientId = patient.Id,
                    FullName = patient.FullName,
                    Relationship = "خود بیمار",
                    Mobile = mobile,
                    Priority = 1,
                    IsPrimary = true,
                    IsActive = true,
                    Description = "ایجاد خودکار از شماره موبایل بیمار",
                    CreatedAt = DateTime.Now
                });
                await _context.SaveChangesAsync();
            }
        }
    }

    private async Task AddLog(int? patientId, string actionType, string description, string? entityName = null, int? entityId = null)
    {
        _context.ActivityLogs.Add(new ActivityLog
        {
            PatientId = patientId,
            AppUserId = GetCurrentUserId(),
            ActionType = actionType,
            Description = description,
            EntityName = entityName,
            EntityId = entityId,
            CreatedAt = DateTime.Now
        });
        await _context.SaveChangesAsync();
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

    private async Task<bool> CanAccessPatientAsync(int patientId)
    {
        var hospitalScopes = GetCurrentHospitalScopes();
        if (!hospitalScopes.Any()) return true;
        var currentUserId = GetCurrentUserId();
        return await _context.Patients.AnyAsync(x => x.Id == patientId &&
            (x.Hospitalizations.Any(h => hospitalScopes.Contains(h.HospitalName))
             || (currentUserId.HasValue && x.ActivityLogs.Any(log => log.AppUserId == currentUserId.Value && log.ActionType.Contains("ثبت")))));
    }

}

