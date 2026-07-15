NikanCRM - All Modules Paging Fix

Changes:
- Default page size changed from 25 to 10.
- Added reusable server-side paging model and helper:
  - Models/PagedResult.cs
  - Models/PagingExtensions.cs
  - Views/Shared/_Paging.cshtml
- Replaced the page-size dropdown with clean horizontal buttons: 10, 25, 50, 100.
- Added paging to these modules:
  - Patients
  - Doctors
  - Services
  - Appointments
  - FollowUps
  - PatientHospitalizations
  - PatientLabTests
  - PatientReferrals
  - PatientServices
  - HomeCarePlans
  - Referrers
  - ReferrerPayments
  - Notifications
  - Hospitals
  - SettingOptions
  - Users
  - Detailed Reports pages: Patients, FollowUps, Services, Referrals, HomeCare, Finance
- Paging preserves current query-string filters.
- Changing page size resets page to 1 and keeps filters.
- Previous changes are preserved, including duplicate patient prevention and patient list edit button.

Important:
- Local run should remain HTTP-only.
- Local connection string remains:
  Server=(localdb)\\MSSQLLocalDB;Database=NikanCRMDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
