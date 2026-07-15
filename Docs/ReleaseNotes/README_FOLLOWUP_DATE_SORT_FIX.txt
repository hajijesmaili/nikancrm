NikanCRM - FollowUp Date Sort Fix

Changes:
- Fixed server-side sorting for FollowUps date/due column.
- Added sort aliases for تاریخ/موعد, موعد and legacy numeric key 2.
- Added explicit data-sort-key attributes to FollowUps table headers so the global table-sort script sends stable sort keys.
- Marked operations column as not sortable.

Result:
Clicking تاریخ/موعد in /FollowUps now sorts by FollowUpDate ascending/descending while preserving filters and paging reset.
