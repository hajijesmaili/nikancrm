# NikanCRM v1.0 RC16 - Services Route + Public Payment UX

## تغییرات
- رفع تداخل مسیر داخلی خدمات قابل ارائه با درگاه عمومی خدمات.
- مسیر داخلی خدمات قابل ارائه از این پس از `/MedicalServices` تولید می‌شود.
- مسیر عمومی `/services` برای درگاه خدمات نیکان سلامت حفظ شد.
- راهنمای کارت‌به‌کارت در فرم عمومی درخواست نسخه اضافه شد.
- امکان ثبت شماره پیگیری و آپلود تصویر/ PDF فیش پرداخت اضافه شد.
- اعتبارسنجی امنیتی فایل فیش: پسوند مجاز و حداکثر ۳ مگابایت.

## تغییر دیتابیسی
دارد. ستون‌های زیر به `PrescriptionRequests` اضافه می‌شوند:
- `PaymentReceiptFileName`
- `PaymentReceiptFilePath`
- `PaymentReceiptContentType`
- `PaymentReceiptFileSize`

اسکریپت: `DatabaseScripts/AddPrescriptionReceipt_RC16.sql`

## تست قبل از Publish
- Build Solution
- منوی مدیریت سیستم > خدمات قابل ارائه باید وارد پنل داخلی شود، نه `/services`.
- مسیر `/services` بدون لاگین باز شود.
- مسیر `/rx` بدون لاگین باز شود.
- فرم عمومی درخواست نسخه، راهنمای کارت‌به‌کارت را نمایش دهد.
- شماره پیگیری و فایل فیش را ثبت کند.
- درخواست در `/prescriptions` قابل مشاهده باشد.
