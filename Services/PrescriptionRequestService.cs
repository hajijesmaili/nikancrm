using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;


namespace NikanCRM.Services;

public class PrescriptionRequestService : IPrescriptionRequestService
{
    private readonly AppDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IConfiguration _configuration;

    public PrescriptionRequestService(
        AppDbContext context,
        IHttpContextAccessor httpContextAccessor,
        IConfiguration configuration)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _configuration = configuration;
    }

    public async Task<MedicalService?> GetDefaultPrescriptionServiceAsync()
    {
        return await _context.MedicalServices
            .Where(x => x.IsActive && (x.Title.Contains("نسخه") || x.Title.Contains("مشاوره نسخه") || x.Title.Contains("نسخه‌نویسی")))
            .OrderByDescending(x => x.Title.Contains("نسخه‌نویسی"))
            .ThenBy(x => x.Id)
            .FirstOrDefaultAsync();
    }

    public string BuildTrackingSms(PrescriptionRequest request)
    {
        var token = string.IsNullOrWhiteSpace(request.PublicViewToken)
            ? request.PrescriptionTrackingCode
            : request.PublicViewToken;

        var link = BuildAbsolutePrescriptionLink(token);

        const string template = "بیمار گرامی\nنسخه شما در سامانه نیکان سلامت ثبت شد.\nبرای مشاهده نسخه روی لینک زیر کلیک نمایید.\n{{PrescriptionLink}}\nنیکان سلامت";
        return SmsTemplateRenderer.Render(template, new Dictionary<string, string?>
        {
            ["PrescriptionLink"] = link
        });
    }

    private string BuildAbsolutePrescriptionLink(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return string.Empty;

        var safeToken = Uri.EscapeDataString(token.Trim());
        var publicBaseUrl = GetPublicBaseUrl();

        if (string.IsNullOrWhiteSpace(publicBaseUrl))
        {
            // Final fallback. This should rarely be used because Program.cs registers IHttpContextAccessor.
            publicBaseUrl = "https://crm.nikansalamat.com";
        }

        return $"{publicBaseUrl.TrimEnd('/')}/rx/{safeToken}";
    }

    private string? GetPublicBaseUrl()
    {
        var configuredBaseUrl = _configuration["App:PublicBaseUrl"]
            ?? _configuration["PublicBaseUrl"];

        if (!string.IsNullOrWhiteSpace(configuredBaseUrl))
        {
            return configuredBaseUrl.Trim().TrimEnd('/');
        }

        var request = _httpContextAccessor.HttpContext?.Request;
        if (request?.Host.HasValue == true)
        {
            return $"{request.Scheme}://{request.Host.Value}";
        }

        return null;
    }
}
