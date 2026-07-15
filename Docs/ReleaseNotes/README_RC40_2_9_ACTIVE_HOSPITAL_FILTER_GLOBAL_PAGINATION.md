# RC40.2.9 – Active Hospital Filter & Global Pagination

## Changes

- Dashboard and today-status calculations now use only active hospitals.
- Inactive hospitals are excluded from completion percentage, unregistered count, and action list.
- Historical records of inactive hospitals remain available when already stored.
- Visit history now uses the shared `_Paging` component used across NikanCRM.
- Page size supports the global values 10, 25, 50, and 100.
- Current filters are preserved while changing page or page size.
- No database migration is required.
