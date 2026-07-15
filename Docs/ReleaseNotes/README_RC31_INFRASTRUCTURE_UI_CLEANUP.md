# NikanCRM RC31 – Infrastructure & UI Cleanup

## هدف اسپرینت
این نسخه برای مرتب‌سازی زیرساخت ظاهری و کاهش پراکندگی استایل‌ها آماده شده است. در این Sprint فیچر درمانی جدید اضافه نشده و تمرکز روی پایداری UI، یکپارچگی Layout و تمیزکاری فایل‌های پروژه است.

## تغییرات اعمال‌شده

### 1. تمیزکاری فایل‌های اضافی
- فایل‌های پشتیبان قدیمی حذف شدند:
  - `Controllers/HomeController.cs.bak`
  - `Views/Home/Index.cshtml.bak`

### 2. اصلاح ساختار استایل Partner Login
- استایل‌های Inline صفحه `/Partner/Login` حذف شد.
- استایل‌های Partner Login به `wwwroot/css/site.css` منتقل شد.
- صفحه Partner Login اکنون از همان Font Stack و ریتم طراحی عمومی سامانه استفاده می‌کند.
- مشکل نگهداری استایل جزیره‌ای در صفحه Partner Login کاهش یافت.

### 3. استانداردسازی اولیه UI
- کلاس‌های Partner Login در CSS مرکزی ثبت شدند:
  - `partner-login-page`
  - `partner-login-shell`
  - `partner-login-card`
  - `partner-brand`
  - `partner-submit`
- صفحه Partner Login همچنان برند مستقل داده‌پردازان ایساتیس را حفظ می‌کند.

## گزارش Audit

### موارد بررسی‌شده
- Layout اصلی سامانه
- صفحه Partner Login
- CSSهای اصلی
- فایل‌های Backup و Temp
- ساختار اولیه Views و Controllers
- وضعیت Design System

### یافته‌ها
1. صفحه Partner Login قبلاً استایل Inline زیادی داشت؛ این مورد اصلاح شد.
2. فایل‌های Backup داخل پروژه وجود داشت؛ حذف شدند.
3. فونت فعلاً از CDN خوانده می‌شود. برای نسخه Production بهتر است فونت به‌صورت Local Asset داخل پروژه مدیریت شود، اما در این نسخه فایل فونت جدید اضافه نشده است.
4. چندین README قدیمی داخل Root پروژه وجود دارد. پیشنهاد می‌شود در Sprint مستقل، این فایل‌ها به پوشه `docs/releases` منتقل شوند.
5. پوشه `Web` فعلاً فقط Placeholder دارد. پیشنهاد می‌شود در Sprint معماری، تکلیف آن مشخص شود.
6. بخشی از استانداردهای Design System موجود است، اما همه Viewها هنوز به‌صورت کامل از Partialهای مشترک استفاده نمی‌کنند.

## چک‌لیست تست

### Partner Login
- [ ] صفحه `/Partner/Login` باز شود.
- [ ] برند داده‌پردازان ایساتیس نمایش داده شود.
- [ ] فونت و فاصله‌ها مشابه فرم‌های اصلی باشد.
- [ ] ورود با یوزر Partner انجام شود.

### لاگین اصلی
- [ ] صفحه `/Account/Login` بدون تغییر و با برند نیکان سلامت باز شود.

### Layout اصلی
- [ ] Sidebar برای Admin بدون مشکل نمایش داده شود.
- [ ] Sidebar برای HomeCare Partner فقط منوهای مجاز را نمایش دهد.

### Regression
- [ ] داشبورد اصلی Admin باز شود.
- [ ] داشبورد Partner باز شود.
- [ ] مدیریت بیماران باز شود.
- [ ] هوم‌کرهای من برای کاربر Partner فقط اطلاعات شرکت خودش را نشان دهد.

## موارد پیشنهادی برای RC31.1
1. انتقال READMEهای قدیمی به `docs/releases`.
2. ایجاد Partial مشترک برای Login Card.
3. حذف کامل Placeholderهای غیرضروری یا تعیین معماری پوشه `Web`.
4. بررسی همه Viewها از نظر استفاده از کلاس‌های Design System.
5. کاهش وابستگی به CDN برای محیط Production.
