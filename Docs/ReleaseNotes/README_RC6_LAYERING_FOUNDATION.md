# NikanCRM v1.0 RC6 - Layering Foundation

## هدف
این نسخه یک پایه امن برای لایه‌بندی پروژه ایجاد می‌کند، بدون اینکه ساختار فعلی پروژه را به‌صورت پرریسک جابه‌جا کند.

## تغییرات انجام‌شده
- اضافه شدن ساختار فولدری لایه‌ای داخل همین پروژه:
  - `Domain/`
  - `Application/`
  - `Infrastructure/`
  - `Web/`
- مستندسازی مسیر مهاجرت تدریجی به معماری چندلایه.
- آماده‌سازی پروژه برای انتقال مرحله‌ای Entityها، Serviceها، Repositoryها و ViewModelها.
- بدون جابه‌جایی سنگین فایل‌های موجود، برای جلوگیری از خطای Build.

## تغییر دیتابیسی
ندارد.

## قانون مهاجرت از این نسخه به بعد
- Entityهای جدید در `Domain/Entities` ساخته شوند.
- Contract و Interfaceهای جدید در `Application/Abstractions` ساخته شوند.
- Serviceهای Application در `Application/Services` ساخته شوند.
- کدهای وابسته به EF و DbContext در `Infrastructure/Persistence` قرار بگیرند.
- Controllerها و Viewها فعلاً در مسیر فعلی باقی می‌مانند و بعداً مرحله‌ای منتقل می‌شوند.

## تست قبل از Publish
- Build Solution
- Login
- Dashboard
- مدیریت بیماران
- پرونده بیمار
- Timeline
- Activity Log
- فیلترها و Paging

## نکته مهم
این Sprint عمداً بدون تغییر رفتاری و بدون تغییر دیتابیس انجام شده تا ریسک انتشار پایین بماند.
