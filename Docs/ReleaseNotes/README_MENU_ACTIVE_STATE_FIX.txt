Menu active state persistence fix

- Keeps the active desktop sidebar group based on the current page URL.
- Opens Follow-up, Admission, Services, Reports, etc. instead of always leaving Patients open.
- Stores the last clicked menu link in sessionStorage so duplicate report links open the group the user actually clicked.
- Applies the same active state behavior to the mobile full menu.
