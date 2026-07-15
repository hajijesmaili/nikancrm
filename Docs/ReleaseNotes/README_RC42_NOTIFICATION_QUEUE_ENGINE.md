# RC42 - Unified Notification Queue Engine

این نسخه زیرسیستم ارسال اعلان زمان‌بندی‌شده را از ماژول جلسات جدا کرده و به یک Queue عمومی و قابل استفاده برای تمام ماژول‌های NikanCRM تبدیل می‌کند.

## معماری

- `INotificationDispatcher`: ثبت درخواست اعلان در صف
- `NotificationQueueItems`: صف پایدار دیتابیس
- `NotificationQueueWorker`: پردازش اعلان داخلی و پیامک
- `ISmsService`: زیرساخت فعلی ملی‌پیامک بدون تغییر
- `MeetingReminderWorker`: فقط یادآوری‌های موعدرسیده را به صف منتقل می‌کند

## قابلیت‌ها

- جلوگیری از ارسال تکراری با `DeduplicationKey`
- وضعیت‌های Pending / Processing / Completed / Failed / Cancelled
- Retry خودکار در فاصله‌های ۵ دقیقه، ۱۵ دقیقه و یک ساعت
- حداکثر سه تلاش پیش‌فرض
- مستقل بودن اعلان داخل CRM و پیامک
- حفظ لاگ پیامک در `SmsMessageLogs`
- عدم توقف اعلان داخلی در صورت خطای پیامک
- قابلیت استفاده آتی برای نسخه، فالواپ، هوم‌کر، خدمات و ارجاعات

## دیتابیس

اسکریپت دستی:

`DatabaseScripts/RC42_NotificationQueueEngine.sql`

ساخت جدول در Startup نیز به صورت idempotent انجام می‌شود.

## نکته استقرار

برای جلوگیری از پردازش هم‌زمان یک صف توسط چند Replica، در استقرار فعلی فقط یک Instance از Worker اجرا شود. در توسعه بعدی می‌توان Claim اتمیک مبتنی بر SQL اضافه کرد.
