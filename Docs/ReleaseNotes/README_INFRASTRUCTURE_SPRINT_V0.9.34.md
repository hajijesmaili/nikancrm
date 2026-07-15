# NikanCRM v0.9.34 - Infrastructure Sprint UI Partials

## انجام‌شده

- اضافه شدن `PageHeaderViewModel` برای استاندارد کردن هدر صفحات.
- اضافه شدن Partial مشترک `Views/Shared/_PageHeader.cshtml`.
- اضافه شدن Partial مشترک `Views/Shared/_EmptyState.cshtml`.
- اضافه شدن Partial پایه `Views/Shared/_ActionIcon.cshtml` برای فازهای بعدی.
- شروع جایگزینی هدرهای تکراری صفحات با Partial مشترک.
- حفظ قانون پروژه: هیچ CSS جدیدی داخل Viewها اضافه نشد.
- استایل‌های جدید فقط به `wwwroot/css/nikancrm-design-system.css` اضافه شدند.

## هدف این نسخه

این نسخه شروع زیرساخت Component/Partial است تا تغییرات ظاهری بعدی در یک نقطه کنترل شود و صفحات مختلف ظاهر یکسان‌تری داشته باشند.

## مرحله بعدی پیشنهادی

- تبدیل Action Button/Icon های تکراری به Partial مشترک.
- یکپارچه‌سازی Empty State در لیست‌ها.
- ادامه استانداردسازی Header برای صفحات باقی‌مانده.
- سپس شروع Role/Permission Guard.
