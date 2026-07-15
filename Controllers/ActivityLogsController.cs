using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NikanCRM.Models;
using NikanCRM.Services;

namespace NikanCRM.Controllers;

[Authorize(Roles = AppRole.Admin)]
public class ActivityLogsController : Controller
{
    private readonly IActivityLogQueryService _activityLogQueryService;

    public ActivityLogsController(IActivityLogQueryService activityLogQueryService)
    {
        _activityLogQueryService = activityLogQueryService;
    }

    public async Task<IActionResult> Index(AuditLogFilterViewModel filter)
    {
        var model = await _activityLogQueryService.GetPagedAsync(filter);

        ViewBag.Filter = filter;
        ViewBag.Users = await _activityLogQueryService.GetUserOptionsAsync(filter.AppUserId);
        ViewBag.ActionTypes = await _activityLogQueryService.GetActionTypeOptionsAsync(filter.ActionType);
        ViewBag.EntityNames = await _activityLogQueryService.GetEntityNameOptionsAsync(filter.EntityName);

        return View(model);
    }
}
