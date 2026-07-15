NikanCRM - Patient Details Razor @media Fix

This version fixes Razor compilation error CS0103 in Views/Patients/Details.cshtml.
Cause: CSS @media inside .cshtml was interpreted by Razor as C# expression.
Fix: Changed @media to @@media inside inline style block.

Previous changes are preserved.
