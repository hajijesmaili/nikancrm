# RC31.4 - Global Back Buttons / HomeCare Navigation Fix

## Changes
1. Added explicit back button to HomeCare Details page.
2. Added bottom back actions to HomeCare Details so user never gets stuck after scrolling.
3. Added BackUrl to HomeCare create/edit/result/delete pages.
4. Added BackUrl to HomeCare visit create/edit/delete pages.
5. Improved shared `_PageHeader` so back button can render together with page actions, not only when there are no actions.

## Test Checklist
- Login as homecare1 / 123456.
- Dashboard -> HomeCare list -> Details: back button should be visible.
- Details -> Register Visit -> Back should return to Details.
- Details -> Edit/Result/Delete -> Back should return to Details.
- Edit Visit/Delete Visit -> Back should return to Details.
- Admin pages using `_PageHeader` should still render action buttons correctly.
