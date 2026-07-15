NikanCRM - PatientHospitalizations Full Filters

Changes:
- Added complete filters to PatientHospitalizations/Index:
  * Search by patient name, mobile, national code, hospital, ward, reason, diagnosis, description
  * Hospital
  * Ward/department
  * Doctor
  * Status
  * Admission date range
  * Discharge date range
- Preserves filters during paging via existing shared _Paging component.
- Default page size remains 10.
- Hospital change refreshes the ward dropdown via GetDepartments without page reload.
