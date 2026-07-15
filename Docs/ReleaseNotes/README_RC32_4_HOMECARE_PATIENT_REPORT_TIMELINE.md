# RC32.4 - HomeCare Patient Report Timeline

## Changes
- HomeCare visit details now shows a full patient-level HomeCare report timeline.
- Current report is highlighted in the timeline.
- Previous reports include visit time, nurse/company, vital signs summary, nurse report summary, physician order summary, review status, priority, and order seen time.
- Controller now loads all HomeCare visits for the same patient in `Details` and passes them via `ViewBag.PatientHomeCareTimeline`.

## Files changed
- Controllers/HomeCareVisitsController.cs
- Views/HomeCareVisits/Details.cshtml
