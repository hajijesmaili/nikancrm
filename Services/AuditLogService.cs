using System.Security.Claims;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Services;

public class AuditLogService : IAuditLogService
{
    private readonly AppDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuditLogService(AppDbContext context, IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task LogAsync(string actionType, string description, string? entityName = null, int? entityId = null, int? patientId = null, int? appUserId = null)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        var currentUserIdText = httpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        int? currentUserId = int.TryParse(currentUserIdText, out var parsedUserId) ? parsedUserId : null;

        var log = new ActivityLog
        {
            PatientId = patientId,
            AppUserId = appUserId ?? currentUserId,
            ActionType = actionType,
            Description = description,
            EntityName = entityName,
            EntityId = entityId,
            IpAddress = GetClientIp(httpContext),
            UserAgent = httpContext?.Request.Headers.UserAgent.ToString(),
            RequestPath = httpContext?.Request.Path.Value,
            HttpMethod = httpContext?.Request.Method,
            CreatedAt = DateTime.Now
        };

        _context.ActivityLogs.Add(log);
        await _context.SaveChangesAsync();
    }

    private static string? GetClientIp(HttpContext? httpContext)
    {
        if (httpContext == null) return null;

        var forwardedFor = httpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(forwardedFor))
            return forwardedFor.Split(',').FirstOrDefault()?.Trim();

        return httpContext.Connection.RemoteIpAddress?.ToString();
    }
}
