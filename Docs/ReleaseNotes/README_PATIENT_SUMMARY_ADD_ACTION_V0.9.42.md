# NikanCRM v0.9.42 - Patient Summary Add Action

## Changes
- Converted the patient summary quick action from eye/view to plus/add.
- The plus action opens the patient edit form with returnUrl, so doctor notes / patient summary can be added or edited directly.
- Updated the summary panel action label to `ثبت / ویرایش توضیحات`.

## Database Changes
- None.

## Test Checklist
- Build Solution.
- Open a patient details page.
- In the patient file action cards, check that `خلاصه پرونده` quick button shows plus icon.
- Click `ثبت توضیحات` and verify it opens patient edit form.
- Save description and verify return to patient file and summary text display.
- Verify no layout/CSS regression.
