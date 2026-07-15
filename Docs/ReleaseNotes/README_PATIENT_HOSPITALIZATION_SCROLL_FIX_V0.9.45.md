# NikanCRM v0.9.45 - Patient Hospitalization Scroll Fix

## Changes
- Removed the unnecessary horizontal scrollbar from the hospitalization history table inside patient details on desktop.
- The hospitalization table now fits inside the patient details card using fixed table layout and controlled column widths.
- Mobile and tablet responsive behavior is preserved.
- No CSS was added inside Razor views.

## Database changes
- None.

## Test before publish
- Build Solution.
- Open patient details.
- Check hospitalization history table.
- Confirm there is no horizontal scrollbar on desktop.
- Confirm action buttons remain aligned.
- Check mobile/tablet width if possible.
