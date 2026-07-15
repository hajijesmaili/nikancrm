NikanCRM - Referrer Per Hospitalization Fix

Changes:
- Added ReferrerId, EntrySource, ReferrerDescription to PatientHospitalization.
- Added referrer/source section to hospitalization create/edit form.
- Default hospitalization referrer/source is copied from patient when creating admission.
- Hospitalization list and patient file hospitalization tab now show admission-specific referrer/source.
- Added PatientHospitalizationId to ReferrerPayment.
- Referrer payments can now be connected to a specific hospitalization.
- Payment lists/report show the linked hospitalization.
- Added auto schema update for existing databases.
- Development connection string set to localdb NikanCRMDb with AutoCreateDatabase=true.

Notes:
- Patient-level Referrer/EntrySource remains as initial referrer/source.
- Hospitalization-level Referrer/EntrySource is the real source for each admission.
