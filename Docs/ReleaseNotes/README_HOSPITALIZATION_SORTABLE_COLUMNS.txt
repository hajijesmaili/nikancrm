NikanCRM - Hospitalization Sortable Columns Fix

Changes:
- Added sortable columns to PatientHospitalizations/Index:
  Patient, Hospital, Ward, Doctor, Admission Date, Discharge Date, Status.
- Default sort is latest admission first:
  sortBy=admission, sortDir=desc.
- Sorting preserves current filters and pageSize.
- Applying filters preserves current sorting and resets page to 1 when changing sort.
- Added sort icons and active sort styling.

Notes:
- No database migration is required.
- Build was not executed in this environment because dotnet SDK is not installed.
