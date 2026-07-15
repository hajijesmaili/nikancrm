# RC39.1 – Startup User Seed Duplicate Fix

- Fixed duplicate `homecare1` username failure during startup database seeding.
- Initial admin lookup no longer assumes that `AppUsers.Id = 1` is the administrator.
- Conflicting configured admin usernames are handled without mutating operational accounts.

# RC31 – Infrastructure & UI Cleanup

- حذف فایل‌های پشتیبان `.bak` از پروژه.
- انتقال استایل‌های Inline صفحه Partner Login به CSS مرکزی.
- استانداردسازی اولیه استایل‌های Partner Login.
- افزودن گزارش Audit زیرساخت و UI.

# NikanCRM Changelog

## RC27.6 - UX Polish & Patient Completeness
- حذف حالت Accordion از منوی «نسخه‌ها» در Sidebar و تبدیل به آیتم ساده.
- اصلاح راست‌چین بودن عنوان «کد پیگیری» در صفحه پیگیری درخواست نسخه.
- بازگشت Tooltipهای عملیات نسخه‌ها به رفتار استاندارد مشابه فالواپ.
- حفظ اعتبارسنجی ثبت درخواست نسخه: حداقل توضیحات نسخه یا فایل ضمیمه الزامی است.
- حفظ ساده‌سازی خدمت «پرستار خصوصی»: فقط نام پرستار + تاریخ عمومی خدمت.
- افزودن فیلتر «فاقد شرح حال» در مدیریت بیماران بر اساس مدارک ضمیمه با نوع «شرح حال».
- افزودن CHANGELOG.md و ROADMAP.md برای مدیریت نسخه‌ها و مسیر محصول.

## RC27.5.1 - UI Polish & Tracking Fix
- وسط‌چین شدن کارت اصلی کد پیگیری.
- راست‌چین ماندن فیلد ورودی کد پیگیری.
- بازگشت Tooltipهای عملیات به استایل قبلی.

## RC27.5 - Public RX Validation, Tooltip & Private Nurse
- الزامی شدن حداقل یکی از توضیحات نسخه یا فایل ضمیمه.
- اصلاح Tooltip عملیات نسخه‌ها.
- ساده‌سازی خدمت پرستار خصوصی.

## RC27.4 - Public RX RTL Optional Upload Fix
- اصلاح RTL صفحه پیگیری نسخه.
- اختیاری شدن آپلود مدارک نسخه.

## RC27.3 - Public RX UX Attachments
- بهبود ظاهر صفحه پیگیری درخواست نسخه.
- افزودن امکان آپلود چند فایل برای نسخه/کاردکس.

## RC27.2 - Public Tracking SMS Fix
- افزودن کد رهگیری و لینک پیگیری به پیامک ثبت درخواست نسخه.

## RC27.1 - Public Prescription Status Panel
- افزودن پیگیری وضعیت درخواست نسخه در درگاه عمومی خدمات.

## RC27 - Final Prescription Module
- تکمیل ماژول نسخه‌ها، پیامک، گزارش‌ها، Audit، Soft Delete و UX نسخه‌ها.

## RC28 - Navigation Refresh
- انتقال نسخه‌ها به زیرمنوی راهبری درمان.
- انتقال خدمات درمانی به زیرمنوی راهبری درمان.
- انتقال هوم‌کر به زیرمنوی راهبری درمان.
- حذف منوهای مستقل نسخه‌ها، خدمات درمانی و هوم‌کر از سطح اول Sidebar.
- فعال‌سازی گروه راهبری درمان برای صفحات نسخه‌ها، خدمات و هوم‌کر.

## RC29 - Home Care UX Redesign
- ساده‌سازی فرم هوم‌کر.
- حذف الزام نام و شماره پرستار از ثبت هوم‌کر.
- حفظ تاریخ شروع و تاریخ پایان هوم‌کر.
- بهبود لیست و جزئیات هوم‌کر بر اساس شرکت ارائه‌دهنده.


## RC29.1 - HomeCare Navigation Cleanup
- حذف ثبت‌ها از زیرمنوی راهبری درمان برای خلوت‌تر شدن Sidebar.
- حفظ دکمه‌های ثبت داخل صفحات اصلی هر ماژول.
- حذف متن راهنمای اضافی فرم هوم‌کر.
- اصلاح مسیر بعد از ذخیره هوم‌کر به لیست هوم‌کرهای فعال.


## RC29.2 - HomeCare Redirect & Service Button Fix
- افزودن دکمه ثبت خدمت داخل صفحه خدمات بیماران.
- رفع عدم هدایت بعد از ذخیره هوم‌کر ناشی از اعتبارسنجی فیلدهای حذف‌شده پرستار.
- حفظ یکپارچگی فرم‌ها و استایل‌ها.

## RC29.3 – Prescription SMS Absolute Link Fix

- اصلاح لینک مشاهده نسخه در پیامک نسخه از مسیر نسبی به لینک کامل.
- اضافه شدن تنظیم `App:PublicBaseUrl` برای ساخت لینک عمومی در پیامک‌ها.
- حفظ متن پیامک و اصلاح فقط بخش لینک.


## RC29.4 - Home Care Visit Form UX Redesign
- Redesigned HomeCareVisits Create/Edit forms with clearer sections.
- Added context card for patient and home care company.
- Improved vitals grid, note fields, and doctor review UX.
- Kept existing data model and workflow unchanged.

## RC29.5 – Home Care Process Completion
- خواندن شرکت‌های هوم‌کر از اطلاعات پایه بررسی و تثبیت شد.
- حذف Home Care همراه با گزارش‌های مرتبط اضافه شد.
- حذف گزارش روزانه Home Care اضافه شد.
- ثبت آدرس منزل و لوکیشن در فرم Home Care اضافه شد و در اطلاعات بیمار ذخیره می‌شود.
- نمایش Timeline گزارش‌های قبلی در فرم ثبت گزارش روزانه اضافه شد.

## RC29.5.1 - Home Care Company Base Values Fix
- Fixed Home Care company provider dropdown to be backed by SettingOptions group `HomeCareCompanies`.
- Ensured default Home Care company base values are inserted automatically at startup if missing.

## RC29.5.2 - Patient Duplicate Warning Fix
- هشدار بیمار مشابه بر اساس نام و نام خانوادگی اضافه شد.
- کنترل جدی کد ملی و موبایل تکراری حفظ شد.
- امکان ادامه ثبت بیمار جدید با تأیید کاربر در موارد شباهت اسمی اضافه شد.

## RC29.6 – Patient Archive & Delete
- Added safe patient archive/delete flow.
- Added archived patient filters and restore action.
- Added automatic database columns for patient archive metadata.

## RC29.6.1 - FollowUp Stop Binding Fix
- ذخیره و Bind شدن وضعیت قطع فالواپ اصلاح شد.
- ستون‌های `IsStopped`, `StoppedAt`, `StoppedByUserId` به صورت خودکار در دیتابیس ایجاد می‌شوند.
- نمایش Badge قطع فالواپ در فرم نتیجه و لیست فالواپ‌ها اضافه شد.

## RC30.1 - Partner Login Branding Fix
- Added `/Partner/Login` as a dedicated home-care partner login page.
- Partner login uses Isatis Data Processing branding.
- Home-care partner users are redirected to their scoped HomeCarePlans list after login.
- Non-home-care users are blocked from partner login.

## RC30.4 - HomeCare Partner Dashboard Fix
- Added/standardized HomeCare company association for partner users.
- Restricted partner dashboard data by user's HomeCare company.
- Redirected HomeCare partner users to dedicated dashboard.
- Added README_RC30_4_HOMECARE_PARTNER_DASHBOARD_FIX.md.

## RC39.2 – HomeCare Visit Nurse Selector by Company
- NurseUserId relation and company-scoped active nurse selector added to HomeCare visit create/edit forms.
