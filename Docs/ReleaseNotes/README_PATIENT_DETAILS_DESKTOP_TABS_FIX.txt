NikanCRM - Patient Details Desktop Tabs Fix

Version: NikanCRM_TreatmentNavigation_PatientDetailsDesktopTabsFix

Changes:
- Fixed duplicated patient record navigation in desktop view.
- The mobile dropdown selector for patient file tabs is now shown only on mobile screens.
- Desktop/tablet view shows only the pill tabs (بستری، شرح حال، خلاصه پرونده، خدمات انجام‌شده، فالواپ، مسیر درمان، نقشه مسیر، بیشتر).
- Updated Patients/Details.cshtml from d-lg breakpoint to d-md breakpoint to align with the app desktop/mobile layout breakpoint.
- Added final CSS override at the end of wwwroot/css/site.css to prevent cached/older Bootstrap utility behavior from showing the mobile selector on desktop.

Base version preserved: NikanCRM_TreatmentNavigation_ManagerDashboardDoctorAdmissionStats.zip
