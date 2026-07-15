# NikanCRM v1.0 RC22 - Internal Prescription Form Layout Fix

## Changes
- Fixed internal prescription request form layout.
- Main information and notes cards now span the full width.
- Payment and prescription/SMS cards are aligned in a stable two-column row.
- Reduced broken/empty visual gaps between panels.
- Removed duplicate public `/rx` button from prescription management header and kept only the public services portal button.

## Database Changes
No database changes.

## Test Checklist
- Build Solution
- Open `/PrescriptionRequests/Create`
- Test internal prescription create/edit form layout
- Open/close details section
- Test desktop and mobile widths
- Open `/prescriptions` and verify only one public services action remains
- Verify `/services` and `/rx` still work
