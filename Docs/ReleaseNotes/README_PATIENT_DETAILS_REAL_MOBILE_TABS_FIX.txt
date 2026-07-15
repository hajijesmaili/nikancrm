NikanCRM - Patient Details Real Mobile Tabs Fix

This version fixes the patient details tab selector visibility issue.

Problem:
The mobile select menu for patient file sections (hospitalization/history/summary/etc.) could appear on desktop together with the desktop pill tabs.

Fix:
- Mobile select is hidden by default.
- It is shown only on real narrow touch/mobile screens using CSS: max-width + pointer: coarse.
- Desktop pill tabs are shown on desktop even if browser zoom/breakpoint rules conflict.
- JavaScript fallback uses the same rule.

This version keeps previous DuplicatePatientPrevention changes.
