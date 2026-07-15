using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Services;

public class SmsSettingsService : ISmsSettingsService
{
    public const string GroupKey = "SmsSettings";

    private readonly AppDbContext _context;
    private readonly SmsOptions _options;

    public SmsSettingsService(AppDbContext context, IOptions<SmsOptions> options)
    {
        _context = context;
        _options = options.Value;
    }

    public async Task<SmsSettingsSnapshot> GetEffectiveSettingsAsync(CancellationToken cancellationToken = default)
    {
        var values = await _context.SettingOptions
            .Where(x => x.GroupKey == GroupKey && x.IsActive)
            .ToDictionaryAsync(x => x.Title, x => x.Value, cancellationToken);

        return new SmsSettingsSnapshot
        {
            Enabled = ReadBool(values, "Enabled", _options.Enabled),
            Provider = Read(values, "Provider", _options.Provider) ?? "Melipayamak",
            ApiUrl = Read(values, "ApiUrl", _options.ApiUrl) ?? "https://console.melipayamak.com",
            Username = Read(values, "Username", _options.Username),
            Password = Read(values, "Password", _options.Password),
            From = Read(values, "From", _options.From),
            ApiKey = Read(values, "ApiKey", _options.ApiKey),
            UseApiKey = true,
            UsePattern = ReadBool(values, "UsePattern", false),
            BodyId = Read(values, "BodyId", null),
            TimeoutSeconds = ReadInt(values, "TimeoutSeconds", _options.TimeoutSeconds <= 0 ? 20 : _options.TimeoutSeconds)
        };
    }

    public async Task<SmsSettingsViewModel> GetViewModelAsync(CancellationToken cancellationToken = default)
    {
        var settings = await GetEffectiveSettingsAsync(cancellationToken);
        return new SmsSettingsViewModel
        {
            Enabled = settings.Enabled,
            Provider = settings.Provider,
            ApiUrl = settings.ApiUrl,
            Username = settings.Username,
            Password = settings.Password,
            From = settings.From,
            ApiKey = settings.ApiKey,
            UseApiKey = settings.UseApiKey,
            UsePattern = settings.UsePattern,
            BodyId = settings.BodyId,
            TimeoutSeconds = settings.TimeoutSeconds,
            TestMessage = "این یک پیامک آزمایشی از سامانه راهبری درمان نیکان سلامت است."
        };
    }

    public async Task SaveAsync(SmsSettingsViewModel model, CancellationToken cancellationToken = default)
    {
        var pairs = new Dictionary<string, string?>
        {
            ["Enabled"] = model.Enabled.ToString(),
            ["Provider"] = string.IsNullOrWhiteSpace(model.Provider) ? "Melipayamak" : model.Provider.Trim(),
            ["ApiUrl"] = string.IsNullOrWhiteSpace(model.ApiUrl) ? "https://console.melipayamak.com" : model.ApiUrl.Trim(),
            ["Username"] = model.Username?.Trim(),
            ["Password"] = model.Password?.Trim(),
            ["From"] = model.From?.Trim(),
            ["ApiKey"] = model.ApiKey?.Trim(),
            ["UseApiKey"] = "True",
            ["UsePattern"] = model.UsePattern.ToString(),
            ["BodyId"] = model.BodyId?.Trim(),
            ["TimeoutSeconds"] = Math.Clamp(model.TimeoutSeconds, 5, 120).ToString()
        };

        foreach (var pair in pairs)
        {
            await UpsertAsync(pair.Key, pair.Value ?? string.Empty, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task UpsertAsync(string key, string value, CancellationToken cancellationToken)
    {
        var option = await _context.SettingOptions
            .FirstOrDefaultAsync(x => x.GroupKey == GroupKey && x.Title == key, cancellationToken);

        if (option == null)
        {
            option = new SettingOption
            {
                GroupKey = GroupKey,
                Title = key,
                Value = value,
                SortOrder = GetSortOrder(key),
                IsActive = true,
                CreatedAt = DateTime.Now,
                Description = "تنظیمات پیامک"
            };
            _context.SettingOptions.Add(option);
        }
        else
        {
            option.Value = value;
            option.IsActive = true;
            option.SortOrder = GetSortOrder(key);
        }
    }

    private static int GetSortOrder(string key) => key switch
    {
        "Enabled" => 10,
        "Provider" => 20,
        "ApiUrl" => 30,
        "Username" => 40,
        "Password" => 50,
        "ApiKey" => 60,
        "UseApiKey" => 70,
        "From" => 80,
        "UsePattern" => 90,
        "BodyId" => 100,
        "TimeoutSeconds" => 110,
        _ => 999
    };

    private static string? Read(IReadOnlyDictionary<string, string> values, string key, string? fallback)
        => values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : fallback;

    private static bool ReadBool(IReadOnlyDictionary<string, string> values, string key, bool fallback)
        => values.TryGetValue(key, out var value) && bool.TryParse(value, out var parsed) ? parsed : fallback;

    private static int ReadInt(IReadOnlyDictionary<string, string> values, string key, int fallback)
        => values.TryGetValue(key, out var value) && int.TryParse(value, out var parsed) ? parsed : fallback;
}
