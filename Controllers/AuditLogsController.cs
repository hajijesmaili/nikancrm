using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

[Authorize(Roles = AppRole.Admin)]
public class AuditLogsController : Controller
{
    private readonly AppDbContext _context;

    public AuditLogsController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(AuditLogFilterViewModel filter)
    {
        filter.Page = filter.Page < 1 ? 1 : filter.Page;
        filter.PageSize = filter.PageSize <= 0 ? PagingExtensions.DefaultPageSize : filter.PageSize;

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
                (x.RequestPath != null && x.RequestPath.Contains(q)) ||
                (x.IpAddress != null && x.IpAddress.Contains(q)) ||
                (x.AppUser != null && x.AppUser.FullName.Contains(q)) ||
                (x.Patient != null && ((x.Patient.FirstName + " " + x.Patient.LastName).Contains(q))));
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

        ViewBag.Filter = filter;
        ViewBag.Users = await _context.AppUsers
            .AsNoTracking()
            .OrderBy(x => x.FullName)
            .Select(x => new SelectListItem(x.FullName, x.Id.ToString(), filter.AppUserId == x.Id))
            .ToListAsync();
        ViewBag.ActionTypes = await _context.ActivityLogs
            .AsNoTracking()
            .Where(x => x.ActionType != null && x.ActionType != "")
            .Select(x => x.ActionType)
            .Distinct()
            .OrderBy(x => x)
            .Select(x => new SelectListItem(x, x, x == filter.ActionType))
            .ToListAsync();
        ViewBag.EntityNames = await _context.ActivityLogs
            .AsNoTracking()
            .Where(x => x.EntityName != null && x.EntityName != "")
            .Select(x => x.EntityName!)
            .Distinct()
            .OrderBy(x => x)
            .Select(x => new SelectListItem(x, x, x == filter.EntityName))
            .ToListAsync();

        var logs = await query
            .OrderByDescending(x => x.CreatedAt)
            .ToPagedResultAsync(filter.Page, filter.PageSize);

        return View(logs);
    }
}
