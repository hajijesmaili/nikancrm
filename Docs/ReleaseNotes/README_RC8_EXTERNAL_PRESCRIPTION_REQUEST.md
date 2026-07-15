# NikanCRM v1.0 RC8 - External Prescription Request

## تغییرات
- اضافه شدن فرم عمومی ثبت درخواست نسخه برای بیمار/همراه بیمار.
- فرم عمومی بدون نیاز به Login و با برند نیکان سلامت طراحی شد.
- اضافه شدن فیلدهای همراه بیمار، کد پیگیری عمومی، IP و UserAgent ثبت درخواست.
- در ثبت عمومی، اطلاعات بیمار در صورت وجود بازیابی می‌شود و در غیر این صورت یک پرونده پایه بیمار ایجاد می‌شود.
- درخواست عمومی با وضعیت «در انتظار بررسی» ثبت می‌شود.
- اگر شماره پیگیری کارت‌به‌کارت وارد شود، وضعیت پرداخت «نیازمند بررسی» می‌شود.
- امنیت فرم عمومی: Anti-forgery، Honeypot، حداقل زمان ارسال، محدودیت طول فیلدها و عدم نمایش لیست بیماران.
- نمایش درخواست عمومی در لیست و جزئیات درخواست‌های نسخه.

## تغییر دیتابیسی
دارد. ستون‌های جدید به جدول `PrescriptionRequests` اضافه می‌شود:
- `IsExternalRequest`
- `CompanionName`
- `CompanionMobile`
- `CompanionRelation`
- `ExternalRequestToken`
- `ExternalRequestIpAddress`
- `ExternalRequestUserAgent`
- `ExternalReviewedAt`
- `ExternalReviewedByUserId`

در ساختار فعلی پروژه، این تغییرات در `EnsureAdditionalSchemaAsync` اعمال می‌شوند.
اسکریپت کمکی نیز اضافه شده است:
- `DatabaseScripts/AddPrescriptionExternalRequest_RC8.sql`

## تست قبل از Publish
1. Build Solution
2. باز کردن مسیر عمومی `/PrescriptionRequests/Public` بدون Login
3. ثبت درخواست عمومی با اطلاعات همراه بیمار
4. مشاهده صفحه تشکر و کد پیگیری
5. Login با Admin یا نقش مجاز
6. مشاهده درخواست در لیست نسخه‌ها
7. بررسی وضعیت «در انتظار بررسی» و اطلاعات همراه بیمار
8. ثبت شماره پیگیری کارت‌به‌کارت و بررسی وضعیت پرداخت
9. ویرایش درخواست، ثبت کد رهگیری نسخه و ثبت ارسال پیامک
10. بررسی نمایش در پرونده بیمار و Timeline
