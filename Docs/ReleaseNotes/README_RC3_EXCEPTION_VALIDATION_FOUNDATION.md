# NikanCRM v1.0 RC3 - Exception & Validation Foundation

## Release Notes

### تغییرات انجام‌شده
- اضافه شدن `Core/OperationResult.cs` به عنوان الگوی پایه نتیجه عملیات سرویس‌ها.
- اضافه شدن `Middleware/ExceptionHandlingMiddleware.cs` برای مدیریت خطاهای غیرمنتظره.
- اضافه شدن `ErrorController` برای نمایش صفحات خطای استاندارد و فارسی.
- اضافه شدن Viewهای زیر:
  - `Views/Error/ServerError.cshtml`
  - `Views/Error/NotFound.cshtml`
- اصلاح `Program.cs` برای استفاده از Middleware جدید.
- اضافه شدن مدیریت استاندارد 404 با `UseStatusCodePagesWithReExecute`.
- حذف وابستگی به نمایش خطای خام ASP.NET برای خطاهای غیرمنتظره.

### تغییر دیتابیسی
ندارد.

### فایل‌های تغییر کرده/اضافه شده
- `Program.cs`
- `Core/OperationResult.cs`
- `Middleware/ExceptionHandlingMiddleware.cs`
- `Controllers/ErrorController.cs`
- `Views/Error/ServerError.cshtml`
- `Views/Error/NotFound.cshtml`

### قبل از Publish تست شود
1. Build Solution
2. Login با Admin
3. Dashboard
4. مدیریت بیماران
5. پرونده بیمار
6. Activity Log
7. باز کردن یک آدرس نامعتبر برای تست صفحه 404
8. بررسی اینکه در خطاهای غیرمنتظره صفحه خام ASP.NET نمایش داده نشود

### نکته
در این محیط dotnet نصب نیست؛ بنابراین Build واقعی در همین محیط اجرا نشده است. Build باید در Visual Studio یا محیط سرور تست شود.
