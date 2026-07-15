NikanCRM v1.0 RC32 – HomeCare Nurse Report + Physician Order Workflow

Base: RC31.7.1 – ServiceLocationNullSafeFix

Implemented:
- گزارش پرستار هوم‌کر با فوریت عادی/مهم/فوری
- وضعیت بررسی پزشک: «در انتظار بررسی پزشک»، «بررسی‌شده»، «بررسی لازم ندارد»
- داشبورد پزشک: /HomeCareVisits/PhysicianDashboard
- ثبت دستور پزشک روی هر گزارش هوم‌کر
- قفل ویرایش/حذف گزارش پس از ثبت دستور پزشک
- مشاهده دستور پزشک توسط شرکت هوم‌کر و ثبت زمان مشاهده
- نمایش گزارش پرستار و دستور پزشک در Timeline بیمار
- نمایش وضعیت دستور پزشک در جزئیات هوم‌کر

Database update for existing deployments:
Run DatabaseScripts/RC32_HomeCare_NurseReport_PhysicianOrder.sql once on the SQL Server database.

Main changed files:
- Models/HomeCareVisit.cs
- Data/AppDbContext.cs
- Controllers/HomeCareVisitsController.cs
- Controllers/HomeController.cs
- Views/Home/Index.cshtml
- Views/HomeCareVisits/_Form.cshtml
- Views/HomeCareVisits/Details.cshtml
- Views/HomeCareVisits/PhysicianDashboard.cshtml
- Views/HomeCareVisits/PhysicianOrder.cshtml
- Views/HomeCarePlans/Details.cshtml
- Views/Patients/Details.cshtml
