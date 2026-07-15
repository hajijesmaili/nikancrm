# NikanCRM v1.0 RC10 - SmsTemplateFormatFix

## Changes
- Fixed SMS template placeholders that caused `Input string was not in a correct format` during database readiness/schema bootstrap.
- Replaced unsafe `{TrackingCode}` / `{RequestCode}` SQL-seeded placeholders with safe `{{TrackingCode}}` / `{{RequestCode}}` placeholders.
- Added `SmsTemplateRenderer` to render both `{{Token}}` and legacy `{Token}` placeholders safely without `string.Format`.
- Updated prescription tracking SMS generation to use safe placeholder rendering.

## Database changes
No schema change.

## Test checklist
- Build Solution.
- Run project and confirm `Database is ready` passes.
- Keep `Sms:Enabled=false` during local test.
- Open public prescription request form.
- Submit a public prescription request.
- Register prescription tracking code.
- Confirm SMS log is created without format error.
- Open `/SmsLogs`.
