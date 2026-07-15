NikanCRM - All Table Sort Enhancement

This version adds a global client-side sortable behavior for data tables across the application.

What changed:
- Added wwwroot/js/table-sort.js
- Added wwwroot/css/table-sort.css
- Registered both files in Views/Shared/_Layout.cshtml

Behavior:
- Informational table columns become clickable/sortable automatically.
- Action columns such as عملیات، تماس، پرونده، فایل، مشاهده، ویرایش are excluded.
- Persian/Arabic digits are normalized before sorting.
- Jalali-style dates like 1405/04/31 are sorted as dates.
- Numeric values like amounts/counts are sorted numerically.
- Existing server-side sortable tables are not overridden when their headers already use the existing sortable-header pattern.

Note:
This is client-side sorting for rendered rows. Tables with server-side paging still sort the currently displayed page unless that page has its own server-side sorting implementation.
