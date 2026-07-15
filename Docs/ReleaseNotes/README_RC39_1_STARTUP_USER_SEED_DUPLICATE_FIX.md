# RC39.1 – Startup User Seed Duplicate Fix

## Fixed

- Removed fixed `Id == 1` matching from the initial administrator seed.
- Prevented the administrator seed from renaming an account to a username already owned by another user.
- Preserved the existing administrator username when `ADMIN_USERNAME` conflicts with an operational account such as `homecare1`.
- Made operational user seeding use username as the primary identity and avoided unsafe matching by full name or empty/shared mobile number.
- Added duplicate-username checks before updating operational seed accounts.
- Startup seeding is now repeatable and does not fail with `IX_AppUsers_Username` duplicate-key errors.

## Database

No database schema change is required.
