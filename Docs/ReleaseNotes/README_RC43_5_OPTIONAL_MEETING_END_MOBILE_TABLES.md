# RC43.5 – Optional Meeting End Time & Mobile Tables

## Changes
- Meeting EndAt is nullable in model, view model, startup schema, and database script.
- End time is optional in create/edit forms. Validation runs only when an end time is entered.
- Meeting list/details display a start-only format when EndAt is empty.
- Reminders remain based solely on StartAt.
- All responsive table wrappers now contain wide tables with smooth horizontal scrolling on mobile.
- Mobile cells use readable widths and wrapping; the page itself no longer becomes wider than the viewport.

## Database
Startup applies the nullable column change idempotently. Manual script: DatabaseScripts/RC43_5_OptionalMeetingEndAt.sql

## Publish
Rebuild/recreate the application container. No data is deleted. Existing EndAt values remain unchanged.
