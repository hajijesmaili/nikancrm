# RC32.3 - HomeCare Workflow Startup Schema Fix

این نسخه خطای اجرای خودکار دیتابیس را اصلاح می‌کند:

- Invalid column name 'PhysicianReviewStatus'

علت خطا این بود که SQL Server در یک Batch، ستون‌های جدید را قبل از ALTER TABLE اعتبارسنجی می‌کرد. در RC32.3 بخش‌های وابسته به ستون‌های جدید با Dynamic SQL اجرا می‌شوند تا ستون‌ها ابتدا ساخته شوند و سپس مقداردهی/Index/FK انجام شود.

تغییر اصلی:
- Program.cs / EnsureAdditionalSchemaAsync

