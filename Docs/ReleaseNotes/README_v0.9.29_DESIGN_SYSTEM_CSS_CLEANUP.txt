NikanCRM v0.9.29 - Design System CSS Cleanup

Scope:
- Removed all <style> blocks from Razor views.
- Removed all inline style="..." attributes from Razor views.
- Replaced JavaScript style.display toggles inside views with classList.toggle('d-none') or hidden handling.
- Migrated view-level CSS into wwwroot/css/nikancrm-design-system.css under the v1.1 migration section.

Affected files:
- Views/Patients/Details.cshtml
- Views/Patients/Index.cshtml
- Views/Shared/_Paging.cshtml
- Views/PatientHospitalizations/Index.cshtml
- Views/SettingOptions/_Form.cshtml
- Views/FollowUps/Index.cshtml
- Views/Shared/_Layout.cshtml
- Views/PatientHospitalizations/_Form.cshtml
- Views/FollowUps/_Form.cshtml
- Views/FollowUps/Result.cshtml
- Views/PatientServices/_Form.cshtml
- Views/PatientReferrals/_Form.cshtml
- wwwroot/css/nikancrm-design-system.css

Validation performed in this environment:
- grep check passed: no <style>, style="...", style='...', or style.display remains inside Views.
- dotnet build could not be executed because the runtime container does not have dotnet installed.

Design rule from this version onward:
- Razor views should contain only HTML/Razor markup, Bootstrap/design-system classes, and data attributes.
- All page/component styling must live in central CSS files.
