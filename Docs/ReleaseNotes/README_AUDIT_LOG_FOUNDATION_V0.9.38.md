# NikanCRM v0.9.38 - Audit Log Foundation

## تغییرات اضافه‌شده
- اضافه شدن سرویس مرکزی `IAuditLogService` و `AuditLogService` برای ثبت لاگ فعالیت‌ها.
- ارتقای مدل `ActivityLog` با فیلدهای امنیتی/فنی:
  - `IpAddress`
  - `UserAgent`
  - `RequestPath`
  - `HttpMethod`
- اضافه شدن صفحه مدیریتی `ActivityLogs/Index` برای مشاهده، جستجو و فیلتر لاگ‌ها.
- اضافه شدن لینک «تاریخچه فعالیت کاربران» در منوی مدیریت سیستم برای Admin.
- ثبت لاگ برای:
  - ورود به سامانه
  - خروج از سامانه
  - ویرایش پروفایل
  - پایان Impersonation
- حفظ لاگ‌های قبلی پرونده بیمار، مدارک و پرداخت معرف.

## تغییر دیتابیسی
دارد.

این نسخه فیلدهای جدید به جدول `ActivityLogs` اضافه می‌کند. در ساختار فعلی پروژه، این تغییر از طریق `EnsureAdditionalSchemaAsync` در زمان اجرای برنامه اعمال می‌شود و اسکریپت‌های زیر به صورت ایمن اجرا می‌شوند:

- `ALTER TABLE ActivityLogs ADD IpAddress ...`
- `ALTER TABLE ActivityLogs ADD UserAgent ...`
- `ALTER TABLE ActivityLogs ADD RequestPath ...`
- `ALTER TABLE ActivityLogs ADD HttpMethod ...`
- ایجاد Index برای `CreatedAt`
- ایجاد Index برای `EntityName, EntityId`

## قبل از Publish تست شود
1. Build Solution
2. Login با Admin
3. منوی مدیریت سیستم > تاریخچه فعالیت کاربران
4. ثبت لاگ ورود در صفحه Audit Log
5. Logout و Login دوباره
6. فیلتر بر اساس نوع فعالیت، کاربر، تاریخ و متن
7. باز کردن پرونده بیمار و اطمینان از نمایش تاریخچه عملیات قبلی
8. ثبت بیمار، ویرایش بیمار، ثبت فالواپ یا ثبت بستری و بررسی ثبت لاگ در پرونده/صفحه Audit Log
9. تست دسترسی: کاربر غیر Admin نباید به `/ActivityLogs` دسترسی داشته باشد

## نکته
در این محیط `dotnet` نصب نیست؛ Build واقعی باید در Visual Studio انجام شود.
