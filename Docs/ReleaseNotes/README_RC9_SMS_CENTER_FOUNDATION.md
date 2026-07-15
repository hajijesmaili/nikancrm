# NikanCRM v1.0 RC9 - SmsCenterFoundation

## تغییرات
- اضافه شدن زیرساخت سراسری پیامک برای کل پروژه.
- اضافه شدن سرویس `ISmsService` و پیاده‌سازی `MelipayamakSmsService` برای ملی پیامک.
- اضافه شدن تنظیمات پیامک در `appsettings.json` و `appsettings.Production.json`.
- اضافه شدن جدول‌های `SmsMessageLogs` و `SmsTemplates`.
- ارسال/ثبت پیامک کد رهگیری نسخه پس از ثبت کد رهگیری.
- ارسال/ثبت پیامک ثبت درخواست عمومی نسخه برای بیمار/همراه.
- اضافه شدن گزارش پیامک‌ها در مسیر `/SmsLogs`.
- ثبت لاگ پیامک حتی در حالت غیرفعال بودن ارسال واقعی، برای تست امن.

## تنظیمات ملی پیامک
در Production مقدارهای زیر را تنظیم کنید:

```json
"Sms": {
  "Enabled": true,
  "Provider": "Melipayamak",
  "ApiUrl": "https://rest.payamak-panel.com/api/SendSMS/SendSMS",
  "Username": "USERNAME",
  "Password": "PASSWORD",
  "From": "SENDER_NUMBER",
  "ApiKey": "",
  "UseApiKey": false,
  "TimeoutSeconds": 20
}
```

در نسخه پیش‌فرض `Enabled=false` است تا بدون تنظیم پنل پیامک، پروژه خطا ندهد.

## تغییر دیتابیسی
دارد:
- `SmsMessageLogs`
- `SmsTemplates`

اسکریپت کمکی:
- `DatabaseScripts/AddSmsCenter_RC9.sql`

## تست قبل از Publish
- Build Solution
- اجرای پروژه و عبور از Database is ready
- ثبت درخواست عمومی نسخه و بررسی ایجاد لاگ پیامک
- ثبت کد رهگیری نسخه و بررسی ارسال/ثبت پیامک
- صفحه `/SmsLogs`
- فیلتر تاریخ شمسی گزارش پیامک‌ها
- فعال کردن `Sms:Enabled=true` فقط بعد از تنظیم درست ملی پیامک
