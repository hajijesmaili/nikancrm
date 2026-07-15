NikanCRM - ASP.NET Core MVC (.NET 8)

نسخه Patient First:
- ورود کاربران اضافه شده است.
- بعد از لاگین، همه کاربران مستقیم وارد لیست بیماران می‌شوند.
- برای هر بیمار عملیات سریع وجود دارد: ثبت خدمت، پرونده، فالواپ، بستری.
- بخش خدمات ارائه‌شده به بیمار اضافه شده است.
- داخل پرونده بیمار، خدمات، سوابق بستری، نوبت‌ها و فالواپ‌ها دیده می‌شود.
- طراحی فارسی، RTL و موبایل‌فرندلی است.

ورود پیش‌فرض:
Username: admin
Password: مقدار تنظیم‌شده در .env یا 123456 در حالت لوکال

راه‌اندازی دیتابیس جدید:
1) داخل appsettings.json کانکشن استرینگ را تنظیم کن.
2) داخل پوشه پروژه اجرا کن:
   dotnet restore
   dotnet ef migrations add InitialCreate
   dotnet ef database update
   dotnet run

اگر دیتابیس قبلی را داری:
1) بعد از جایگزینی پروژه، این دستورها را بزن:
   dotnet ef migrations add AddLoginAndPatientServices
   dotnet ef database update

اگر Migration اذیت کرد:
فایل DatabaseScripts/AddLoginAndPatientServices.sql را روی دیتابیس NikanCRMDb اجرا کن.
اگر قبلاً جدول بستری را هم نداری، فایل AddPatientHospitalizations.sql را هم اجرا کن.

نکته HTTPS:
اگر Certificate خطا داد، در Program.cs خط app.UseHttpsRedirection(); از قبل کامنت شده است و پروژه با HTTP اجرا می‌شود.

نسخه DashboardFlow:
- بعد از لاگین، کاربر وارد داشبورد می‌شود.
- داشبورد شامل لینک مستقیم به لیست بیماران است.
- در داشبورد، بیماران اخیر با ترتیب جدیدترین ثبت‌شده در بالا نمایش داده می‌شوند.
- برای هر بیمار دکمه «ثبت خدمت من» اضافه شده است.
- خدمات ثبت‌شده با نام کاربر جاری در فیلد CreatedBy ذخیره می‌شود.
- صفحه خدمات بیماران امکان فیلتر «خدمات من» دارد.

برای آپدیت دیتابیس اگر نسخه قبلی PatientFirst را داری، تغییر دیتابیسی جدیدی لازم نیست.
فقط پروژه را جایگزین کن و اجرا کن.


Profile update:
- User profile page: /Account/Profile
- User can edit full name, username, password and profile image.
- Role is displayed in profile and top bar.
- Default admin: در Docker از .env خوانده می‌شود
