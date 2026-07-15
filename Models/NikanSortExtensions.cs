using System.Linq.Expressions;

namespace NikanCRM.Models;

public static class NikanSortExtensions
{
    public static IQueryable<T> ApplyNikanSort<T>(
        this IQueryable<T> query,
        string? sortBy,
        string? sortDir,
        Func<IQueryable<T>, IOrderedQueryable<T>> defaultSort)
    {
        var selector = GetSelector<T>(Normalize(sortBy));
        if (selector == null) return defaultSort(query);
        var desc = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
        return desc ? query.OrderByDescending(selector) : query.OrderBy(selector);
    }

    private static Expression<Func<T, object>>? GetSelector<T>(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        var type = typeof(T);

        if (type == typeof(Patient)) return (Expression<Func<T, object>>?)(object?)PatientSelector(key);
        if (type == typeof(PatientHospitalization)) return (Expression<Func<T, object>>?)(object?)HospitalizationSelector(key);
        if (type == typeof(Doctor)) return (Expression<Func<T, object>>?)(object?)DoctorSelector(key);
        if (type == typeof(MedicalService)) return (Expression<Func<T, object>>?)(object?)ServiceSelector(key);
        if (type == typeof(Appointment)) return (Expression<Func<T, object>>?)(object?)AppointmentSelector(key);
        if (type == typeof(FollowUp)) return (Expression<Func<T, object>>?)(object?)FollowUpSelector(key);
        if (type == typeof(PatientServiceRecord)) return (Expression<Func<T, object>>?)(object?)PatientServiceSelector(key);
        if (type == typeof(PatientLabTest)) return (Expression<Func<T, object>>?)(object?)LabTestSelector(key);
        if (type == typeof(PatientReferral)) return (Expression<Func<T, object>>?)(object?)ReferralSelector(key);
        if (type == typeof(HomeCarePlan)) return (Expression<Func<T, object>>?)(object?)HomeCareSelector(key);
        if (type == typeof(Referrer)) return (Expression<Func<T, object>>?)(object?)ReferrerSelector(key);
        if (type == typeof(ReferrerPayment)) return (Expression<Func<T, object>>?)(object?)ReferrerPaymentSelector(key);
        if (type == typeof(InternalNotification)) return (Expression<Func<T, object>>?)(object?)NotificationSelector(key);
        if (type == typeof(SettingOption)) return (Expression<Func<T, object>>?)(object?)SettingOptionSelector(key);
        if (type == typeof(AppUser)) return (Expression<Func<T, object>>?)(object?)UserSelector(key);
        if (type == typeof(HospitalDepartment)) return (Expression<Func<T, object>>?)(object?)HospitalDepartmentSelector(key);

        return null;
    }

    private static Expression<Func<Patient, object>>? PatientSelector(string key) => key switch
    {
        "بیمار" or "نام" or "نامبیمار" => x => x.LastName + " " + x.FirstName,
        "موبایل" or "شمارههمراه" => x => x.Mobile,
        "کدملی" => x => x.NationalCode ?? "",
        "منبعورودمعرف" or "منبعورود" or "معرف" => x => x.EntrySource + " " + (x.Referrer != null ? x.Referrer.FullName : ""),
        "وضعیتراهبری" or "وضعیت" => x => x.NavigationStatus,
        "مسئول" or "مسئولراهبری" => x => x.NavigatorUser != null ? x.NavigatorUser.FullName : "",
        "تاریثبت" or "ثبت" => x => x.CreatedAt,
        _ => null
    };

    private static Expression<Func<PatientHospitalization, object>>? HospitalizationSelector(string key) => key switch
    {
        "بیمار" or "نامبیمار" => x => x.Patient != null ? x.Patient.LastName + " " + x.Patient.FirstName : "",
        "بیمارستان" or "نامبیمارستان" => x => x.HospitalName,
        "بخش" or "بخشستری" => x => x.WardName ?? "",
        "پزشک" or "پزشکمعالج" => x => x.Doctor != null ? x.Doctor.FullName : "",
        "تاریخبستری" => x => x.AdmissionDate ?? DateTime.MinValue,
        "تاریخترخیص" => x => x.DischargeDate ?? DateTime.MinValue,
        "وضعیت" => x => x.Status,
        "علتبستری" => x => x.Reason ?? "",
        "تشخیص" or "تشخیصنهایی" => x => x.FinalDiagnosis ?? "",
        "توضیحات" => x => x.Description ?? "",
        "تاریثبت" or "ثبت" => x => x.CreatedAt,
        _ => null
    };

    private static Expression<Func<Doctor, object>>? DoctorSelector(string key) => key switch
    {
        "پزشک" or "نام" or "نامپزشک" => x => x.FullName,
        "تخصص" => x => x.Specialty ?? "",
        "موبایل" => x => x.Mobile ?? "",
        "وضعیت" => x => x.IsActive,
        _ => null
    };

    private static Expression<Func<MedicalService, object>>? ServiceSelector(string key) => key switch
    {
        "خدمت" or "نامخدمت" or "عنوان" => x => x.Title,
        "قیمت" or "مبلغ" => x => x.Price,
        "مدت" or "مدتزمان" => x => x.DurationMinutes,
        "وضعیت" => x => x.IsActive,
        _ => null
    };

    private static Expression<Func<Appointment, object>>? AppointmentSelector(string key) => key switch
    {
        "بیمار" => x => x.Patient != null ? x.Patient.LastName + " " + x.Patient.FirstName : "",
        "پزشک" => x => x.Doctor != null ? x.Doctor.FullName : "",
        "خدمت" => x => x.MedicalService != null ? x.MedicalService.Title : "",
        "تاریخ" or "تاریخنوبت" => x => x.AppointmentDate,
        "وضعیت" => x => x.Status,
        "تاریثبت" or "ثبت" => x => x.CreatedAt,
        _ => null
    };

    private static Expression<Func<FollowUp, object>>? FollowUpSelector(string key) => key switch
    {
        "بیمار" => x => x.Patient != null ? x.Patient.LastName + " " + x.Patient.FirstName : "",
        "موضوع" or "عنوان" or "نوعفالوآپ" or "نوعفالواپ" => x => x.Subject,
        "تاریخ" or "موعد" or "تاریخموعد" or "تاریخفالوآپ" or "تاریخفالواپ" or "2" => x => x.FollowUpDate,
        "وضعیت" => x => x.Status,
        "مسئول" or "ارجاعشدهبه" => x => x.AssignedToUser != null ? x.AssignedToUser.FullName : "",
        "نتیجه" => x => x.Result ?? "",
        "تاریخبعدی" or "تاریخفالوآپبعدی" or "تاریخفالواپبعدی" => x => x.NextFollowUpDate ?? DateTime.MinValue,
        "تاریثبت" or "ثبت" => x => x.CreatedAt,
        _ => null
    };

    private static Expression<Func<PatientServiceRecord, object>>? PatientServiceSelector(string key) => key switch
    {
        "بیمار" => x => x.Patient != null ? x.Patient.LastName + " " + x.Patient.FirstName : "",
        "خدمت" => x => x.MedicalService != null ? x.MedicalService.Title : "",
        "تاریخ" or "تاریخخدمت" => x => x.ServiceDate,
        "وضعیت" => x => x.Status,
        "مبلغ" or "قیمت" => x => x.Price ?? 0,
        "ثبتکننده" or "کاربر" => x => x.CreatedBy ?? "",
        "تاریثبت" or "ثبت" => x => x.CreatedAt,
        _ => null
    };

    private static Expression<Func<PatientLabTest, object>>? LabTestSelector(string key) => key switch
    {
        "بیمار" => x => x.Patient != null ? x.Patient.LastName + " " + x.Patient.FirstName : "",
        "آزمایش" or "نامآزمایش" => x => x.TestName,
        "تاریخ" or "تاریخآزمایش" => x => x.TestDate,
        "مقدار" => x => x.Value,
        "واحد" => x => x.Unit ?? "",
        "محدودهمرجع" => x => x.ReferenceRange ?? "",
        "تاریثبت" or "ثبت" => x => x.CreatedAt,
        _ => null
    };

    private static Expression<Func<PatientReferral, object>>? ReferralSelector(string key) => key switch
    {
        "بیمار" => x => x.Patient != null ? x.Patient.LastName + " " + x.Patient.FirstName : "",
        "نوع" or "نوعارجاع" or "مسیر" => x => x.ReferralType,
        "عنوان" => x => x.Title ?? "",
        "واحدمقصد" or "مقصد" => x => x.DestinationUnit ?? "",
        "مسئول" => x => x.AssignedToUser != null ? x.AssignedToUser.FullName : "",
        "اولویت" => x => x.Priority,
        "وضعیت" => x => x.Status,
        "تاریخارجاع" or "تاریخ" => x => x.ReferralDate,
        "مهلت" or "تاریخسررسید" => x => x.DueDate ?? DateTime.MinValue,
        "تاریخانجام" => x => x.CompletedAt ?? DateTime.MinValue,
        "تاریثبت" or "ثبت" => x => x.CreatedAt,
        _ => null
    };

    private static Expression<Func<HomeCarePlan, object>>? HomeCareSelector(string key) => key switch
    {
        "بیمار" => x => x.Patient != null ? x.Patient.LastName + " " + x.Patient.FirstName : "",
        "نوع" or "نوعهومکر" => x => x.HomeCareType,
        "شرکت" => x => x.CompanyName,
        "پرستار" => x => x.NurseName,
        "مسئول" => x => x.ResponsibleUser != null ? x.ResponsibleUser.FullName : "",
        "شروع" or "تاریخشروع" => x => x.StartDate,
        "پایان" or "تاریخپایان" => x => x.EndDate ?? DateTime.MinValue,
        "وضعیت" => x => x.Status,
        "اولویت" => x => x.Priority,
        "تاریثبت" or "ثبت" => x => x.CreatedAt,
        _ => null
    };

    private static Expression<Func<Referrer, object>>? ReferrerSelector(string key) => key switch
    {
        "معرف" or "نام" or "ناممعرف" => x => x.FullName,
        "نوع" or "نوعمعرف" => x => x.ReferrerType,
        "موبایل" => x => x.Mobile ?? "",
        "بانک" => x => x.BankName ?? "",
        "وضعیت" => x => x.IsActive,
        "پرداختپذیر" => x => x.IsPayable,
        "تاریثبت" or "ثبت" => x => x.CreatedAt,
        _ => null
    };

    private static Expression<Func<ReferrerPayment, object>>? ReferrerPaymentSelector(string key) => key switch
    {
        "معرف" => x => x.Referrer != null ? x.Referrer.FullName : "",
        "بیمار" => x => x.Patient != null ? x.Patient.LastName + " " + x.Patient.FirstName : "",
        "علتپرداخت" or "علت" => x => x.PaymentReason,
        "مبلغ" => x => x.Amount,
        "تاریخواریز" or "تاریخپرداخت" or "تاریخ" => x => x.PaymentDate ?? DateTime.MinValue,
        "بانک" => x => x.BankName ?? "",
        "کدرهگیری" => x => x.TrackingCode ?? "",
        "وضعیت" => x => x.Status,
        "ثبتکننده" => x => x.CreatedByUser != null ? x.CreatedByUser.FullName : "",
        "تاریثبت" or "ثبت" => x => x.CreatedAt,
        _ => null
    };

    private static Expression<Func<InternalNotification, object>>? NotificationSelector(string key) => key switch
    {
        "عنوان" => x => x.Title,
        "پیام" => x => x.Message,
        "بیمار" => x => x.Patient != null ? x.Patient.LastName + " " + x.Patient.FirstName : "",
        "کاربر" or "گیرنده" => x => x.AssignedToUser != null ? x.AssignedToUser.FullName : "",
        "اولویت" => x => x.Priority,
        "خواندهشده" or "وضعیت" => x => x.IsRead,
        "تاریخ" or "تاریثبت" => x => x.CreatedAt,
        _ => null
    };

    private static Expression<Func<SettingOption, object>>? SettingOptionSelector(string key) => key switch
    {
        "گروه" => x => x.GroupKey,
        "عنوان" or "نام" => x => x.Title,
        "مقدار" => x => x.Value,
        "ترتیب" => x => x.SortOrder,
        "وضعیت" => x => x.IsActive,
        "تاریثبت" or "ثبت" => x => x.CreatedAt,
        _ => null
    };

    private static Expression<Func<AppUser, object>>? UserSelector(string key) => key switch
    {
        "نام" or "کاربر" => x => x.FullName,
        "نامکاربری" => x => x.Username,
        "موبایل" => x => x.Mobile ?? "",
        "نقش" => x => x.Role,
        "حوزهخدمات" => x => x.ServiceDomains ?? "",
        "وضعیت" => x => x.IsActive,
        "تاریثبت" or "ثبت" => x => x.CreatedAt,
        _ => null
    };

    private static Expression<Func<HospitalDepartment, object>>? HospitalDepartmentSelector(string key) => key switch
    {
        "بخش" or "عنوان" => x => x.Title,
        "ترتیب" => x => x.SortOrder,
        "وضعیت" => x => x.IsActive,
        "تاریثبت" or "ثبت" => x => x.CreatedAt,
        _ => null
    };

    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var text = value.Trim()
            .Replace("ي", "ی")
            .Replace("ك", "ک")
            .Replace("‌", "")
            .Replace(" ", "")
            .Replace("/", "")
            .Replace("-", "")
            .Replace("_", "")
            .Replace(":", "")
            .Replace("|", "")
            .Replace("\r", "")
            .Replace("\n", "");
        return text;
    }
}
