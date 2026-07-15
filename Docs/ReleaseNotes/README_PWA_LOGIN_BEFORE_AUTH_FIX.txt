NikanCRM - PWA Login Prompt Fix

Changes:
- The Add to Home Screen / install message is now rendered inside the login page before authentication.
- The prompt is removed from the authenticated layout and will not appear after login.
- It is visible in desktop responsive testing too, not only real mobile user agents.
- The install script and service worker cache version were changed to avoid old cached behavior.
