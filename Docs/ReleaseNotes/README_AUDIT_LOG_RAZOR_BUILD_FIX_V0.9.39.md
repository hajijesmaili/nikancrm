# NikanCRM v0.9.39 - Audit Log Razor Build Fix

## تغییرات
- رفع خطای Build مربوط به PageHeaderViewModel و پراپرتی‌های Subtitle و Icon.
- رفع خطای Build مربوط به ActivityLog.Path و جایگزینی آن با RequestPath.
- حفظ صفحه AuditLogs و فیلترهای آن بدون تغییر ظاهری عمده.

## تغییر دیتابیسی
ندارد. این نسخه فقط اصلاح Build/Razor روی v0.9.38 است.

## تست قبل از Publish
- Build Solution در Visual Studio بدون Error.
- اجرای پروژه و Login با Admin.
- باز کردن صفحه تاریخچه فعالیت کاربران.
- تست فیلتر جستجو، نوع فعالیت، موجودیت و کاربر.
- تست اینکه مسیر درخواست در ستون مسیر نمایش داده شود.
