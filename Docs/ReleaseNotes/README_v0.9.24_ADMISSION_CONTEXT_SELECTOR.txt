NikanCRM v0.9.24 - Admission Context Selector

Release type: Development / Safe UI step
Database changes: None
Migration required: No
Production safety: Safe after normal build and smoke test

Changes:
- Added an admission context selector to the patient details page.
- The latest hospitalization is selected by default.
- User can switch the active hospitalization from inside the patient file.
- Shows hospital, ward, physician, admission date and hospitalization status.
- No existing tabs are filtered yet; this version only introduces the safe context UI foundation for the next Admission-Centric sprint.

Recommended tests:
1. Open a patient with no hospitalization.
2. Open a patient with one hospitalization.
3. Open a patient with multiple hospitalizations and switch between them.
4. Confirm all existing patient tabs still open normally.
5. Confirm no database update is required.
