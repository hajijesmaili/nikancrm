NikanCRM v0.9.33 - Global Table Alignment Final Fix

Changes:
- Fixed the root cause of table misalignment: td.action-cell was inheriting display:flex from old site.css.
- Forced all action cells to remain display:table-cell, and moved flex layout only to the inner action container.
- Standardized vertical alignment and row borders for Patient Details internal tables, especially hospitalization history.
- Kept CSS centralized; no CSS was added to Razor views.

Note:
- Build was not executed in this environment because dotnet SDK is not installed.
