# RC40.2.1 - Hospital Visit Dashboard Razor Media Build Fix

- Fixed Razor parsing of the CSS media query in `Views/HospitalVisitStatistics/Index.cshtml`.
- Changed `@media` to `@@media` inside the Razor view so the generated CSS contains a normal `@media` rule.
- Resolves CS0103 errors for `media`, `max`, `width`, and `px`, plus related syntax errors on line 12.
- No database changes are required.
