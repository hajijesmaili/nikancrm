# NikanCRM v0.9.44 - Patient Summary Textarea Size

## Changes
- Increased the default writing area for Patient Description / Summary.
- Added dedicated design-system class for the patient summary textarea.
- Improved display area of the saved patient summary in the Patient Details summary tab.
- Preserved the no-inline-CSS rule.

## Database Changes
None.

## Test Checklist
- Build Solution.
- Open Patient Details > Summary tab.
- Click Add/Edit summary.
- Confirm edit form focuses on the larger Description / Summary textarea.
- Save a long multi-line summary.
- Confirm the summary displays with proper spacing and line breaks.
