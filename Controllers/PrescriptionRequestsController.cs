using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Helpers;
using NikanCRM.Models;
using NikanCRM.Services;
using NikanCRM.ViewModels;

namespace NikanCRM.Controllers;

public class PrescriptionRequestsController : Controller
{
    private readonly AppDbContext _context;
    private readonly IPrescriptionRequestService _prescriptionService;
    private readonly IAuditLogService _auditLogService;
    private readonly ISmsService _smsService;

    public PrescriptionRequestsController(AppDbContext context, IPrescriptionRequestService prescriptionService, IAuditLogService auditLogService, ISmsService smsService)
    {
        _context = context;
        _prescriptionService = prescriptionService;
        _auditLogService = auditLogService;
        _smsService = smsService;
    }

    [HttpGet("/prescriptions")]
    public async Task<IActionResult> Index(string? q, string? status, string? paymentStatus, string? smsStatus, string? doctor, string? insurance, string? queue, DateTime? fromDate, DateTime? toDate, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        var query = _context.PrescriptionRequests
            .Where(x => !x.IsDeleted)
            .Include(x => x.Patient)
            .Include(x => x.FollowUp)
            .Include(x => x.MedicalService)
            .Include(x => x.Doctor)
            .Include(x => x.RequestedByUser)
            .AsQueryable();

        var summaryQuery = _context.PrescriptionRequests.Where(x => !x.IsDeleted).AsQueryable();
        ViewBag.TotalCount = await summaryQuery.CountAsync();
        ViewBag.NewCount = await summaryQuery.CountAsync(x => x.Status == "ثبت درخواست" || x.Status == "در انتظار بررسی");
        ViewBag.WaitingDoctorCount = await summaryQuery.CountAsync(x => x.Status == "در انتظار پزشک" || x.Status == "در حال نسخه‌نویسی");
        ViewBag.WaitingPaymentCount = await summaryQuery.CountAsync(x => x.PaymentStatus == "در انتظار پرداخت" || x.PaymentStatus == "نیازمند بررسی");
        ViewBag.ReadySmsCount = await summaryQuery.CountAsync(x => x.Status == "نسخه ثبت شد" && x.SmsStatus != "ارسال موفق" && x.SmsStatus != "ارسال شد");
        ViewBag.ClosedCount = await summaryQuery.CountAsync(x => x.Status == "مختومه");
        ViewBag.ExternalCount = await summaryQuery.CountAsync(x => x.IsExternalRequest);

        queue = NormalizeQueue(queue);
        switch (queue)
        {
            case "new":
                query = query.Where(x => x.Status == "ثبت درخواست" || x.Status == "در انتظار بررسی");
                break;
            case "doctor":
                query = query.Where(x => x.Status == "در انتظار پزشک" || x.Status == "در حال نسخه‌نویسی");
                break;
            case "payment":
                query = query.Where(x => x.PaymentStatus == "در انتظار پرداخت" || x.PaymentStatus == "نیازمند بررسی");
                break;
            case "sms":
                query = query.Where(x => x.Status == "نسخه ثبت شد" && x.SmsStatus != "ارسال موفق" && x.SmsStatus != "ارسال شد");
                break;
            case "external":
                query = query.Where(x => x.IsExternalRequest);
                break;
            case "closed":
                query = query.Where(x => x.Status == "مختومه");
                break;
        }

        foreach (var term in SearchTextHelper.GetTerms(q))
        {
            query = query.Where(x =>
                x.Title.Contains(term) ||
                (x.Patient != null && (
                    x.Patient.FirstName.Contains(term) ||
                    x.Patient.LastName.Contains(term) ||
                    (x.Patient.Mobile != null && x.Patient.Mobile.Contains(term)) ||
                    (x.Patient.NationalCode != null && x.Patient.NationalCode.Contains(term)))) ||
                (x.PrescriptionTrackingCode != null && x.PrescriptionTrackingCode.Contains(term)) ||
                (x.PaymentTrackingNumber != null && x.PaymentTrackingNumber.Contains(term)) ||
                (x.CompanionName != null && x.CompanionName.Contains(term)) ||
                (x.CompanionMobile != null && x.CompanionMobile.Contains(term)) ||
                (x.ExternalRequestToken != null && x.ExternalRequestToken.Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(x => x.Status == status);
        if (!string.IsNullOrWhiteSpace(paymentStatus))
            query = query.Where(x => x.PaymentStatus == paymentStatus);
        if (!string.IsNullOrWhiteSpace(smsStatus))
            query = query.Where(x => x.SmsStatus == smsStatus);
        if (!string.IsNullOrWhiteSpace(doctor))
            query = query.Where(x => x.Doctor != null && x.Doctor.FullName.Contains(doctor));
        if (!string.IsNullOrWhiteSpace(insurance))
            query = query.Where(x => x.InsuranceType == insurance);
        if (fromDate.HasValue)
            query = query.Where(x => x.RequestDate.Date >= fromDate.Value.Date);
        if (toDate.HasValue)
            query = query.Where(x => x.RequestDate.Date <= toDate.Value.Date);

        ViewBag.Q = q;
        ViewBag.Status = status;
        ViewBag.PaymentStatus = paymentStatus;
        ViewBag.SmsStatus = smsStatus;
        ViewBag.Doctor = doctor;
        ViewBag.Insurance = insurance;
        ViewBag.Queue = queue;
        ViewBag.FromDate = fromDate;
        ViewBag.ToDate = toDate;
        ViewBag.StatusOptions = StatusOptions;
        ViewBag.PaymentStatusOptions = PaymentStatusOptions;
        ViewBag.SmsStatusOptions = SmsStatusOptions;
        ViewBag.InsuranceOptions = await _context.PrescriptionRequests.Where(x => !x.IsDeleted && x.InsuranceType != null && x.InsuranceType != "").Select(x => x.InsuranceType!).Distinct().OrderBy(x => x).ToListAsync();

        var model = await query
            .OrderByDescending(x => x.RequestDate)
            .ThenByDescending(x => x.Id)
            .ToPagedResultAsync(page, pageSize);

        return View(model);
    }

    [AllowAnonymous]
    [HttpGet("/services")]
    public IActionResult PublicServices()
    {
        return View("PublicServices");
    }

    [AllowAnonymous]
    [HttpGet("/rx")]
    [HttpGet("public")]
    public async Task<IActionResult> Public()
    {
        var defaultService = await _prescriptionService.GetDefaultPrescriptionServiceAsync();
        var model = new PublicPrescriptionRequestViewModel
        {
            FormRenderedAtTicks = DateTime.UtcNow.Ticks,
            DefaultAmount = defaultService?.Price ?? 0
        };
        await FillPublicPaymentInfoAsync(model);

        await FillPublicPrescriptionListsAsync();
        ViewBag.DefaultAmount = model.DefaultAmount;
        return View("PublicCreate", model);
    }

    [AllowAnonymous]
    [HttpPost("/rx")]
    [HttpPost("public")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Public(PublicPrescriptionRequestViewModel model)
    {
        var now = DateTime.UtcNow;
        var renderedAt = model.FormRenderedAtTicks > 0 ? new DateTime(model.FormRenderedAtTicks, DateTimeKind.Utc) : now;

        if (!string.IsNullOrWhiteSpace(model.Website))
        {
            ModelState.AddModelError(string.Empty, "درخواست معتبر نیست.");
        }

        if (now - renderedAt < TimeSpan.FromSeconds(4))
        {
            ModelState.AddModelError(string.Empty, "لطفاً چند ثانیه دیگر دوباره تلاش کنید.");
        }

        NormalizePublicRequest(model);
        ValidatePublicReceipt(model);
        ValidatePublicPrescriptionFiles(model);
        ValidatePublicPrescriptionMinimumContent(model);
        if (model.InsuranceType == "سایر" && string.IsNullOrWhiteSpace(model.InsuranceOtherTitle))
        {
            ModelState.AddModelError(nameof(model.InsuranceOtherTitle), "وقتی نوع بیمه سایر است، عنوان بیمه را وارد کنید.");
        }

        if (!ModelState.IsValid)
        {
            var defaultServiceForInvalid = await _prescriptionService.GetDefaultPrescriptionServiceAsync();
            model.DefaultAmount = defaultServiceForInvalid?.Price ?? 0;
            await FillPublicPaymentInfoAsync(model);
            await FillPublicPrescriptionListsAsync();
            ViewBag.DefaultAmount = model.DefaultAmount;
            return View("PublicCreate", model);
        }

        var defaultService = await _prescriptionService.GetDefaultPrescriptionServiceAsync();
        var paymentInfo = await GetPaymentInfoAsync();
        var destinationCardNumber = paymentInfo.CardNumber;
        var patient = await FindOrCreatePatientForPublicRequest(model);
        var token = GeneratePublicTrackingToken();

        var request = new PrescriptionRequest
        {
            PatientId = patient.Id,
            MedicalServiceId = defaultService?.Id,
            Amount = defaultService?.Price ?? 0,
            Title = model.IsCompanionRequest ? "درخواست نسخه توسط همراه بیمار" : "درخواست نسخه توسط بیمار",
            RequestSource = "درخواست عمومی",
            IsExternalRequest = true,
            CompanionName = model.CompanionName,
            CompanionMobile = model.IsCompanionRequest ? model.CompanionMobile : null,
            CompanionRelation = model.CompanionRelation,
            ExternalRequestToken = token,
            ExternalRequestIpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            ExternalRequestUserAgent = Request.Headers["User-Agent"].ToString(),
            RequestDate = DateTime.Now,
            RequestDescription = model.RequestDescription,
            InsuranceType = model.InsuranceType,
            InsuranceOtherTitle = model.InsuranceOtherTitle,
            PaymentMethod = "کارت به کارت",
            PaymentStatus = string.IsNullOrWhiteSpace(model.PaymentTrackingNumber) && model.PaymentReceiptFile == null ? "در انتظار پرداخت" : "نیازمند بررسی",
            DestinationCardNumber = destinationCardNumber,
            PaymentTrackingNumber = model.PaymentTrackingNumber,
            PaymentDescription = string.IsNullOrWhiteSpace(model.PaymentTrackingNumber) && model.PaymentReceiptFile == null
                ? "درخواست از فرم عمومی ثبت شد. پرداخت هنوز اعلام نشده است."
                : "درخواست از فرم عمومی ثبت شد. اطلاعات کارت به کارت/فیش پرداخت توسط همراه وارد شده و نیازمند بررسی مالی است.",
            Status = "در انتظار بررسی",
            Priority = "عادی",
            SmsStatus = "ارسال نشده",
            CreatedAt = DateTime.Now
        };

        _context.PrescriptionRequests.Add(request);
        await _context.SaveChangesAsync();

        if (model.PaymentReceiptFile != null)
        {
            await SavePublicPaymentReceiptAsync(model.PaymentReceiptFile, request);
            await _context.SaveChangesAsync();
        }

        if (model.PrescriptionFiles != null && model.PrescriptionFiles.Any(x => x != null && x.Length > 0))
        {
            await SavePublicPrescriptionFilesAsync(model.PrescriptionFiles, request);
            await _context.SaveChangesAsync();
        }

        await AddAudit(patient.Id, "ثبت درخواست عمومی نسخه", $"درخواست عمومی نسخه با کد پیگیری {token} ثبت شد.", "PrescriptionRequest", request.Id);

        var trackingLink = BuildPublicTrackingLink(token);
        var requestReceivedSmsText = $"درخواست نسخه شما با موفقیت در سامانه نیکان سلامت ثبت شد.\nکد رهگیری: {token}\nبرای پیگیری وضعیت درخواست و مشاهده نسخه پس از آماده شدن، از لینک زیر استفاده کنید:\n{trackingLink}\nنیکان سلامت";
        request.SmsText = requestReceivedSmsText;
        request.SmsStatus = "در صف ارسال";
        await _context.SaveChangesAsync();

        var requestReceivedSmsResult = await _smsService.SendAsync(new SmsSendRequest
        {
            RecipientMobile = model.PatientMobile,
            MessageText = requestReceivedSmsText,
            MessageType = "ثبت درخواست عمومی نسخه",
            EntityName = "PrescriptionRequest",
            EntityId = request.Id,
            PatientId = patient.Id
        });

        request.SmsStatus = requestReceivedSmsResult.Succeeded ? "ارسال موفق" : "ارسال ناموفق";
        request.PrescriptionSmsStatus = requestReceivedSmsResult.Succeeded ? PrescriptionSmsStatus.Success : PrescriptionSmsStatus.Failed;
        request.SmsSentAt = requestReceivedSmsResult.Succeeded ? DateTime.Now : request.SmsSentAt;
        request.UpdatedAt = DateTime.Now;
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(PublicThanks), new { code = token });
    }

    [AllowAnonymous]
    [HttpGet("public-thanks")]
    public IActionResult PublicThanks(string code)
    {
        ViewBag.Code = code;
        return View();
    }


    [AllowAnonymous]
    [HttpGet("/rx/status")]
    public async Task<IActionResult> PublicStatus(string? code, string? mobile)
    {
        code = string.IsNullOrWhiteSpace(code) ? null : code.Trim();
        mobile = NormalizeSmsMobile(mobile);

        PrescriptionRequest? model = null;
        if (!string.IsNullOrWhiteSpace(code))
        {
            var query = _context.PrescriptionRequests
                .Where(x => !x.IsDeleted)
                .Include(x => x.Patient)
                .Include(x => x.Doctor)
                .Include(x => x.SmsLogs)
                .Include(x => x.Attachments)
                .AsQueryable();

            model = await query.FirstOrDefaultAsync(x =>
                x.ExternalRequestToken == code ||
                x.PrescriptionTrackingCode == code ||
                x.PrescriptionNumber == code ||
                x.PublicViewToken == code);

            if (model != null && !string.IsNullOrWhiteSpace(mobile))
            {
                var patientMobile = NormalizeSmsMobile(model.Patient?.Mobile);
                var preferredMobile = NormalizeSmsMobile(model.Patient?.FollowUpPreferredMobile);
                var companionMobile = NormalizeSmsMobile(model.CompanionMobile);
                if (mobile != patientMobile && mobile != preferredMobile && mobile != companionMobile)
                {
                    model = null;
                    ViewBag.Warning = "کد پیگیری با شماره موبایل وارد شده مطابقت ندارد.";
                }
            }

            if (model != null && !string.IsNullOrWhiteSpace(model.PrescriptionTrackingCode))
            {
                EnsurePrescriptionIdentity(model);
                await _context.SaveChangesAsync();
            }
        }

        ViewBag.Code = code;
        ViewBag.Mobile = mobile;
        return View("PublicStatus", model);
    }

    public async Task<IActionResult> Create(int? patientId, int? followUpId, int? homeCareVisitId, string? returnUrl = null)
    {
        var followUp = followUpId.HasValue
            ? await _context.FollowUps.Include(x => x.Patient).FirstOrDefaultAsync(x => x.Id == followUpId.Value)
            : null;

        patientId ??= followUp?.PatientId;

        HomeCareVisit? homeCareVisit = null;
        if (homeCareVisitId.HasValue)
        {
            homeCareVisit = await _context.HomeCareVisits
                .Include(x => x.HomeCarePlan)
                .ThenInclude(x => x!.Patient)
                .FirstOrDefaultAsync(x => x.Id == homeCareVisitId.Value);
            if (homeCareVisit == null) return NotFound();
            patientId = homeCareVisit.HomeCarePlan?.PatientId;
        }

        var defaultService = await _prescriptionService.GetDefaultPrescriptionServiceAsync();

        var model = new PrescriptionRequest
        {
            PatientId = patientId ?? 0,
            FollowUpId = followUpId,
            HomeCareVisitId = homeCareVisitId,
            MedicalServiceId = defaultService?.Id,
            Amount = defaultService?.Price ?? 0,
            RequestSource = homeCareVisitId.HasValue ? "هوم‌کر" : (followUpId.HasValue ? "فالواپ" : "پرونده بیمار"),
            Title = homeCareVisitId.HasValue ? "درخواست نسخه از هوم‌کر" : "درخواست نسخه",
            RequestDescription = homeCareVisitId.HasValue
                ? $"درخواست نسخه مرتبط با گزارش هوم‌کر {homeCareVisit!.VisitDate.ToPersianDateTime()}. گزارش پرستار: {homeCareVisit.NurseReport ?? homeCareVisit.WoundStatus ?? "-"}"
                : null,
            RequestDate = DateTime.Now,
            RequestedByUserId = GetCurrentUserId(),
            PaymentMethod = "کارت به کارت",
            PaymentStatus = "در انتظار پرداخت",
            FinancialAdjustmentType = "دریافت کامل",
            Status = homeCareVisitId.HasValue ? "در انتظار پزشک" : "ثبت درخواست"
        };

        ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        await FillLists();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PrescriptionRequest model, string? returnUrl = null)
    {
        ModelState.Remove(nameof(PrescriptionRequest.Patient));
        ModelState.Remove(nameof(PrescriptionRequest.FollowUp));
        ModelState.Remove(nameof(PrescriptionRequest.HomeCareVisit));
        ModelState.Remove(nameof(PrescriptionRequest.MedicalService));
        ModelState.Remove(nameof(PrescriptionRequest.Doctor));
        ModelState.Remove(nameof(PrescriptionRequest.RequestedByUser));
        ModelState.Remove(nameof(PrescriptionRequest.PrescribedByUser));
        ModelState.Remove(nameof(PrescriptionRequest.ExternalReviewedByUser));
        ModelState.Remove(nameof(PrescriptionRequest.FinancialHandledByUser));

        NormalizeFinancialAdjustment(model);
        ValidateFinancialAdjustment(model);

        if (model.HomeCareVisitId.HasValue)
        {
            var linkedVisit = await _context.HomeCareVisits
                .Include(x => x.HomeCarePlan)
                .FirstOrDefaultAsync(x => x.Id == model.HomeCareVisitId.Value);
            if (linkedVisit == null || linkedVisit.HomeCarePlan?.PatientId != model.PatientId)
                ModelState.AddModelError(string.Empty, "گزارش هوم‌کر انتخاب‌شده با بیمار مطابقت ندارد.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
            await FillLists();
            return View(model);
        }

        model.RequestedByUserId = GetCurrentUserId();
        model.CreatedAt = DateTime.Now;
        model.RequestDate = model.RequestDate == default ? DateTime.Now : model.RequestDate;
        model.Status = model.HomeCareVisitId.HasValue
            ? "در انتظار پزشک"
            : (string.IsNullOrWhiteSpace(model.Status) ? "ثبت درخواست" : model.Status);
        if (model.HomeCareVisitId.HasValue)
        {
            model.RequestSource = "هوم‌کر";
            model.Title = string.IsNullOrWhiteSpace(model.Title) ? "درخواست نسخه از هوم‌کر" : model.Title;
        }
        model.PaymentStatus = string.IsNullOrWhiteSpace(model.PaymentStatus) ? "در انتظار پرداخت" : model.PaymentStatus;
        model.PaymentMethod = string.IsNullOrWhiteSpace(model.PaymentMethod) ? "کارت به کارت" : model.PaymentMethod;
        model.FinancialAdjustmentType = string.IsNullOrWhiteSpace(model.FinancialAdjustmentType) ? "دریافت کامل" : model.FinancialAdjustmentType;
        ApplyFinancialAdjustment(model, null);
        model.SmsStatus = string.IsNullOrWhiteSpace(model.SmsStatus) ? "ارسال نشده" : model.SmsStatus;
        ApplyPrescriptionTrackingState(model);
        EnsurePrescriptionIdentity(model);

        _context.PrescriptionRequests.Add(model);
        await _context.SaveChangesAsync();
        await AddAudit(model.PatientId, "ثبت درخواست نسخه", $"درخواست نسخه برای بیمار ثبت شد. وضعیت: {model.Status}", "PrescriptionRequest", model.Id);

        TempData["Success"] = "درخواست نسخه با موفقیت ثبت شد.";
        if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    public async Task<IActionResult> Edit(int id, string? returnUrl = null)
    {
        var model = await _context.PrescriptionRequests.FindAsync(id);
        if (model == null) return NotFound();
        ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        await FillLists();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PrescriptionRequest model, string? returnUrl = null)
    {
        if (id != model.Id) return NotFound();
        ModelState.Remove(nameof(PrescriptionRequest.Patient));
        ModelState.Remove(nameof(PrescriptionRequest.FollowUp));
        ModelState.Remove(nameof(PrescriptionRequest.HomeCareVisit));
        ModelState.Remove(nameof(PrescriptionRequest.MedicalService));
        ModelState.Remove(nameof(PrescriptionRequest.Doctor));
        ModelState.Remove(nameof(PrescriptionRequest.RequestedByUser));
        ModelState.Remove(nameof(PrescriptionRequest.PrescribedByUser));
        ModelState.Remove(nameof(PrescriptionRequest.ExternalReviewedByUser));
        ModelState.Remove(nameof(PrescriptionRequest.FinancialHandledByUser));

        NormalizeFinancialAdjustment(model);
        ValidateFinancialAdjustment(model);

        if (!ModelState.IsValid)
        {
            ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
            await FillLists();
            return View(model);
        }

        var existing = await _context.PrescriptionRequests.FindAsync(id);
        if (existing == null) return NotFound();

        var oldTrackingCode = existing.PrescriptionTrackingCode;
        existing.PatientId = model.PatientId;
        existing.FollowUpId = model.FollowUpId;
        existing.HomeCareVisitId = model.HomeCareVisitId;
        existing.MedicalServiceId = model.MedicalServiceId;
        existing.DoctorId = model.DoctorId;
        existing.Title = model.Title;
        existing.RequestSource = model.RequestSource;
        existing.IsExternalRequest = model.IsExternalRequest;
        existing.CompanionName = model.CompanionName;
        existing.CompanionMobile = model.CompanionMobile;
        existing.CompanionRelation = model.CompanionRelation;
        existing.ExternalRequestToken = model.ExternalRequestToken;
        existing.ExternalReviewedAt = model.ExternalReviewedAt;
        existing.ExternalReviewedByUserId = model.ExternalReviewedByUserId;
        existing.Status = model.Status;
        existing.Priority = model.Priority;
        existing.RequestDate = model.RequestDate;
        existing.RequestDescription = model.RequestDescription;
        existing.InsuranceType = model.InsuranceType;
        existing.Amount = model.Amount;
        existing.PaymentMethod = model.PaymentMethod;
        existing.PaymentStatus = model.PaymentStatus;
        existing.DestinationCardNumber = model.DestinationCardNumber;
        existing.PaymentTrackingNumber = model.PaymentTrackingNumber;
        existing.PaymentDate = model.PaymentDate;
        existing.PaymentDescription = model.PaymentDescription;
        var oldFinancialAdjustment = existing.FinancialAdjustmentType;
        existing.FinancialAdjustmentType = model.FinancialAdjustmentType;
        existing.DiscountAmount = model.DiscountAmount;
        existing.FinancialAdjustmentReason = model.FinancialAdjustmentReason;
        ApplyFinancialAdjustment(existing, oldFinancialAdjustment);
        existing.PrescriptionTrackingCode = model.PrescriptionTrackingCode;
        existing.DoctorNote = model.DoctorNote;
        existing.UpdatedAt = DateTime.Now;

        if (!string.IsNullOrWhiteSpace(model.PrescriptionTrackingCode) && string.IsNullOrWhiteSpace(oldTrackingCode))
        {
            existing.PrescribedAt = DateTime.Now;
            existing.PrescribedByUserId = GetCurrentUserId();
        }
        else
        {
            existing.PrescribedAt = model.PrescribedAt;
            existing.PrescribedByUserId = model.PrescribedByUserId;
        }

        if (existing.IsExternalRequest && existing.ExternalReviewedAt == null && existing.Status != "در انتظار بررسی")
        {
            existing.ExternalReviewedAt = DateTime.Now;
            existing.ExternalReviewedByUserId = GetCurrentUserId();
        }

        var shouldSendTrackingSms = !string.IsNullOrWhiteSpace(existing.PrescriptionTrackingCode) && string.IsNullOrWhiteSpace(oldTrackingCode);

        ApplyPrescriptionTrackingState(existing);
        EnsurePrescriptionIdentity(existing);
        await _context.SaveChangesAsync();

        if (shouldSendTrackingSms)
        {
            var smsResult = await _smsService.SendPrescriptionTrackingCodeAsync(existing.Id, GetCurrentUserId());
            TempData[smsResult.Succeeded ? "Success" : "Warning"] = smsResult.Succeeded
                ? "درخواست نسخه ویرایش شد و پیامک کد رهگیری ثبت/ارسال شد."
                : $"درخواست نسخه ویرایش شد اما ارسال پیامک ناموفق بود: {smsResult.ErrorMessage}";
        }

        await AddAudit(existing.PatientId, "ویرایش درخواست نسخه", $"درخواست نسخه ویرایش شد. وضعیت: {existing.Status}", "PrescriptionRequest", existing.Id);

        if (TempData["Success"] == null && TempData["Warning"] == null)
            TempData["Success"] = "درخواست نسخه با موفقیت ویرایش شد.";
        if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Details), new { id = existing.Id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var model = await _context.PrescriptionRequests
            .Include(x => x.Patient)
            .Include(x => x.FollowUp)
            .Include(x => x.MedicalService)
            .Include(x => x.Doctor)
            .Include(x => x.RequestedByUser)
            .Include(x => x.PrescribedByUser)
            .Include(x => x.ExternalReviewedByUser)
            .Include(x => x.FinancialHandledByUser)
            .Include(x => x.SmsLogs)
                .ThenInclude(x => x.SentByUser)
            .Include(x => x.Attachments)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkSmsSent(int id)
    {
        var model = await _context.PrescriptionRequests.FindAsync(id);
        if (model == null) return NotFound();

        var result = await _smsService.SendPrescriptionTrackingCodeAsync(model.Id, GetCurrentUserId());
        await SavePrescriptionSmsLogAsync(model.Id, result, GetCurrentUserId());
        await AddAudit(model.PatientId, model.SmsStatus == "ارسال موفق" ? "ارسال مجدد پیامک نسخه" : "ارسال پیامک نسخه", result.Succeeded ? "پیامک نسخه ثبت/ارسال شد." : $"ارسال پیامک نسخه ناموفق بود: {result.ErrorMessage}", "PrescriptionRequest", model.Id);
        TempData[result.Succeeded ? "Success" : "Warning"] = result.Succeeded
            ? "پیامک نسخه ثبت/ارسال شد."
            : $"ارسال پیامک ناموفق بود: {result.ErrorMessage}";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSmsRecipientMobile(int id, string? smsRecipientMobile)
    {
        var model = await _context.PrescriptionRequests
            .Include(x => x.Patient)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();

        var normalizedMobile = NormalizeSmsMobile(smsRecipientMobile);
        if (string.IsNullOrWhiteSpace(normalizedMobile))
        {
            TempData["Warning"] = "شماره موبایل مقصد پیامک معتبر نیست.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (!string.IsNullOrWhiteSpace(model.CompanionMobile))
        {
            model.CompanionMobile = normalizedMobile;
        }
        else if (model.Patient != null)
        {
            model.Patient.FollowUpPreferredMobile = normalizedMobile;
            if (string.IsNullOrWhiteSpace(model.Patient.Mobile))
                model.Patient.Mobile = normalizedMobile;
        }

        model.UpdatedAt = DateTime.Now;
        await _context.SaveChangesAsync();
        await AddAudit(model.PatientId, "اصلاح موبایل پیامک نسخه", $"موبایل مقصد پیامک نسخه به {normalizedMobile} تغییر کرد.", "PrescriptionRequest", model.Id);
        TempData["Success"] = "موبایل مقصد پیامک با موفقیت اصلاح شد.";
        return RedirectToAction(nameof(Details), new { id });
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(int id)
    {
        var model = await _context.PrescriptionRequests.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (model == null) return NotFound();
        model.IsDeleted = true;
        model.DeletedAt = DateTime.Now;
        model.DeletedByUserId = GetCurrentUserId();
        model.UpdatedAt = DateTime.Now;
        await _context.SaveChangesAsync();
        await AddAudit(model.PatientId, "آرشیو نسخه", "نسخه بدون حذف فیزیکی آرشیو شد.", "PrescriptionRequest", model.Id);
        TempData["Success"] = "نسخه با موفقیت آرشیو شد.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Report(DateTime? fromDate, DateTime? toDate, string? status, string? smsStatus, string? doctor, string? insurance)
    {
        var query = _context.PrescriptionRequests
            .Where(x => !x.IsDeleted)
            .Include(x => x.Patient)
            .Include(x => x.Doctor)
            .AsQueryable();

        if (fromDate.HasValue) query = query.Where(x => x.RequestDate.Date >= fromDate.Value.Date);
        if (toDate.HasValue) query = query.Where(x => x.RequestDate.Date <= toDate.Value.Date);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        if (!string.IsNullOrWhiteSpace(smsStatus)) query = query.Where(x => x.SmsStatus == smsStatus);
        if (!string.IsNullOrWhiteSpace(doctor)) query = query.Where(x => x.Doctor != null && x.Doctor.FullName.Contains(doctor));
        if (!string.IsNullOrWhiteSpace(insurance)) query = query.Where(x => x.InsuranceType == insurance);

        var items = await query.OrderByDescending(x => x.RequestDate).Take(500).ToListAsync();
        ViewBag.Total = await query.CountAsync();
        ViewBag.SmsSuccess = await query.CountAsync(x => x.SmsStatus == "ارسال موفق" || x.SmsStatus == "ارسال شد");
        ViewBag.SmsFailed = await query.CountAsync(x => x.SmsStatus == "ارسال ناموفق" || x.SmsStatus == "ارسال نشد");
        ViewBag.FreeCount = await query.CountAsync(x => x.FinancialAdjustmentType == "رایگان" || x.PaymentStatus == "رایگان");
        ViewBag.ActiveDoctors = await query.Where(x => x.DoctorId != null).Select(x => x.DoctorId).Distinct().CountAsync();
        ViewBag.ActiveInsurances = await query.Where(x => x.InsuranceType != null && x.InsuranceType != "").Select(x => x.InsuranceType).Distinct().CountAsync();
        ViewBag.StatusOptions = StatusOptions;
        ViewBag.SmsStatusOptions = SmsStatusOptions;
        ViewBag.FromDate = fromDate;
        ViewBag.ToDate = toDate;
        ViewBag.Status = status;
        ViewBag.SmsStatus = smsStatus;
        ViewBag.Doctor = doctor;
        ViewBag.Insurance = insurance;
        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> Print(int id)
    {
        return await OpenPrescriptionPublicViewByIdAsync(id, autoPrint: true);
    }

    [HttpGet]
    public async Task<IActionResult> Pdf(int id)
    {
        return await OpenPrescriptionPublicViewByIdAsync(id, autoPrint: true);
    }

    [AllowAnonymous]
    [HttpGet("/rx/{token}")]
    public async Task<IActionResult> PublicView(string token, bool autoPrint = false)
    {
        if (string.IsNullOrWhiteSpace(token)) return NotFound();
        var model = await _context.PrescriptionRequests
            .Include(x => x.Patient)
            .Include(x => x.Doctor)
            .FirstOrDefaultAsync(x => x.PublicViewToken == token && !x.IsDeleted && !x.IsPublicViewTokenRevoked);
        if (model == null) return NotFound();
        if (model.PublicViewTokenExpiresAt.HasValue && model.PublicViewTokenExpiresAt.Value < DateTime.Now)
            return Content("لینک مشاهده نسخه منقضی شده است.");

        ViewBag.AutoPrint = autoPrint;
        return View(model);
    }

    private async Task<IActionResult> OpenPrescriptionPublicViewByIdAsync(int id, bool autoPrint)
    {
        var model = await _context.PrescriptionRequests
            .Include(x => x.Patient)
            .Include(x => x.Doctor)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

        if (model == null) return NotFound();

        EnsurePrescriptionIdentity(model);
        if (model.IsPublicViewTokenRevoked)
        {
            model.PublicViewToken = GenerateSecureToken();
            model.IsPublicViewTokenRevoked = false;
        }

        if (!model.PublicViewTokenExpiresAt.HasValue || model.PublicViewTokenExpiresAt.Value < DateTime.Now)
            model.PublicViewTokenExpiresAt = DateTime.Now.AddDays(30);

        model.UpdatedAt = DateTime.Now;
        await _context.SaveChangesAsync();

        await AddAudit(model.PatientId, autoPrint ? "چاپ/ PDF نسخه" : "مشاهده عمومی نسخه", "لینک امن نسخه برای چاپ یا PDF باز شد.", "PrescriptionRequest", model.Id);

        return View("PublicView", model);
    }

    private async Task FillLists()
    {
        ViewBag.PatientId = new SelectList(await _context.Patients.OrderBy(x => x.LastName).ThenBy(x => x.FirstName).ToListAsync(), "Id", "FullNameWithNationalCode");
        ViewBag.FollowUpId = new SelectList(await _context.FollowUps.Include(x => x.Patient).OrderByDescending(x => x.FollowUpDate).Take(200).ToListAsync(), "Id", "Subject");
        ViewBag.MedicalServiceId = new SelectList(await _context.MedicalServices.Where(x => x.IsActive).OrderBy(x => x.Title).ToListAsync(), "Id", "Title");
        ViewBag.DoctorId = new SelectList(await _context.Doctors.Where(x => x.IsActive).OrderBy(x => x.FullName).ToListAsync(), "Id", "FullName");
        ViewBag.StatusOptions = StatusOptions;
        ViewBag.PaymentStatusOptions = PaymentStatusOptions;
        ViewBag.SmsStatusOptions = SmsStatusOptions;
        ViewBag.InsuranceOptions = await _context.PrescriptionRequests.Where(x => !x.IsDeleted && x.InsuranceType != null && x.InsuranceType != "").Select(x => x.InsuranceType!).Distinct().OrderBy(x => x).ToListAsync();
        ViewBag.PaymentMethodOptions = PaymentMethodOptions;
        ViewBag.FinancialAdjustmentOptions = FinancialAdjustmentOptions;
        ViewBag.PriorityOptions = new[] { "عادی", "مهم", "فوری" };
        ViewBag.InsuranceTypes = new SelectList(await _context.SettingOptions.Where(x => x.GroupKey == "InsuranceTypes" && x.IsActive).OrderBy(x => x.SortOrder).ThenBy(x => x.Title).Select(x => string.IsNullOrWhiteSpace(x.Value) ? x.Title : x.Value).ToListAsync());
    }

    private void NormalizePublicRequest(PublicPrescriptionRequestViewModel model)
    {
        model.PatientFirstName = string.IsNullOrWhiteSpace(model.PatientFirstName) ? null : model.PatientFirstName.Trim();
        model.PatientLastName = string.IsNullOrWhiteSpace(model.PatientLastName) ? null : model.PatientLastName.Trim();
        model.PatientNationalCode = (model.PatientNationalCode ?? string.Empty).Trim();
        model.PatientMobile = (model.PatientMobile ?? string.Empty).Trim();
        model.InsuranceType = (model.InsuranceType ?? string.Empty).Trim();
        model.InsuranceOtherTitle = string.IsNullOrWhiteSpace(model.InsuranceOtherTitle) ? null : model.InsuranceOtherTitle.Trim();
        if (model.InsuranceType != "سایر") model.InsuranceOtherTitle = null;
        model.CompanionName = string.IsNullOrWhiteSpace(model.CompanionName) ? null : model.CompanionName.Trim();
        model.CompanionMobile = string.IsNullOrWhiteSpace(model.CompanionMobile) ? null : model.CompanionMobile.Trim();
        model.CompanionRelation = string.IsNullOrWhiteSpace(model.CompanionRelation) ? null : model.CompanionRelation.Trim();
        if (!model.IsCompanionRequest)
        {
            model.CompanionName = null;
            model.CompanionMobile = null;
            model.CompanionRelation = null;
        }
        model.PaymentTrackingNumber = string.IsNullOrWhiteSpace(model.PaymentTrackingNumber) ? null : model.PaymentTrackingNumber.Trim();
        model.RequestDescription = string.IsNullOrWhiteSpace(model.RequestDescription) ? null : model.RequestDescription.Trim();
    }

    private async Task<Patient> FindOrCreatePatientForPublicRequest(PublicPrescriptionRequestViewModel model)
    {
        Patient? patient = null;
        if (!string.IsNullOrWhiteSpace(model.PatientNationalCode))
        {
            patient = await _context.Patients.FirstOrDefaultAsync(x => x.NationalCode == model.PatientNationalCode);
        }

        patient ??= await _context.Patients.FirstOrDefaultAsync(x => x.Mobile == model.PatientMobile);

        var firstName = string.IsNullOrWhiteSpace(model.PatientFirstName) ? "بیمار" : model.PatientFirstName;
        var lastName = string.IsNullOrWhiteSpace(model.PatientLastName)
            ? (!string.IsNullOrWhiteSpace(model.PatientNationalCode) ? model.PatientNationalCode : model.PatientMobile)
            : model.PatientLastName;

        if (patient != null)
        {
            if (string.IsNullOrWhiteSpace(patient.Mobile)) patient.Mobile = model.PatientMobile;
            if (string.IsNullOrWhiteSpace(patient.FollowUpPreferredMobile)) patient.FollowUpPreferredMobile = model.PatientMobile;
            if (model.IsCompanionRequest)
            {
                if (string.IsNullOrWhiteSpace(patient.FollowUpContactName)) patient.FollowUpContactName = model.CompanionName;
                if (string.IsNullOrWhiteSpace(patient.FollowUpContactRelation)) patient.FollowUpContactRelation = model.CompanionRelation;
            }
            await _context.SaveChangesAsync();
            return patient;
        }

        patient = new Patient
        {
            FirstName = firstName,
            LastName = lastName,
            NationalCode = model.PatientNationalCode,
            Mobile = model.PatientMobile,
            FollowUpPreferredMobile = model.PatientMobile,
            FollowUpContactName = model.IsCompanionRequest ? model.CompanionName : null,
            FollowUpContactRelation = model.IsCompanionRequest ? model.CompanionRelation : null,
            EntrySource = "فرم عمومی درخواست نسخه",
            NavigationStatus = "جدید",
            CreatedAt = DateTime.Now
        };
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();
        return patient;
    }


    private void ValidatePublicPrescriptionMinimumContent(PublicPrescriptionRequestViewModel model)
    {
        var hasDescription = !string.IsNullOrWhiteSpace(model.RequestDescription);
        var hasPrescriptionFile = model.PrescriptionFiles != null && model.PrescriptionFiles.Any(x => x != null && x.Length > 0);

        if (!hasDescription && !hasPrescriptionFile)
        {
            const string message = "لطفاً حداقل توضیحات نسخه را وارد کنید یا یک فایل ضمیمه مانند تصویر کاردکس/مدارک پزشکی بارگذاری کنید.";
            ModelState.AddModelError(nameof(model.RequestDescription), message);
            ModelState.AddModelError(nameof(model.PrescriptionFiles), "حداقل یکی از دو مورد توضیحات نسخه یا فایل ضمیمه الزامی است.");
        }
    }

    private void ValidatePublicReceipt(PublicPrescriptionRequestViewModel model)
    {
        var file = model.PaymentReceiptFile;
        if (file == null || file.Length == 0) return;

        const long maxSize = 3 * 1024 * 1024;
        if (file.Length > maxSize)
        {
            ModelState.AddModelError(nameof(model.PaymentReceiptFile), "حجم تصویر فیش نباید بیشتر از ۳ مگابایت باشد.");
            return;
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowedExtensions = new HashSet<string> { ".jpg", ".jpeg", ".png", ".webp", ".pdf" };
        if (!allowedExtensions.Contains(extension))
        {
            ModelState.AddModelError(nameof(model.PaymentReceiptFile), "فرمت مجاز فیش: jpg، png، webp یا pdf است.");
        }
    }

    private void ValidatePublicPrescriptionFiles(PublicPrescriptionRequestViewModel model)
    {
        if (model.PrescriptionFiles == null || !model.PrescriptionFiles.Any()) return;

        const long maxSingleFileSize = 6 * 1024 * 1024;
        const long maxTotalFileSize = 20 * 1024 * 1024;
        var allowedExtensions = new HashSet<string> { ".jpg", ".jpeg", ".png", ".webp", ".pdf" };
        var files = model.PrescriptionFiles.Where(x => x != null && x.Length > 0).ToList();

        if (files.Count > 8)
        {
            ModelState.AddModelError(nameof(model.PrescriptionFiles), "حداکثر ۸ فایل برای مدارک نسخه قابل بارگذاری است.");
            return;
        }

        if (files.Sum(x => x.Length) > maxTotalFileSize)
        {
            ModelState.AddModelError(nameof(model.PrescriptionFiles), "حجم مجموع فایل‌های نسخه نباید بیشتر از ۲۰ مگابایت باشد.");
            return;
        }

        foreach (var file in files)
        {
            if (file.Length > maxSingleFileSize)
            {
                ModelState.AddModelError(nameof(model.PrescriptionFiles), $"حجم فایل {file.FileName} نباید بیشتر از ۶ مگابایت باشد.");
                continue;
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
            {
                ModelState.AddModelError(nameof(model.PrescriptionFiles), "فرمت مجاز مدارک نسخه: jpg، png، webp یا pdf است.");
            }
        }
    }

    private async Task SavePublicPaymentReceiptAsync(IFormFile file, PrescriptionRequest request)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var uploadRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "prescription-receipts");
        Directory.CreateDirectory(uploadRoot);

        var safeFileName = $"rx-{request.Id}-{Guid.NewGuid():N}{extension}";
        var physicalPath = Path.Combine(uploadRoot, safeFileName);
        await using (var stream = System.IO.File.Create(physicalPath))
        {
            await file.CopyToAsync(stream);
        }

        request.PaymentReceiptFileName = Path.GetFileName(file.FileName);
        request.PaymentReceiptFilePath = $"/uploads/prescription-receipts/{safeFileName}";
        request.PaymentReceiptContentType = file.ContentType;
        request.PaymentReceiptFileSize = file.Length;
    }

    private async Task SavePublicPrescriptionFilesAsync(IEnumerable<IFormFile> files, PrescriptionRequest request)
    {
        var uploadRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "prescription-request-files");
        Directory.CreateDirectory(uploadRoot);

        foreach (var file in files.Where(x => x != null && x.Length > 0))
        {
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var safeFileName = $"rx-file-{request.Id}-{Guid.NewGuid():N}{extension}";
            var physicalPath = Path.Combine(uploadRoot, safeFileName);
            await using (var stream = System.IO.File.Create(physicalPath))
            {
                await file.CopyToAsync(stream);
            }

            _context.PrescriptionRequestAttachments.Add(new PrescriptionRequestAttachment
            {
                PrescriptionRequestId = request.Id,
                PatientId = request.PatientId,
                OriginalFileName = Path.GetFileName(file.FileName),
                FilePath = $"/uploads/prescription-request-files/{safeFileName}",
                ContentType = file.ContentType,
                FileSize = file.Length,
                AttachmentType = "مدرک نسخه / کاردکس",
                CreatedAt = DateTime.Now
            });
        }
    }


    private async Task FillPublicPrescriptionListsAsync()
    {
        var insuranceTypes = await _context.SettingOptions
            .Where(x => x.GroupKey == "InsuranceTypes" && x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Title)
            .Select(x => string.IsNullOrWhiteSpace(x.Value) ? x.Title : x.Value)
            .ToListAsync();

        if (!insuranceTypes.Any())
        {
            insuranceTypes = new List<string> { "تامین اجتماعی", "خدمات درمانی", "نیروهای مسلح", "سلامت", "سایر" };
        }

        ViewBag.InsuranceTypes = new SelectList(insuranceTypes);
    }

    private async Task FillPublicPaymentInfoAsync(PublicPrescriptionRequestViewModel model)
    {
        var paymentInfo = await GetPaymentInfoAsync();
        model.DestinationCardNumber = paymentInfo.CardNumber;
        model.PaymentBankName = paymentInfo.BankName;
        model.PaymentAccountOwner = paymentInfo.AccountOwner;
        model.PaymentIban = paymentInfo.Iban;
        model.PaymentAccountNumber = paymentInfo.AccountNumber;
        model.PaymentGuideText = paymentInfo.GuideText;
    }

    private async Task<PaymentInfoSnapshot> GetPaymentInfoAsync()
    {
        var items = await _context.SettingOptions
            .Where(x => x.GroupKey == "PaymentInfo" && x.IsActive)
            .ToListAsync();

        string? GetValue(params string[] titles)
        {
            var item = items
                .OrderBy(x => x.SortOrder)
                .FirstOrDefault(x => titles.Any(t => x.Title == t || x.Value == t || x.Description == t));
            if (item == null) return null;
            var value = item.Value;
            if (string.IsNullOrWhiteSpace(value) || titles.Contains(value))
                value = item.Description;
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        // سازگاری با تنظیمات قدیمی، اگر قبلاً شماره کارت با کلیدهای پراکنده ذخیره شده باشد.
        var legacyCard = await GetLegacyPaymentDestinationCardNumberAsync();

        return new PaymentInfoSnapshot(
            BankName: GetValue("نام بانک", "BankName", "Payment.BankName"),
            AccountOwner: GetValue("نام صاحب حساب", "صاحب حساب", "AccountOwner", "Payment.AccountOwner"),
            CardNumber: GetValue("شماره کارت", "CardNumber", "Payment.CardNumber") ?? legacyCard,
            Iban: GetValue("شماره شبا", "شبا", "IBAN", "Payment.IBAN"),
            AccountNumber: GetValue("شماره حساب", "AccountNumber", "Payment.AccountNumber"),
            GuideText: GetValue("متن راهنمای پرداخت", "راهنمای پرداخت", "Payment.GuideText")
        );
    }

    private async Task<string?> GetLegacyPaymentDestinationCardNumberAsync()
    {
        var keys = new[] { "PrescriptionPaymentCardNumber", "Sms.PaymentCardNumber", "Payment.CardNumber", "DestinationCardNumber" };
        foreach (var key in keys)
        {
            var value = await _context.SettingOptions
                .Where(x => x.GroupKey == "SystemSettings" || x.GroupKey == "Payment" || x.GroupKey == "Sms" || x.GroupKey == "Prescription")
                .Where(x => x.Title == key || x.Value == key || x.Description == key)
                .Select(x => x.Value)
                .FirstOrDefaultAsync();
            if (!string.IsNullOrWhiteSpace(value)) return value.Trim();
        }
        return null;
    }

    private record PaymentInfoSnapshot(string? BankName, string? AccountOwner, string? CardNumber, string? Iban, string? AccountNumber, string? GuideText);


    private void NormalizeFinancialAdjustment(PrescriptionRequest model)
    {
        model.FinancialAdjustmentType = string.IsNullOrWhiteSpace(model.FinancialAdjustmentType) ? "دریافت کامل" : model.FinancialAdjustmentType.Trim();
        model.FinancialAdjustmentReason = string.IsNullOrWhiteSpace(model.FinancialAdjustmentReason) ? null : model.FinancialAdjustmentReason.Trim();
        if (model.FinancialAdjustmentType != "دارای تخفیف") model.DiscountAmount = null;
        if (model.FinancialAdjustmentType == "دریافت کامل") model.FinancialAdjustmentReason = null;
    }

    private void ValidateFinancialAdjustment(PrescriptionRequest model)
    {
        if (model.FinancialAdjustmentType is "رایگان" or "دارای تخفیف" && string.IsNullOrWhiteSpace(model.FinancialAdjustmentReason))
        {
            ModelState.AddModelError(nameof(model.FinancialAdjustmentReason), "برای رایگان یا تخفیف، ثبت دلیل الزامی است.");
        }
        if (model.FinancialAdjustmentType == "دارای تخفیف" && (!model.DiscountAmount.HasValue || model.DiscountAmount <= 0))
        {
            ModelState.AddModelError(nameof(model.DiscountAmount), "برای تخفیف، مبلغ تخفیف را وارد کنید.");
        }
        if (model.FinancialAdjustmentType == "دارای تخفیف" && model.DiscountAmount.HasValue && model.DiscountAmount > model.Amount)
        {
            ModelState.AddModelError(nameof(model.DiscountAmount), "مبلغ تخفیف نمی‌تواند بیشتر از مبلغ خدمت باشد.");
        }
    }

    private void ApplyFinancialAdjustment(PrescriptionRequest model, string? oldFinancialAdjustmentType)
    {
        var changed = oldFinancialAdjustmentType == null || oldFinancialAdjustmentType != model.FinancialAdjustmentType;
        if (model.FinancialAdjustmentType == "رایگان")
        {
            model.PaymentMethod = "رایگان";
            model.PaymentStatus = "رایگان";
            model.DiscountAmount = null;
        }
        else if (model.FinancialAdjustmentType == "دارای تخفیف")
        {
            model.PaymentStatus = string.IsNullOrWhiteSpace(model.PaymentStatus) || model.PaymentStatus == "رایگان" ? "در انتظار پرداخت" : model.PaymentStatus;
            model.PaymentMethod = model.PaymentMethod == "رایگان" ? "کارت به کارت" : model.PaymentMethod;
        }
        else
        {
            model.FinancialAdjustmentType = "دریافت کامل";
            model.DiscountAmount = null;
            model.FinancialAdjustmentReason = null;
            if (model.PaymentMethod == "رایگان") model.PaymentMethod = "کارت به کارت";
            if (model.PaymentStatus == "رایگان") model.PaymentStatus = "در انتظار پرداخت";
        }

        if (changed && model.FinancialAdjustmentType != "دریافت کامل")
        {
            model.FinancialHandledAt = DateTime.Now;
            model.FinancialHandledByUserId = GetCurrentUserId();
        }
    }

    private static string? NormalizeQueue(string? queue)
    {
        if (string.IsNullOrWhiteSpace(queue)) return null;
        queue = queue.Trim().ToLowerInvariant();
        return queue is "new" or "doctor" or "payment" or "sms" or "external" or "closed" ? queue : null;
    }


    private string BuildPublicTrackingLink(string token)
    {
        var url = Url.Action(nameof(PublicStatus), "PrescriptionRequests", new { code = token }, Request.Scheme);
        return string.IsNullOrWhiteSpace(url) ? $"/rx/status?code={Uri.EscapeDataString(token)}" : url;
    }

    private static string GeneratePublicTrackingToken()
    {
        return $"RX-{DateTime.Now:yyMMdd}-{Random.Shared.Next(100000, 999999)}";
    }

    private void ApplyPrescriptionTrackingState(PrescriptionRequest model)
    {
        if (!string.IsNullOrWhiteSpace(model.PrescriptionTrackingCode))
        {
            model.PrescriptionTrackingCode = model.PrescriptionTrackingCode.Trim();
            model.Status = "نسخه ثبت شد";
            model.PrescriptionStatus = PrescriptionStatus.ReadyToSend;
            EnsurePrescriptionIdentity(model);
            model.SmsText = _prescriptionService.BuildTrackingSms(model);
            if (model.SmsStatus == "ارسال نشده")
                model.SmsStatus = "در صف ارسال";
            if (model.PrescriptionSmsStatus == PrescriptionSmsStatus.NotSent)
                model.PrescriptionSmsStatus = PrescriptionSmsStatus.Queued;
        }
    }

    private static string? NormalizeSmsMobile(string? mobile)
    {
        if (string.IsNullOrWhiteSpace(mobile)) return null;
        var normalized = mobile.Trim().Replace(" ", string.Empty).Replace("-", string.Empty);
        return normalized;
    }


    private void EnsurePrescriptionIdentity(PrescriptionRequest model)
    {
        if (model == null) return;

        if (string.IsNullOrWhiteSpace(model.PrescriptionNumber))
            model.PrescriptionNumber = GeneratePrescriptionNumber();

        if (string.IsNullOrWhiteSpace(model.PublicViewToken))
            model.PublicViewToken = GenerateSecureToken();

        if (!model.PublicViewTokenExpiresAt.HasValue)
            model.PublicViewTokenExpiresAt = DateTime.Now.AddDays(30);

        if (string.IsNullOrWhiteSpace(model.SmsStatus))
            model.SmsStatus = "ارسال نشده";

        if (model.PrescriptionStatus == PrescriptionStatus.Draft && !string.IsNullOrWhiteSpace(model.PrescriptionTrackingCode))
            model.PrescriptionStatus = PrescriptionStatus.ReadyToSend;
    }

    private async Task SavePrescriptionSmsLogAsync(int prescriptionRequestId, SmsSendResult result, int? sentByUserId)
    {
        var request = await _context.PrescriptionRequests
            .Include(x => x.Patient)
            .FirstOrDefaultAsync(x => x.Id == prescriptionRequestId);

        if (request == null) return;

        var mobile = request.CompanionMobile;
        if (string.IsNullOrWhiteSpace(mobile)) mobile = request.Patient?.FollowUpPreferredMobile;
        if (string.IsNullOrWhiteSpace(mobile)) mobile = request.Patient?.Mobile;

        _context.PrescriptionSmsLogs.Add(new PrescriptionSmsLog
        {
            PrescriptionRequestId = request.Id,
            PatientId = request.PatientId,
            Mobile = NormalizeSmsMobile(mobile) ?? string.Empty,
            Message = request.SmsText ?? _prescriptionService.BuildTrackingSms(request),
            Provider = "ملی پیامک",
            Status = result.Succeeded ? "ارسال موفق" : "ارسال ناموفق",
            ErrorMessage = result.ErrorMessage,
            TrackingCode = result.ProviderMessageId ?? result.ProviderStatusCode ?? result.LogId?.ToString(),
            ProviderResponse = result.ProviderResponse,
            SentByUserId = sentByUserId,
            CreatedAt = DateTime.Now
        });

        await _context.SaveChangesAsync();
    }

    private static string GeneratePrescriptionNumber()
    {
        return $"RX-{DateTime.Now:yyyyMMdd-HHmmss}-{Random.Shared.Next(1000, 9999)}";
    }

    private static string GenerateSecureToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(16);
        return Convert.ToBase64String(bytes)
            .Replace("+", "")
            .Replace("/", "")
            .Replace("=", "");
    }

    private int? GetCurrentUserId()
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idValue, out var id) ? id : null;
    }

    private async Task AddAudit(int patientId, string action, string description, string entityName, int entityId)
    {
        await _auditLogService.LogAsync(action, description, entityName, entityId, patientId);
    }

    private static readonly string[] StatusOptions = { "ثبت درخواست", "در انتظار بررسی", "در انتظار پزشک", "در حال نسخه‌نویسی", "نسخه ثبت شد", "در انتظار پرداخت", "پرداخت شد", "مختومه", "لغو شده", "منقضی", "رد شد" };
    private static readonly string[] PaymentStatusOptions = { "در انتظار پرداخت", "پرداخت شد", "نیازمند بررسی", "لغو شده", "رایگان" };
    private static readonly string[] SmsStatusOptions = { "ارسال نشده", "در صف ارسال", "آماده ارسال", "ارسال موفق", "ارسال ناموفق", "ارسال شد", "ارسال نشد", "منقضی" };
    private static readonly string[] PaymentMethodOptions = { "کارت به کارت", "نقدی", "کارتخوان", "رایگان", "درگاه پرداخت" };
    private static readonly string[] FinancialAdjustmentOptions = { "دریافت کامل", "رایگان", "دارای تخفیف" };
}
