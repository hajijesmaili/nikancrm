NikanCRM - Patient Details Tabs Desktop Hard Fix

این نسخه بر پایه نسخه PatientDetailsDesktopTabsFix ساخته شده و مشکل نمایش همزمان منوی کشویی موبایل و تب‌های دسکتاپ در صفحه پرونده بیمار را با روش مقاوم‌تر اصلاح می‌کند.

تغییرات:
- در Views/Patients/Details.cshtml کلاس‌های اختصاصی patient-tabs-mobile-only و patient-tabs-desktop-only اضافه شد.
- CSS داخلی همان View اضافه شد تا حتی در صورت تداخل Bootstrap/site.css، در دسکتاپ فقط تب‌های دکمه‌ای و در موبایل فقط select دیده شود.
- اسکریپت runtime در Section Scripts اضافه شد تا در resize/pageshow نیز وضعیت نمایش اصلاح شود.
- CSS سراسری کمکی در wwwroot/css/site.css اضافه شد.

قانون نهایی:
- عرض >= 768px: فقط تب‌های دکمه‌ای پرونده بیمار نمایش داده می‌شود.
- عرض < 768px: فقط select موبایلی نمایش داده می‌شود.

نام نسخه:
NikanCRM_TreatmentNavigation_PatientDetailsTabsHardFix.zip
