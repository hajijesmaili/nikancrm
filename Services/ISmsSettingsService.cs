using NikanCRM.Models;

namespace NikanCRM.Services;

public interface ISmsSettingsService
{
    Task<SmsSettingsSnapshot> GetEffectiveSettingsAsync(CancellationToken cancellationToken = default);
    Task<SmsSettingsViewModel> GetViewModelAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(SmsSettingsViewModel model, CancellationToken cancellationToken = default);
}
