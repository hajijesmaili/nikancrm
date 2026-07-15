# NikanCRM v1.0 RC2 - Service Layer Foundation

## هدف
این نسخه شروع رسمی جداسازی منطق برنامه از Controllerها است تا توسعه Featureهای بعدی روی زیرساخت حرفه‌ای‌تر انجام شود.

## تغییرات انجام‌شده
- اضافه شدن `IActivityLogQueryService` و `ActivityLogQueryService`
- انتقال منطق Query، Search، Filter، Paging و DropDownهای Activity Log از Controller به Service
- سبک‌تر شدن `ActivityLogsController`
- اضافه شدن قراردادهای پایه سرویس‌ها:
  - `IPatientService` / `PatientService`
  - `IAdmissionService` / `AdmissionService`
  - `IFollowUpService` / `FollowUpService`
- ثبت سرویس‌ها در DI داخل `Program.cs`

## تغییر دیتابیسی
ندارد.

## فایل‌های تغییر کرده / اضافه شده
- `Program.cs`
- `Controllers/ActivityLogsController.cs`
- `Services/IActivityLogQueryService.cs`
- `Services/ActivityLogQueryService.cs`
- `Services/IPatientService.cs`
- `Services/PatientService.cs`
- `Services/IAdmissionService.cs`
- `Services/AdmissionService.cs`
- `Services/IFollowUpService.cs`
- `Services/FollowUpService.cs`

## تست قبل از Publish
1. Build Solution
2. Login با Admin
3. باز کردن صفحه تاریخچه فعالیت کاربران
4. تست جستجو در Activity Log
5. تست فیلتر کاربر، نوع فعالیت، موجودیت و تاریخ
6. تست Paging
7. باز کردن مدیریت بیماران
8. باز کردن پرونده بیمار
9. باز کردن سوابق بستری و فالواپ‌ها

## نکته
در این Sprint هنوز همه Controllerها کامل Refactor نشده‌اند. این نسخه Foundation است تا در Sprintهای بعدی به‌صورت مرحله‌ای Controllerهای بزرگ هم به Service Layer منتقل شوند.
