using NikanCRM.Models;

namespace NikanCRM.Services;

public interface IAuditLogService
{
    Task LogAsync(string actionType, string description, string? entityName = null, int? entityId = null, int? patientId = null, int? appUserId = null);
}
