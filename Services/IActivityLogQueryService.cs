using Microsoft.AspNetCore.Mvc.Rendering;
using NikanCRM.Models;

namespace NikanCRM.Services;

public interface IActivityLogQueryService
{
    Task<PagedResult<ActivityLog>> GetPagedAsync(AuditLogFilterViewModel filter);
    Task<IReadOnlyList<SelectListItem>> GetUserOptionsAsync(int? selectedUserId = null);
    Task<IReadOnlyList<SelectListItem>> GetActionTypeOptionsAsync(string? selectedActionType = null);
    Task<IReadOnlyList<SelectListItem>> GetEntityNameOptionsAsync(string? selectedEntityName = null);
}
