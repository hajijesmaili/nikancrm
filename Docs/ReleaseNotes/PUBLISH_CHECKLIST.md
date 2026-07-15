# NikanCRM Publish Checklist

قبل از هر Publish:

1. `dotnet clean`
2. `dotnet restore`
3. `dotnet build -c Release`
4. بررسی Razor Viewها
5. بررسی Migration/Database
6. بررسی فایل‌های `wwwroot` روی سرور
7. تست ورود Admin
8. تست نقش‌های عملیاتی
9. تست مدیریت بیماران
10. تست پرونده بیمار
11. تست فالواپ
12. تست خدمات
13. تست بستری
14. تست Logout در موبایل
15. تست مسیر Publish/Docker

نکته: حذف واقعی اطلاعات بیمار تا زمان پیاده‌سازی Soft Delete باید با احتیاط انجام شود.
