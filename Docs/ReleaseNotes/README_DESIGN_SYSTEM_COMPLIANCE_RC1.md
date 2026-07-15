# NikanCRM v1.0 RC1 - Design System Compliance

## Scope
This release aligns the Activity Log report with the global NikanCRM Design System and fixes the underlying model/controller mismatch for the report page.

## Changes
- Activity Log now returns `PagedResult<ActivityLog>` instead of a raw list.
- Activity Log paging now uses the global `_Paging` partial.
- Filters now use the same Persian/Jalali date picker pattern as other reports.
- Activity Log table now uses the global `panel`, `table-responsive-mobile`, `nikan-table`, and `status-badge` styles.
- Search button now uses the global `btn-main` style.
- Query values are preserved through paging by the shared `_Paging` partial.

## Database Changes
No database changes.

## Test Checklist Before Publish
1. Build Solution.
2. Login as Admin.
3. Open: مدیریت سیستم > تاریخچه فعالیت کاربران / Activity Logs.
4. Confirm the report visually matches other reports.
5. Test Jalali date picker for From/To dates.
6. Search by text, user, action type, entity and date range.
7. Test paging and page size buttons while filters remain active.
8. Test responsive display on mobile width.

## Notes
The environment used to prepare this package does not have the .NET SDK installed, so final Build/Publish validation must be performed in Visual Studio or the deployment pipeline.
