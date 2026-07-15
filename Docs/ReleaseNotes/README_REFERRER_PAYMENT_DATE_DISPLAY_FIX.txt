Referrer Payment Date Display Fix

- Added PaymentDate display to ReferrerPayments/Index.
- Added PaymentDate display to patient details referrer payments table.
- Added PaymentDate display to referrer details payments table.
- Dates are displayed using PersianDateHelper.ToPersianDate().
- Referrer payments list now sorts by PaymentDate when available, falling back to CreatedAt.
- Previous cumulative fixes are preserved.
