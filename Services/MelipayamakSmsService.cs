using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Services;

public class MelipayamakSmsService : ISmsService
{
    private readonly AppDbContext _context;
    private readonly HttpClient _httpClient;
    private readonly SmsOptions _options;
    private readonly ISmsSettingsService _smsSettingsService;
    private readonly ILogger<MelipayamakSmsService> _logger;
    private readonly IPrescriptionRequestService _prescriptionRequestService;

    public MelipayamakSmsService(
        AppDbContext context,
        HttpClient httpClient,
        IOptions<SmsOptions> options,
        ISmsSettingsService smsSettingsService,
        ILogger<MelipayamakSmsService> logger,
        IPrescriptionRequestService prescriptionRequestService)
    {
        _context = context;
        _httpClient = httpClient;
        _options = options.Value;
        _smsSettingsService = smsSettingsService;
        _logger = logger;
        _prescriptionRequestService = prescriptionRequestService;
    }

    public async Task<SmsSendResult> SendAsync(SmsSendRequest request, CancellationToken cancellationToken = default)
    {
        request.RecipientMobile = NormalizeMobile(request.RecipientMobile);
        request.MessageText = (request.MessageText ?? string.Empty).Trim();

        var log = new SmsMessageLog
        {
            RecipientMobile = request.RecipientMobile,
            MessageText = request.MessageText,
            MessageType = string.IsNullOrWhiteSpace(request.MessageType) ? "عمومی" : request.MessageType,
            Provider = "ملی پیامک",
            Status = "در انتظار ارسال",
            EntityName = request.EntityName,
            EntityId = request.EntityId,
            PatientId = request.PatientId,
            CreatedByUserId = request.CreatedByUserId,
            CreatedAt = DateTime.Now
        };
        _context.SmsMessageLogs.Add(log);
        await _context.SaveChangesAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(request.RecipientMobile) || string.IsNullOrWhiteSpace(request.MessageText))
        {
            log.Status = "ارسال نشد";
            log.ErrorMessage = "شماره موبایل یا متن پیامک خالی است.";
            await _context.SaveChangesAsync(cancellationToken);
            return new SmsSendResult { Succeeded = false, Status = log.Status, ErrorMessage = log.ErrorMessage, LogId = log.Id };
        }

        var settings = await _smsSettingsService.GetEffectiveSettingsAsync(cancellationToken);

        if (!settings.Enabled)
        {
            log.Status = "ثبت شد - ارسال غیرفعال";
            log.ProviderResponse = "ارسال واقعی پیامک در تنظیمات سامانه غیرفعال است.";
            await _context.SaveChangesAsync(cancellationToken);
            return new SmsSendResult { Succeeded = true, Status = log.Status, ProviderResponse = log.ProviderResponse, LogId = log.Id };
        }

        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(Math.Max(5, settings.TimeoutSeconds)));

            if (string.IsNullOrWhiteSpace(settings.ApiKey))
            {
                log.Status = "ارسال نشد";
                log.ErrorMessage = "API Key ملی پیامک تنظیم نشده است.";
                await _context.SaveChangesAsync(cancellationToken);
                return new SmsSendResult { Succeeded = false, Status = log.Status, ErrorMessage = log.ErrorMessage, LogId = log.Id };
            }

            if (string.IsNullOrWhiteSpace(settings.From))
            {
                log.Status = "ارسال نشد";
                log.ErrorMessage = "شماره خط ارسال کننده تنظیم نشده است.";
                await _context.SaveChangesAsync(cancellationToken);
                return new SmsSendResult { Succeeded = false, Status = log.Status, ErrorMessage = log.ErrorMessage, LogId = log.Id };
            }

            var apiBaseAddress = NormalizeApiBaseAddress(settings.ApiUrl);
            var endpoint = $"api/send/simple/{Uri.EscapeDataString(settings.ApiKey.Trim())}";
            var requestUri = new Uri(apiBaseAddress, endpoint);

            var payload = new
            {
                from = settings.From.Trim(),
                to = request.RecipientMobile,
                text = request.MessageText
            };

            var response = await _httpClient.PostAsJsonAsync(requestUri, payload, cts.Token);
            var body = await response.Content.ReadAsStringAsync(cts.Token);

            log.ProviderStatusCode = ((int)response.StatusCode).ToString();
            log.ProviderResponse = body;
            log.SentAt = DateTime.Now;
            log.Status = response.IsSuccessStatusCode ? "ارسال شد" : "ارسال نشد";
            log.ProviderMessageId = TryExtractMessageId(body);
            await _context.SaveChangesAsync(cancellationToken);

            return new SmsSendResult
            {
                Succeeded = response.IsSuccessStatusCode,
                Status = log.Status,
                ProviderStatusCode = log.ProviderStatusCode,
                ProviderResponse = body,
                ProviderMessageId = log.ProviderMessageId,
                LogId = log.Id,
                ErrorMessage = response.IsSuccessStatusCode ? null : "پاسخ ناموفق از ملی پیامک دریافت شد."
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SMS send failed. Recipient: {RecipientMobile}", request.RecipientMobile);
            log.Status = "ارسال نشد";
            log.ErrorMessage = ex.Message;
            await _context.SaveChangesAsync(CancellationToken.None);
            return new SmsSendResult { Succeeded = false, Status = log.Status, ErrorMessage = ex.Message, LogId = log.Id };
        }
    }

    public async Task<SmsSendResult> SendPrescriptionTrackingCodeAsync(int prescriptionRequestId, int? userId = null, CancellationToken cancellationToken = default)
    {
        var request = await _context.PrescriptionRequests
            .Include(x => x.Patient)
            .FirstOrDefaultAsync(x => x.Id == prescriptionRequestId, cancellationToken);

        if (request == null)
            return new SmsSendResult { Succeeded = false, Status = "ارسال نشد", ErrorMessage = "درخواست نسخه یافت نشد." };

        if (request.Patient == null)
        {
            await _context.Entry(request).Reference(x => x.Patient).LoadAsync(cancellationToken);
        }

        var mobile = request.CompanionMobile;
        if (string.IsNullOrWhiteSpace(mobile)) mobile = request.Patient?.FollowUpPreferredMobile;
        if (string.IsNullOrWhiteSpace(mobile)) mobile = request.Patient?.Mobile;

        var text = _prescriptionRequestService.BuildTrackingSms(request);
        var result = await SendAsync(new SmsSendRequest
        {
            RecipientMobile = mobile ?? string.Empty,
            MessageText = text,
            MessageType = "کد رهگیری نسخه",
            EntityName = "PrescriptionRequest",
            EntityId = request.Id,
            PatientId = request.PatientId,
            CreatedByUserId = userId
        }, cancellationToken);

        request.SmsText = text;
        request.SmsStatus = result.Succeeded ? "ارسال موفق" : "ارسال ناموفق";
        request.PrescriptionSmsStatus = result.Succeeded ? NikanCRM.Models.PrescriptionSmsStatus.Success : NikanCRM.Models.PrescriptionSmsStatus.Failed;
        request.PrescriptionStatus = result.Succeeded ? NikanCRM.Models.PrescriptionStatus.Sent : request.PrescriptionStatus;
        request.SmsSentAt = result.Succeeded ? DateTime.Now : request.SmsSentAt;
        request.UpdatedAt = DateTime.Now;
        await _context.SaveChangesAsync(cancellationToken);

        return result;
    }

    private static Uri NormalizeApiBaseAddress(string? apiUrl)
    {
        var value = string.IsNullOrWhiteSpace(apiUrl)
            ? "https://console.melipayamak.com"
            : apiUrl.Trim();

        if (value.Contains("/api/send/simple", StringComparison.OrdinalIgnoreCase))
        {
            value = "https://console.melipayamak.com";
        }

        if (!value.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            value = "https://console.melipayamak.com";
        }

        if (!value.EndsWith('/')) value += "/";
        return new Uri(value);
    }

    private static string NormalizeMobile(string? mobile)
    {
        if (string.IsNullOrWhiteSpace(mobile)) return string.Empty;
        var normalized = mobile.Trim().Replace(" ", string.Empty).Replace("-", string.Empty);
        return normalized;
    }

    private static string? TryExtractMessageId(string response)
    {
        if (string.IsNullOrWhiteSpace(response)) return null;
        try
        {
            using var doc = JsonDocument.Parse(response);
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                foreach (var name in new[] { "Value", "value", "messageid", "MessageId", "id" })
                {
                    if (doc.RootElement.TryGetProperty(name, out var property))
                        return property.ToString();
                }
            }
        }
        catch { }
        return response.Length <= 100 ? response : null;
    }
}
