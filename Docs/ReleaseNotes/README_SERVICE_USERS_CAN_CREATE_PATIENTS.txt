Service users patient creation access fix

Changes:
- Service-domain users (e.g. speech therapy / neuromodulation / any user with ServiceDomains) can access Patients/Create.
- Service-domain users can access Patients/Details so they can view the patient record after creation or from service links.
- The desktop sidebar, mobile bottom nav, mobile menu, quick-create modal, and service dashboard quick actions now show "بیمار جدید" for service-domain users.
- After a service-domain user creates a patient, they are redirected directly to PatientServices/Create with the new patient selected, so they can immediately register the service.
- General patient list access is still not opened for service-domain users.
