NikanCRM v0.9.31 - FollowUp Design System Sprint

Changes:
- FollowUp list refined under the centralized Design System rule.
- Added an all-followups stat card to complete the dashboard row.
- Removed hidden/empty chip from FollowUps/Index.cshtml.
- Added a modern empty state for no follow-up results.
- Replaced the tiny result dot with a clearer compact result badge.
- Kept long follow-up results out of the table; results are displayed via modal to avoid table layout breakage.
- Added follow-up UI styles to wwwroot/css/nikancrm-design-system.css.
- No CSS was added inside Razor Views.

Note:
- dotnet CLI was not available in this environment, so build verification must be run locally/server-side.
