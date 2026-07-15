# NikanCRM v1.0 RC21 - Internal Prescription Form Redesign

## Changes
- Redesigned internal prescription create/edit form into clear cards.
- Focused primary workflow on patient, doctor, insurance, service, payment, prescription tracking code, and notes.
- Moved less-used fields to a collapsible "جزئیات بیشتر" section.
- Improved visual hierarchy and sticky save actions.
- Added all styles to the global design system CSS. No inline CSS was added.

## Database changes
No database changes.

## Test checklist
- Build Solution.
- Open /PrescriptionRequests/Create.
- Create prescription request with selected patient, insurance and payment info.
- Edit existing prescription request.
- Expand and use "جزئیات بیشتر".
- Verify Persian date pickers still work.
- Verify mobile and desktop layout.
