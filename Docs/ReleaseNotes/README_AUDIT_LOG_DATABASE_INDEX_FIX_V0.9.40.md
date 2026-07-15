# NikanCRM v0.9.40 - AuditLogDatabaseIndexFix

## تغییرات
- رفع خطای SQL Server برای Index روی ستون `EntityName` در جدول `ActivityLogs`.
- محدود شدن طول ستون‌های `EntityName` و `ActionType` و فیلدهای Request Metadata.
- اصلاح اسکریپت ایجاد/تکمیل جدول `ActivityLogs`.
- اضافه شدن تنظیمات Fluent API برای طول ستون‌های Audit Log و Indexها.

## تغییر دیتابیسی
دارد.

در اجرای بعدی برنامه، اسکریپت‌های ایمن داخل `Program.cs` ستون‌های `nvarchar(max)` قدیمی را به طول مناسب تبدیل می‌کنند و سپس Index ساخته می‌شود.

## تست قبل از Publish
1. Build Solution
2. اجرای پروژه و عبور از پیام Database is not ready
3. Login با Admin
4. باز کردن منوی مدیریت سیستم > تاریخچه فعالیت کاربران
5. تست فیلتر EntityName و مسیر درخواست
6. ثبت یک عملیات جدید مثل Login/Logout و مشاهده در لاگ
