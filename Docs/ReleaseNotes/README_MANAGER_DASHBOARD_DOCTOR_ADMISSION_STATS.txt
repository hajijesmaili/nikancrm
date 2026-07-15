NikanCRM - Manager Dashboard Doctor Admission Stats Fix
نسخه: NikanCRM_TreatmentNavigation_ManagerDashboardDoctorAdmissionStats.zip

تغییرات این نسخه:

1) اضافه شدن بخش جدید داخل تب «گزارش مدیریتی» داشبورد اصلی راهبری درمان:
   «بستری فعال به تفکیک بیمارستان، بخش و پزشک»

2) امکان فیلتر مستقیم در همان داشبورد اصلی بر اساس:
   - بیمارستان
   - بخش بیمارستان

3) نمایش تعداد بیماران بستری فعال هر پزشک بر اساس فیلتر انتخاب‌شده.
   مثال کاربردی:
   بیمارستان: پارسیان
   بخش: ICU
   خروجی: تعداد بیماران فعال هر پزشک در ICU پارسیان

4) هر ردیف پزشک دارای دکمه «لیست بیماران» است و کاربر را به گزارش بستری همان بیمارستان/بخش/پزشک هدایت می‌کند.

5) گزارش بستری بیماران نیز به فیلتر پزشک مجهز شد تا لینک‌های داشبورد بتوانند لیست جزئیات بیماران هر پزشک را نشان دهند.

6) تب گزارش مدیریتی بعد از اعمال فیلتر به صورت خودکار باز می‌ماند.

7) تغییرات قبلی نسخه ServiceUserDynamicDomainsFix حفظ شده است.

نکات مهم حفظ‌شده:
- اجرای لوکال فقط HTTP است.
- ConnectionString لوکال پیش‌فرض حفظ شده است:
  Server=(localdb)\MSSQLLocalDB;Database=NikanCRMDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
- ساختار Docker runtime deploy حذف یا تغییر داده نشده است.
