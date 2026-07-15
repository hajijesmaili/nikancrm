# NikanCRM v1.0 RC4 - Timeline Engine Foundation

## Changes
- Added `PatientTimelineItem` view model.
- Added a new Timeline section to the patient record page.
- Timeline aggregates existing patient events from:
  - Patient registration
  - Hospitalizations and discharges
  - Service records
  - Follow-ups
  - Referrals and completed referrals
  - Home care plans and visits
  - Case closure
- Added responsive timeline styling to the global stylesheet.
- No inline CSS was added to Razor views.

## Database Changes
None.

## Test Checklist Before Publish
- Build Solution.
- Login with Admin.
- Open a patient record.
- Click the new `تایم‌لاین` card.
- Verify hospitalization, services, follow-ups, referrals, and home care events appear.
- Verify event ordering is newest first.
- Test a patient with minimal data.
- Test mobile and desktop display.
