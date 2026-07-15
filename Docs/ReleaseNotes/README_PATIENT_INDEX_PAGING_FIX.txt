NikanCRM - Patient Index Paging Fix

Changes:
- Added reusable Models/PagedResult.cs.
- Added server-side paging to PatientsController.Index.
- Patient list now supports page and pageSize query parameters.
- Default page size: 25.
- Allowed page sizes: 10, 25, 50, 100.
- Existing filters q/path/status are preserved across pages.
- Added Persian paging summary and pagination controls to Views/Patients/Index.cshtml.
- Previous cumulative changes are preserved.

Note:
- dotnet CLI was not available in the build environment, so build could not be executed here.
