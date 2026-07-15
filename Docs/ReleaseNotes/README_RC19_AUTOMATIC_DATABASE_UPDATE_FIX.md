# NikanCRM v1.0 RC19 - Automatic Database Update Fix

## Changes
- Manual SQL script dependency for prescription receipt and insurance fields has been removed.
- Automatic startup schema update now adds missing PrescriptionRequests columns:
  - InsuranceType
  - PaymentReceiptFileName
  - PaymentReceiptFilePath
  - PaymentReceiptContentType
  - PaymentReceiptFileSize
- New databases created from this version include these columns from the initial table creation path.

## Database Changes
Yes. Applied automatically on application startup through the existing Database readiness/update routine. No manual SQL execution is required.

## Test Checklist
- Build Solution
- Run project and confirm Database is ready
- Open /rx
- Select insurance type
- Upload payment receipt
- Submit prescription request
- Open /prescriptions and details
