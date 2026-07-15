# NikanCRM Architecture Layering Guide

## ساختار هدف بلندمدت
در آینده پروژه می‌تواند به این ساختار چند Project تبدیل شود:

- `NikanCRM.Domain`
- `NikanCRM.Application`
- `NikanCRM.Infrastructure`
- `NikanCRM.Web`

## وضعیت فعلی
در RC6 فعلاً همه چیز داخل یک پروژه باقی می‌ماند، اما فولدرهای لایه‌ای ایجاد شده‌اند تا توسعه‌های جدید از همین الگو پیروی کنند.

## مسئولیت هر لایه

### Domain
- Entityهای اصلی
- Enumها
- Value Objectها
- قوانین دامنه که به دیتابیس یا UI وابسته نیستند

### Application
- Interfaceها
- Serviceها
- Use Caseها
- OperationResult
- Validationهای سطح Application

### Infrastructure
- DbContext
- Repositoryها
- پیاده‌سازی سرویس‌های خارجی
- فایل، ایمیل، لاگینگ، EF Core

### Web
- Controllerها
- Viewها
- ViewModelهای مخصوص UI
- Middlewareهای وب

## قانون Featureهای جدید
هر Feature جدید باید قبل از توسعه این موارد را مشخص کند:

1. Model یا Entity جدید دارد یا نه؟
2. Service/Application logic کجا قرار می‌گیرد؟
3. آیا Audit Log لازم دارد؟
4. Permission آن چیست؟
5. View آن با Design System هماهنگ است؟
6. تغییر دیتابیس دارد یا نه؟
