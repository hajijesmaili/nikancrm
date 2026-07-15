using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Services;

public class ActivityLogQueryService : IActivityLogQueryService
{
    private readonly AppDbContext _context;

    public ActivityLogQueryService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<ActivityLog>> GetPagedAsync(AuditLogFilterViewModel filter)
    {
        filter.Page = PagingExtensions.NormalizePage(filter.Page);
        filter.PageSize = PagingExtensions.NormalizePageSize(filter.PageSize);

        var query = _context.ActivityLogs
            .Include(x => x.AppUser)
            .Include(x => x.Patient)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var q = filter.Q.Trim();
            query = query.Where(x =>
                x.ActionType.Contains(q) ||
                x.Description.Contains(q) ||
                (x.EntityName != null && x.EntityName.Contains(q)) ||
                (x.IpAddress != null && x.IpAddress.Contains(q)) ||
                (x.RequestPath != null && x.RequestPath.Contains(q)) ||
                (x.AppUser != null && x.AppUser.FullName.Contains(q)) ||
                (x.AppUser != null && x.AppUser.Username.Contains(q)) ||
                (x.Patient != null && (x.Patient.FirstName + " " + x.Patient.LastName).Contains(q)) ||
                (x.Patient != null && (x.Patient.LastName + " " + x.Patient.FirstName).Contains(q)));
        }

        if (!string.IsNullOrWhiteSpace(filter.ActionType))
            query = query.Where(x => x.ActionType == filter.ActionType);

        if (!string.IsNullOrWhiteSpace(filter.EntityName))
            query = query.Where(x => x.EntityName == filter.EntityName);

        if (filter.AppUserId.HasValue)
            query = query.Where(x => x.AppUserId == filter.AppUserId.Value);

        if (filter.FromDate.HasValue)
            query = query.Where(x => x.CreatedAt >= filter.FromDate.Value.Date);

        if (filter.ToDate.HasValue)
            query = query.Where(x => x.CreatedAt < filter.ToDate.Value.Date.AddDays(1));

        return await query
            .OrderByDescending(x => x.CreatedAt)
            .ToPagedResultAsync(filter.Page, filter.PageSize);
    }

    public async Task<IReadOnlyList<SelectListItem>> GetUserOptionsAsync(int? selectedUserId = null)
    {
        return await _context.AppUsers
            .AsNoTracking()
            .OrderBy(x => x.FullName)
            .Select(x => new SelectListItem
            {
                Value = x.Id.ToString(),
                Text = x.FullName,
                Selected = selectedUserId.HasValue && x.Id == selectedUserId.Value
            })
            .ToListAsync();
    }

    public async Task<IReadOnlyList<SelectListItem>> GetActionTypeOptionsAsync(string? selectedActionType = null)
    {
        return await _context.ActivityLogs
            .AsNoTracking()
            .Where(x => x.ActionType != "")
            .Select(x => x.ActionType)
            .Distinct()
            .OrderBy(x => x)
            .Select(x => new SelectListItem
            {
                Value = x,
                Text = x,
                Selected = x == selectedActionType
            })
            .ToListAsync();
    }

    public async Task<IReadOnlyList<SelectListItem>> GetEntityNameOptionsAsync(string? selectedEntityName = null)
    {
        return await _context.ActivityLogs
            .AsNoTracking()
            .Where(x => x.EntityName != null && x.EntityName != "")
            .Select(x => x.EntityName!)
            .Distinct()
            .OrderBy(x => x)
            .Select(x => new SelectListItem
            {
                Value = x,
                Text = x,
                Selected = x == selectedEntityName
            })
            .ToListAsync();
    }
}
