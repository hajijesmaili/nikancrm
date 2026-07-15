# RC37 - HomeCare Smart Nurse Assignment

## Workflow
- If the patient previously had an active nurse in the same HomeCare company, that nurse is selected automatically.
- If the company has exactly one active HomeCare nurse, that nurse is selected automatically.
- Otherwise the HomeCare plan remains in "نیازمند تخصیص پرستار" and the company admin assigns only exceptional cases.

## Company admin UX
- New "نیازمند تخصیص" filter in the HomeCare list.
- "تخصیص پرستار / تغییر پرستار" action on list and details pages.
- Only active nurses of the same company can be selected.
- Removing an assignment preserves all historical reports and returns the plan to the unassigned queue.
