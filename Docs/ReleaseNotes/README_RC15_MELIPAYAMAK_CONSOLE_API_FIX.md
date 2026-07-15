# NikanCRM v1.0 RC15 - Melipayamak Console API Fix

## تغییرات
- پیاده‌سازی ارسال پیامک ملی پیامک مطابق مستند Console API.
- آدرس پایه: `https://console.melipayamak.com`
- endpoint ارسال: `api/send/simple/{ApiKey}`
- بدنه JSON: `from`, `to`, `text`
- حذف ارسال فرم-urlencoded و Bearer header قدیمی.
- تنظیمات پیامک همچنان از پنل مدیریت سیستم > تنظیمات پیامک خوانده می‌شود.

## تغییر دیتابیسی
ندارد.

## تست قبل از Publish
- Build Solution
- تنظیمات پیامک: BaseUrl = https://console.melipayamak.com
- ApiKey و From را تنظیم کنید.
- ابتدا Enabled=false تست کنید و لاگ را ببینید.
- سپس روی سرور Enabled=true و ارسال پیامک آزمایشی.
- ثبت کد رهگیری نسخه و بررسی SmsLogs.
